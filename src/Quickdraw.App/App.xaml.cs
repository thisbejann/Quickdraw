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
    WheelController? _wheel;
    KeyHook? _hook;
    ActivationHook? _activations;

    protected override void OnStartup(StartupEventArgs e)
    {
        _instance = SingleInstance.TryAcquire(InstanceName);
        if (_instance is null)
        {
            Shutdown();
            return;
        }

        // Two hooks on Alt+Tab fight over every press, so the old app has to go first.
        if (SingleInstance.IsHeld(FormerInstanceName))
        {
            MessageBox.Show(
                "GTAltTab is still running. Quit it from its tray icon, then start Quickdraw again.",
                "Quickdraw", MessageBoxButton.OK, MessageBoxImage.Information);
            Shutdown();
            return;
        }

        var dataFolder = DataFolder.Adopt(Path.Combine(LocalAppData, FormerName), DataPath);
        _settingsPath = Path.Combine(dataFolder, "settings.json");
        _pinsPath = Path.Combine(dataFolder, "pins.json");
        StartupEntry.AdoptFormer(FormerName);

        base.OnStartup(e);
        _settings = AppSettings.Load(_settingsPath);
        var sounds = new SoundBoard(_settings.Muted);
        _activations = ActivationHook.TryInstall(_recent);
        _wheel = new WheelController(sounds, TakeSnapshot, PinFile.Load(_pinsPath));
        _wheel.PinsChanged += SavePins;
        _hook = KeyHook.TryInstall(
            _wheel.OnTab, _wheel.OnEscape, _wheel.OnCycleWindow, _wheel.OnStepPage, _wheel.OnAltReleased);
        if (_hook is not null)
        {
            _hook.Enabled = _settings.Enabled;
            _wheel.Closed += _hook.OnWheelClosed;
        }

        _tray = new TrayIcon(
            Shutdown,
            [
                new TrayToggle("Enabled", () => _settings.Enabled, enabled =>
                {
                    if (_hook is not null)
                        _hook.Enabled = enabled;
                    SaveSettings(_settings with { Enabled = enabled });
                }),
                new TrayToggle("Mute sounds", () => _settings.Muted, muted =>
                {
                    sounds.Muted = muted;
                    SaveSettings(_settings with { Muted = muted });
                }),
                new TrayToggle("Start with Windows", StartupEntry.IsOn, StartupEntry.Set),
            ]);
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
        _tray?.Dispose();
        _instance?.Dispose();
        base.OnExit(e);
    }
}
