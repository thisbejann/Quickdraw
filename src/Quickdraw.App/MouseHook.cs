using System.Runtime.InteropServices;

namespace Quickdraw.App;

/// <summary>
/// Low-level mouse hook that claims the mouse wheel and mouse movement while the Wheel is shown. The Wheel never takes
/// focus, so with Windows' "scroll inactive windows" setting off, the wheel message would go to the focused App instead.
/// Movement is reported as how far the cursor would have moved from where it is, and the cursor stays put.
/// </summary>
sealed class MouseHook(Action<bool> onScroll, Action<int, int> onMove)
{
    readonly HookProc _proc = (code, wParam, lParam) => Callback(onScroll, onMove, code, wParam, lParam);
    nint _hook;

    /// <summary>Starts claiming the mouse; does nothing if already started or if Windows refuses the hook.</summary>
    public void Start()
    {
        if (_hook == 0)
            _hook = NativeMethods.SetWindowsHookEx(NativeMethods.WhMouseLl, _proc, NativeMethods.GetModuleHandle(null), 0);
    }

    public void Stop()
    {
        if (_hook == 0)
            return;

        NativeMethods.UnhookWindowsHookEx(_hook);
        _hook = 0;
    }

    static nint Callback(Action<bool> onScroll, Action<int, int> onMove, int code, nint wParam, nint lParam)
    {
        if (code != NativeMethods.HcAction || (wParam != NativeMethods.WmMouseWheel && wParam != NativeMethods.WmMouseMove))
            return NativeMethods.CallNextHookEx(0, code, wParam, lParam);

        var data = Marshal.PtrToStructure<MouseHookData>(lParam);
        if (wParam == NativeMethods.WmMouseMove && NativeMethods.GetCursorPos(out var cursor))
        {
            onMove(data.Point.X - cursor.X, data.Point.Y - cursor.Y);
            return 1;
        }

        var delta = (short)(data.MouseData >> 16);
        if (delta != 0)
            onScroll(delta > 0);

        return 1;
    }
}
