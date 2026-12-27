using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Interop;
using Quickdraw.Core;

namespace Quickdraw.App;

/// <summary>An ordinary window in the Wheel's colours and fonts, with a switch per on/off setting and a slider each
/// for Sensitivity and Animation speed. Each change applies and saves at once.</summary>
sealed partial class SettingsWindow : Window
{
    const double RowGap = 20;

    readonly List<(CheckBox Box, SettingToggle Toggle)> _rows = [];
    readonly List<(Slider Slider, TextBlock Value, Button Reset, SettingSlider Setting)> _sliders = [];
    bool _refreshing;

    public SettingsWindow(IReadOnlyList<SettingToggle> toggles, SettingSlider sensitivity, SettingSlider animationSpeed)
    {
        InitializeComponent();
        Mark.Data = WheelView.RingOutline();
        foreach (var toggle in toggles)
            AddRow(toggle);

        SetUpSlider(SensitivitySlider, SensitivityValue, SensitivityReset, sensitivity);
        SetUpSlider(AnimationSpeedSlider, AnimationSpeedValue, AnimationSpeedReset, animationSpeed);

        Refresh();
        Activated += (_, _) => Refresh();

        // SizeToContent would add room for the title bar the content already covers.
        Root.Measure(new System.Windows.Size(Width, double.PositiveInfinity));
        Height = Math.Ceiling(Root.DesiredSize.Height);
    }

    /// <summary>Reads every setting again, so the controls show what is in force rather than what was clicked.</summary>
    public void Refresh()
    {
        _refreshing = true;
        foreach (var (box, toggle) in _rows)
            box.IsChecked = toggle.IsOn();

        foreach (var (slider, value, reset, setting) in _sliders)
        {
            var percent = Math.Round(setting.Get() * 100);
            slider.Value = percent;
            value.Text = FormattableString.Invariant($"{percent}%");
            reset.Visibility = percent == setting.Default * 100 ? Visibility.Hidden : Visibility.Visible;
        }

        _refreshing = false;
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        CenterOnCursorMonitor(new WindowInteropHelper(this).Handle);
    }

    void AddRow(SettingToggle toggle)
    {
        var box = new CheckBox
        {
            Style = (Style)Resources["SwitchRow"],
            Content = toggle,
            Margin = new Thickness(0, _rows.Count == 0 ? 0 : RowGap, 0, 0),
        };
        AutomationProperties.SetName(box, toggle.Text);
        AutomationProperties.SetHelpText(box, toggle.Help);
        box.Checked += (_, _) => OnChanged(toggle, true);
        box.Unchecked += (_, _) => OnChanged(toggle, false);
        Toggles.Children.Add(box);
        _rows.Add((box, toggle));
    }

    /// <summary>The slider works in percentages, the setting in multiples.</summary>
    void SetUpSlider(Slider slider, TextBlock value, Button reset, SettingSlider setting)
    {
        slider.Minimum = setting.Min * 100;
        slider.Maximum = setting.Max * 100;
        slider.ValueChanged += (_, e) => OnChanged(setting, e.NewValue / 100);
        reset.Click += (_, _) =>
        {
            // The button hides at the default, so the keyboard focus has to go somewhere.
            slider.Focus();
            OnChanged(setting, setting.Default);
        };
        _sliders.Add((slider, value, reset, setting));
    }

    void OnChanged(SettingToggle toggle, bool value)
    {
        if (_refreshing)
            return;

        toggle.Set(value);
    }

    void OnChanged(SettingSlider setting, double value)
    {
        if (_refreshing)
            return;

        setting.Set(value);
        Refresh();
    }

    void OnMinimize(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    void OnClose(object sender, RoutedEventArgs e) => Close();

    // In physical pixels, because the app is per-monitor DPI aware and the monitors may differ in scale.
    static void CenterOnCursorMonitor(nint hwnd)
    {
        if (!CursorMonitor.TryGet(out _, out _, out var info))
            return;

        // Moved there first, so its size is already in that monitor's scale when it is read.
        var work = info.Work;
        NativeMethods.SetWindowPos(
            hwnd, 0, work.Left, work.Top, 0, 0, NativeMethods.SwpNoSize | NativeMethods.SwpNoZOrder | NativeMethods.SwpNoActivate);
        if (!NativeMethods.GetWindowRect(hwnd, out var rect))
            return;

        var width = rect.Right - rect.Left;
        var (x, y, height) = WindowPlacement.Center(
            work.Left, work.Top, work.Right, work.Bottom, width, rect.Bottom - rect.Top);
        NativeMethods.SetWindowPos(
            hwnd, 0, x, y, width, height, NativeMethods.SwpNoZOrder | NativeMethods.SwpNoActivate);
    }
}
