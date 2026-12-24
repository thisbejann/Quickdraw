using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Interop;
using Quickdraw.Core;

namespace Quickdraw.App;

/// <summary>An ordinary window in the Wheel's colours and fonts, with a switch per on/off setting and a slider for
/// Sensitivity. Each change applies and saves at once.</summary>
sealed partial class SettingsWindow : Window
{
    const double RowGap = 20;

    readonly List<(CheckBox Box, SettingToggle Toggle)> _rows = [];
    readonly Func<double> _sensitivity;
    readonly Action<double> _setSensitivity;
    bool _refreshing;

    public SettingsWindow(IReadOnlyList<SettingToggle> toggles, Func<double> sensitivity, Action<double> setSensitivity)
    {
        _sensitivity = sensitivity;
        _setSensitivity = setSensitivity;

        InitializeComponent();
        Mark.Data = WheelView.RingOutline();
        foreach (var toggle in toggles)
            AddRow(toggle);

        // As percentages.
        SensitivitySlider.Minimum = AppSettings.MinSensitivity * 100;
        SensitivitySlider.Maximum = AppSettings.MaxSensitivity * 100;
        SensitivitySlider.ValueChanged += (_, e) => ChangeSensitivity(e.NewValue / 100);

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

        var percent = Math.Round(_sensitivity() * 100);
        SensitivitySlider.Value = percent;
        SensitivityValue.Text = FormattableString.Invariant($"{percent}%");
        Reset.Visibility = percent == AppSettings.DefaultSensitivity * 100 ? Visibility.Hidden : Visibility.Visible;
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

    void OnChanged(SettingToggle toggle, bool value)
    {
        if (_refreshing)
            return;

        toggle.Set(value);
    }

    void ChangeSensitivity(double value)
    {
        if (_refreshing)
            return;

        _setSensitivity(value);
        Refresh();
    }

    void OnReset(object sender, RoutedEventArgs e)
    {
        // The button hides at the default, so the keyboard focus has to go somewhere.
        SensitivitySlider.Focus();
        ChangeSensitivity(AppSettings.DefaultSensitivity);
    }

    void OnMinimize(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    void OnClose(object sender, RoutedEventArgs e) => Close();

    // In physical pixels, because the app is per-monitor DPI aware and the monitors may differ in scale.
    static void CenterOnCursorMonitor(nint hwnd)
    {
        if (!CursorMonitor.TryGet(out _, out _, out var info) || !NativeMethods.GetWindowRect(hwnd, out var rect))
            return;

        var work = info.Work;
        var (x, y) = WindowPlacement.Center(
            work.Left, work.Top, work.Right, work.Bottom, rect.Right - rect.Left, rect.Bottom - rect.Top);
        NativeMethods.SetWindowPos(
            hwnd, 0, x, y, 0, 0, NativeMethods.SwpNoSize | NativeMethods.SwpNoZOrder | NativeMethods.SwpNoActivate);
    }
}
