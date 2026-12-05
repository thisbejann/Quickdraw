using System.Runtime.InteropServices;

namespace Quickdraw.App;

/// <summary>
/// Low-level mouse hook that claims the mouse wheel and mouse movement while the Wheel is shown. The Wheel never takes
/// focus, so with Windows' "scroll inactive windows" setting off, the wheel message would go to the focused App instead.
/// Movement is reported as how far the cursor would have moved from where it is, and the cursor stays put.
/// </summary>
sealed class MouseHook
{
    readonly Action<bool> _onScroll;
    readonly Action<int, int> _onMove;
    readonly HookProc _proc;
    nint _hook;

    /// <summary>Where <see cref="Nudge"/> is moving the cursor; moves there pass through until it lands back.</summary>
    NativePoint? _nudge;

    public MouseHook(Action<bool> onScroll, Action<int, int> onMove)
    {
        (_onScroll, _onMove) = (onScroll, onMove);
        _proc = Callback;
    }

    /// <summary>Starts claiming the mouse; does nothing if already started or if Windows refuses the hook.</summary>
    public void Start()
    {
        _nudge = null;
        if (_hook == 0)
            _hook = NativeMethods.SetWindowsHookEx(NativeMethods.WhMouseLl, _proc, NativeMethods.GetModuleHandle(null), 0);
    }

    public void Stop()
    {
        _nudge = null;
        if (_hook == 0)
            return;

        NativeMethods.UnhookWindowsHookEx(_hook);
        _hook = 0;
    }

    /// <summary>
    /// Moves the cursor a pixel off <paramref name="point"/> and back, so Windows asks the window under it for its
    /// cursor. Without this the cursor keeps the shape the App below set, since every other move is swallowed.
    /// </summary>
    public void Nudge(NativePoint point)
    {
        _nudge = point;
        NativeMethods.SetCursorPos(point.X + 1, point.Y);
        NativeMethods.SetCursorPos(point.X, point.Y);
    }

    nint Callback(int code, nint wParam, nint lParam)
    {
        if (code != NativeMethods.HcAction || (wParam != NativeMethods.WmMouseWheel && wParam != NativeMethods.WmMouseMove))
            return NativeMethods.CallNextHookEx(0, code, wParam, lParam);

        var data = Marshal.PtrToStructure<MouseHookData>(lParam);
        if (wParam == NativeMethods.WmMouseMove && _nudge is { } nudge && data.Point.Y == nudge.Y
            && (data.Point.X == nudge.X || data.Point.X == nudge.X + 1))
        {
            if (data.Point.X == nudge.X)
                _nudge = null;
            return NativeMethods.CallNextHookEx(0, code, wParam, lParam);
        }

        if (wParam == NativeMethods.WmMouseMove && NativeMethods.GetCursorPos(out var cursor))
        {
            _onMove(data.Point.X - cursor.X, data.Point.Y - cursor.Y);
            return 1;
        }

        var delta = (short)(data.MouseData >> 16);
        if (delta != 0)
            _onScroll(delta > 0);

        return 1;
    }
}
