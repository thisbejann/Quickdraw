using System.Windows.Interop;

namespace Quickdraw.App;

/// <summary>Notification-area icon whose menu opens the Settings window, flips the settings and exits the app.</summary>
sealed class TrayIcon : IDisposable
{
    const uint IconId = 1;
    const int TipLength = 128;

    // A hidden top-level window, because message-only windows don't receive TaskbarCreated.
    readonly HwndSource _window = new(new HwndSourceParameters("Quickdraw.Tray") { WindowStyle = 0, Width = 0, Height = 0 });
    readonly uint _taskbarCreated = NativeMethods.RegisterWindowMessage("TaskbarCreated");
    readonly Action _exit;
    readonly Action _openSettings;
    readonly IReadOnlyList<SettingToggle> _toggles;

    public TrayIcon(Action exit, Action openSettings, IReadOnlyList<SettingToggle> toggles)
    {
        (_exit, _openSettings, _toggles) = (exit, openSettings, toggles);
        _window.AddHook(OnMessage);
        Add();
    }

    public unsafe void Dispose()
    {
        var data = Describe();
        NativeMethods.ShellNotifyIcon(NativeMethods.NimDelete, &data);
        _window.Dispose();
    }

    nint OnMessage(nint hwnd, int message, nint wParam, nint lParam, ref bool handled)
    {
        // Explorer restarted, so the icon is gone.
        if ((uint)message == _taskbarCreated)
            Add();
        else if (message == NativeMethods.WmTray && lParam == NativeMethods.WmRButtonUp)
            ShowMenu();
        else if (message == NativeMethods.WmTray && lParam == NativeMethods.WmLButtonDblClk)
            _openSettings();
        return 0;
    }

    unsafe void Add()
    {
        var data = Describe();
        data.Flags = NativeMethods.NifMessage | NativeMethods.NifIcon | NativeMethods.NifTip;
        data.CallbackMessage = NativeMethods.WmTray;
        data.Icon = NativeMethods.LoadIcon(0, NativeMethods.IdiApplication);
        "Quickdraw".AsSpan().CopyTo(new Span<char>(data.Tip, TipLength));
        NativeMethods.ShellNotifyIcon(NativeMethods.NimAdd, &data);
    }

    unsafe NotifyIconData Describe() => new() { Size = sizeof(NotifyIconData), Window = _window.Handle, Id = IconId };

    void ShowMenu()
    {
        var settingsId = _toggles.Count + 1;
        var exitId = _toggles.Count + 2;
        var menu = NativeMethods.CreatePopupMenu();
        NativeMethods.AppendMenu(menu, 0, settingsId, "Settings…");
        NativeMethods.AppendMenu(menu, NativeMethods.MfSeparator, 0, "");
        for (var i = 0; i < _toggles.Count; i++)
        {
            var state = _toggles[i].IsOn() ? NativeMethods.MfChecked : 0;
            NativeMethods.AppendMenu(menu, state, i + 1, _toggles[i].Text);
        }

        NativeMethods.AppendMenu(menu, NativeMethods.MfSeparator, 0, "");
        NativeMethods.AppendMenu(menu, 0, exitId, "Exit");

        // Without the foreground, the menu stays open when the user clicks elsewhere.
        NativeMethods.SetForegroundWindow(_window.Handle);
        NativeMethods.GetCursorPos(out var cursor);
        var picked = NativeMethods.TrackPopupMenuEx(
            menu, NativeMethods.TpmReturnCmd | NativeMethods.TpmRightButton, cursor.X, cursor.Y, _window.Handle, 0);
        NativeMethods.DestroyMenu(menu);

        if (picked == exitId)
            _exit();
        else if (picked == settingsId)
            _openSettings();
        else if (picked > 0)
            _toggles[picked - 1].Set(!_toggles[picked - 1].IsOn());
    }
}
