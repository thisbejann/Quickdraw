using Quickdraw.Core;

namespace Quickdraw.App;

/// <summary>Brings a Window to the front, restoring it first when it is minimized.</summary>
static class FocusSwitcher
{
    public static void SwitchTo(WindowHandle window, bool restore)
    {
        var hwnd = window.Value;
        if (restore)
            NativeMethods.ShowWindow(hwnd, NativeMethods.SwRestore);

        if (NativeMethods.SetForegroundWindow(hwnd))
            return;

        var foreground = NativeMethods.GetForegroundWindow();
        var foregroundThread = NativeMethods.GetWindowThreadProcessId(foreground, out _);
        var thisThread = NativeMethods.GetCurrentThreadId();
        var attached = foregroundThread != 0
            && foregroundThread != thisThread
            && NativeMethods.AttachThreadInput(thisThread, foregroundThread, true);

        NativeMethods.BringWindowToTop(hwnd);
        NativeMethods.SetForegroundWindow(hwnd);

        if (attached)
            NativeMethods.AttachThreadInput(thisThread, foregroundThread, false);
    }
}
