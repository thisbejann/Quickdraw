using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Interop;
using Quickdraw.Core;

namespace Quickdraw.App;

/// <summary>An ordinary window with a checkbox per on/off setting and a slider for Sensitivity. Each change
/// applies and saves at once.</summary>
sealed class SettingsWindow : Window
{
    readonly List<(CheckBox Box, SettingToggle Toggle)> _rows = [];
    readonly Func<double> _sensitivity;
    readonly Action<double> _setSensitivity;
    readonly TextBlock _sensitivityValue = new() { HorizontalAlignment = HorizontalAlignment.Right };

    /// <summary>Sensitivity as a percentage.</summary>
    readonly Slider _sensitivitySlider = new()
    {
        Minimum = AppSettings.MinSensitivity * 100,
        Maximum = AppSettings.MaxSensitivity * 100,
        TickFrequency = 10,
        SmallChange = 10,
        LargeChange = 10,
        IsSnapToTickEnabled = true,
        IsMoveToPointEnabled = true,
        TickPlacement = TickPlacement.BottomRight,
        Margin = new Thickness(0, 4, 0, 0),
    };

    bool _refreshing;

    public SettingsWindow(IReadOnlyList<SettingToggle> toggles, Func<double> sensitivity, Action<double> setSensitivity)
    {
        _sensitivity = sensitivity;
        _setSensitivity = setSensitivity;

        Title = "Quickdraw Settings";
        ResizeMode = ResizeMode.NoResize;
        SizeToContent = SizeToContent.WidthAndHeight;
        MinWidth = 320;
        ShowInTaskbar = true;
        WindowStartupLocation = WindowStartupLocation.Manual;

        var panel = new StackPanel { Margin = new Thickness(20) };
        foreach (var toggle in toggles)
        {
            var box = new CheckBox { Content = toggle.Text, Margin = new Thickness(0, 4, 0, 4) };
            box.Checked += (_, _) => OnChanged(toggle, true);
            box.Unchecked += (_, _) => OnChanged(toggle, false);
            panel.Children.Add(box);
            _rows.Add((box, toggle));
        }

        AddSensitivity(panel);
        Content = panel;
        Refresh();
        Activated += (_, _) => Refresh();
    }

    /// <summary>Reads every setting again, so the controls show what is in force rather than what was clicked.</summary>
    public void Refresh()
    {
        _refreshing = true;
        foreach (var (box, toggle) in _rows)
            box.IsChecked = toggle.IsOn();

        var percent = Math.Round(_sensitivity() * 100);
        _sensitivitySlider.Value = percent;
        _sensitivityValue.Text = FormattableString.Invariant($"{percent}%");
        _refreshing = false;
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        CenterOnCursorMonitor(new WindowInteropHelper(this).Handle);
    }

    void OnChanged(SettingToggle toggle, bool value)
    {
        if (_refreshing)
            return;

        toggle.Set(value);
    }

    void AddSensitivity(StackPanel panel)
    {
        var header = new Grid { Margin = new Thickness(0, 16, 0, 0) };
        header.Children.Add(new TextBlock { Text = "Sensitivity" });
        header.Children.Add(_sensitivityValue);

        var ends = new Grid();
        ends.Children.Add(new TextBlock { Text = "Slower" });
        ends.Children.Add(new TextBlock { Text = "Faster", HorizontalAlignment = HorizontalAlignment.Right });

        var reset = new Button
        {
            Content = "Reset to default",
            HorizontalAlignment = HorizontalAlignment.Left,
            Margin = new Thickness(0, 12, 0, 0),
            Padding = new Thickness(10, 3, 10, 3),
        };
        reset.Click += (_, _) => ChangeSensitivity(AppSettings.DefaultSensitivity);

        AutomationProperties.SetName(_sensitivitySlider, "Sensitivity");
        _sensitivitySlider.ValueChanged += (_, e) => ChangeSensitivity(e.NewValue / 100);

        panel.Children.Add(header);
        panel.Children.Add(_sensitivitySlider);
        panel.Children.Add(ends);
        panel.Children.Add(reset);
    }

    void ChangeSensitivity(double value)
    {
        if (_refreshing)
            return;

        _setSensitivity(value);
        Refresh();
    }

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
