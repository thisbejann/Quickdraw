using System.Runtime.InteropServices;

namespace Quickdraw.App;

/// <summary>The monitor the pointer is on, where the Wheel and the Settings window open.</summary>
static class CursorMonitor
{
    public static bool TryGet(out NativePoint cursor, out nint monitor, out MonitorInfo info)
    {
        NativeMethods.GetCursorPos(out cursor);
        monitor = NativeMethods.MonitorFromPoint(cursor, NativeMethods.MonitorDefaultToNearest);
        info = new MonitorInfo { Size = Marshal.SizeOf<MonitorInfo>() };
        return NativeMethods.GetMonitorInfo(monitor, ref info);
    }
}
