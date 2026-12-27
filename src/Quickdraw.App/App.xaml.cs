using System.IO;
using System.Windows;
using Quickdraw.Core;

namespace Quickdraw.App;

public partial class App : Application
{
    const string InstanceName = @"Local\Quickdraw.SingleInstance";

    /// <summary>The app's name before the rename; its mutex, data folder and Run entry are carried over.</summary>
    const string FormerName = "GTAltTab";
    const string FormerInstanceName = @"Local\" + FormerName + ".SingleInstance";

    static readonly string LocalAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
    static readonly string DataPath = Path.Combine(LocalAppData, "Quickdraw");

    // Set once the data folder is known: the GTAltTab one stays in use if moving it failed.
    string _settingsPath = "";
    string _pinsPath = "";

    readonly RecentWindows _recent = new();
    AppSettings _settings = new();
    SingleInstance? _instance;
    TrayIcon? _tray;
    SettingsWindow? _settingsWindow;
    IReadOnlyList<SettingToggle> _toggles = [];
    WheelController? _wheel;
    KeyHook? _hook;
    ActivationHook? _activations;

    /// <summary>A separate mutex, so a self-test runs beside the user's own Quickdraw.</summary>
    const string SelfTestInstanceName = @"Local\Quickdraw.SelfTest";

    protected override void OnStartup(StartupEventArgs e)
    {
        var options = LaunchOptions.Parse(e.Args);
        if (options.SelfTest)
            SelfTest(options, e);
        else if (!Start(options, e))
            Shutdown();
    }

    /// <summary>Starts up, then exits with the result and writes what it found to self-test.log for tools/smoke.ps1.</summary>
    void SelfTest(LaunchOptions options, StartupEventArgs e)
    {
        var log = new List<string>();
        var exitCode = 1;
        try
        {
            if (options.DataDir is null)
            {
                log.Add("--self-test needs --data-dir, so it leaves the real settings alone");
            }
            else if (!Start(options, e))
            {
                log.Add("another self-test holds the single-instance mutex");
            }
            else
            {
                log.Add(_hook is null ? "key hook: missing" : "key hook: installed");
                exitCode = LaunchOptions.SelfTestExitCode(
                    _hook is not null, Environment.GetEnvironmentVariable("GITHUB_ACTIONS") == "true");
            }
        }
        catch (Exception ex)
        {
            log.Add(ex.ToString());
        }

        File.WriteAllLines(Path.Combine(options.DataDir ?? Path.GetTempPath(), "self-test.log"), log);
        Shutdown(exitCode);
    }

    /// <summary>Returns false when this copy must not run. The caller shuts down, so a self-test can still set its exit code.</summary>
    bool Start(LaunchOptions options, StartupEventArgs e)
    {
        _instance = SingleInstance.TryAcquire(options.SelfTest ? SelfTestInstanceName : InstanceName);
        if (_instance is null)
            return false;

        // Two hooks on Alt+Tab fight over every press, so the old app has to go first.
        // A self-test exits at once and changes nothing of the user's, so it skips the hand-over.
        if (!options.SelfTest && SingleInstance.IsHeld(FormerInstanceName))
        {
            MessageBox.Show(
                "GTAltTab is still running. Quit it from its tray icon, then start Quickdraw again.",
                "Quickdraw", MessageBoxButton.OK, MessageBoxImage.Information);
            return false;
        }

        var dataFolder = options.DataDir ?? DataFolder.Adopt(Path.Combine(LocalAppData, FormerName), DataPath);
        _settingsPath = Path.Combine(dataFolder, "settings.json");
        _pinsPath = Path.Combine(dataFolder, "pins.json");
        if (!options.SelfTest)
            StartupEntry.AdoptFormer(FormerName);

        base.OnStartup(e);
        _settings = AppSettings.Load(_settingsPath);
        var sounds = new SoundBoard(_settings.Muted);
        _activations = ActivationHook.TryInstall(_recent);
        _wheel = new WheelController(
            sounds, TakeSnapshot, PinFile.Load(_pinsPath), () => _settings.Sensitivity, () => _settings.AnimationSpeed);
        _wheel.PinsChanged += SavePins;
        _hook = KeyHook.TryInstall(
            _wheel.OnTab, _wheel.OnEscape, _wheel.OnCycleWindow, _wheel.OnStepPage, _wheel.OnAltReleased);
        if (_hook is not null)
        {
            _hook.Enabled = _settings.Enabled;
            _wheel.Closed += _hook.OnWheelClosed;
            _wheel.FellBackToWindows += _hook.OnFellBackToWindows;
        }

        SettingToggle[] toggles =
        [
            new SettingToggle("Enabled", "Use the Wheel when you press Alt+Tab.", () => _settings.Enabled, enabled =>
            {
                if (_hook is not null)
                    _hook.Enabled = enabled;
                SaveSettings(_settings with { Enabled = enabled });
            }),
            new SettingToggle("Mute sounds", "The Wheel opens and switches silently.", () => _settings.Muted, muted =>
            {
                sounds.Muted = muted;
                SaveSettings(_settings with { Muted = muted });
            }),
            new SettingToggle("Start with Windows", "Quickdraw is ready when you sign in.", StartupEntry.IsOn, StartupEntry.Set),
        ];
        _toggles = [.. toggles.Select(WithWindowRefresh)];
        _tray = new TrayIcon(Shutdown, ShowSettings, _toggles);
        return true;
    }

    /// <summary>
    /// The toggle, with the open Settings window brought up to date after each change, from the tray or the window.
    /// Reading back shows what is in force: a Run entry that couldn't be written stays unticked.
    /// </summary>
    SettingToggle WithWindowRefresh(SettingToggle toggle) =>
        toggle with
        {
            Set = value =>
            {
                toggle.Set(value);
                _settingsWindow?.Refresh();
            },
        };

    void ShowSettings()
    {
        if (_settingsWindow is null)
        {
            _settingsWindow = new SettingsWindow(
                _toggles,
                new SettingSlider(
                    AppSettings.MinSensitivity, AppSettings.MaxSensitivity, AppSettings.DefaultSensitivity,
                    () => _settings.Sensitivity,
                    sensitivity => SaveSettings(_settings with { Sensitivity = sensitivity })),
                new SettingSlider(
                    AppSettings.MinAnimationSpeed, AppSettings.MaxAnimationSpeed, AppSettings.DefaultAnimationSpeed,
                    () => _settings.AnimationSpeed,
                    speed => SaveSettings(_settings with { AnimationSpeed = speed })));
            _settingsWindow.Closed += (_, _) => _settingsWindow = null;
            _settingsWindow.Show();
            return;
        }

        if (_settingsWindow.WindowState == WindowState.Minimized)
            _settingsWindow.WindowState = WindowState.Normal;
        _settingsWindow.Activate();
    }

    IReadOnlyList<WindowInfo> TakeSnapshot()
    {
        _activations?.ReportActive();
        return _recent.Order(WindowSnapshot.Take());
    }

    void SaveSettings(AppSettings settings)
    {
        _settings = settings;
        try
        {
            settings.Save(_settingsPath);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // The settings still apply this session; they just won't be remembered.
        }
    }

    void SavePins(IReadOnlyList<Pin> pins)
    {
        try
        {
            PinFile.Save(_pinsPath, pins);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // The Pins still apply this session; they just won't be remembered.
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _hook?.Dispose();
        _activations?.Dispose();
        _wheel?.Close();
        _settingsWindow?.Close();
        _tray?.Dispose();
        _instance?.Dispose();
        base.OnExit(e);
    }
}
