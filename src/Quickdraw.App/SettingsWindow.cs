using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using Quickdraw.Core;

namespace Quickdraw.App;

/// <summary>An ordinary window with one checkbox per setting, applied and saved as soon as it changes.</summary>
sealed class SettingsWindow : Window
{
    readonly List<(CheckBox Box, SettingToggle Toggle)> _rows = [];
    bool _refreshing;

    public SettingsWindow(IReadOnlyList<SettingToggle> toggles)
    {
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

        Content = panel;
        Refresh();
        Activated += (_, _) => Refresh();
    }

    /// <summary>Reads every setting again, so the boxes show what is in force rather than what was clicked.</summary>
    public void Refresh()
    {
        _refreshing = true;
        foreach (var (box, toggle) in _rows)
            box.IsChecked = toggle.IsOn();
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
        Refresh();
    }

    // In physical pixels, because the app is per-monitor DPI aware and the monitors may differ in scale.
    static void CenterOnCursorMonitor(nint hwnd)
    {
        NativeMethods.GetCursorPos(out var cursor);
        var monitor = NativeMethods.MonitorFromPoint(cursor, NativeMethods.MonitorDefaultToNearest);
        var info = new MonitorInfo { Size = Marshal.SizeOf<MonitorInfo>() };
        if (!NativeMethods.GetMonitorInfo(monitor, ref info) || !NativeMethods.GetWindowRect(hwnd, out var rect))
            return;

        var work = info.Work;
        var (x, y) = WindowPlacement.Center(
            work.Left, work.Top, work.Right, work.Bottom, rect.Right - rect.Left, rect.Bottom - rect.Top);
        NativeMethods.SetWindowPos(
            hwnd, 0, x, y, 0, 0, NativeMethods.SwpNoSize | NativeMethods.SwpNoZOrder | NativeMethods.SwpNoActivate);
    }
}
