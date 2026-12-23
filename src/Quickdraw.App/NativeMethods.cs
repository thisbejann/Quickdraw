using System.Runtime.InteropServices;

namespace Quickdraw.App;

delegate nint HookProc(int code, nint wParam, nint lParam);

delegate bool EnumWindowsProc(nint hwnd, nint lParam);

delegate void WinEventProc(nint hook, uint eventId, nint hwnd, int objectId, int childId, uint thread, uint time);

[StructLayout(LayoutKind.Sequential)]
struct NativePoint
{
    public int X;
    public int Y;
}

[StructLayout(LayoutKind.Sequential)]
struct NativeRect
{
    public int Left;
    public int Top;
    public int Right;
    public int Bottom;
}

[StructLayout(LayoutKind.Sequential)]
struct MonitorInfo
{
    public int Size;
    public NativeRect Monitor;
    public NativeRect Work;
    public uint Flags;
}

/// <summary>DWM_THUMBNAIL_PROPERTIES.</summary>
[StructLayout(LayoutKind.Sequential)]
struct ThumbnailProperties
{
    public const uint SetDestination = 0x1;
    public const uint SetOpacity = 0x4;
    public const uint SetVisible = 0x8;

    public uint Flags;
    public NativeRect Destination;
    public NativeRect Source;
    public byte Opacity;
    public int Visible;
    public int SourceClientAreaOnly;
}

[StructLayout(LayoutKind.Sequential)]
struct KeyboardHookData
{
    public uint VkCode;
    public uint ScanCode;
    public uint Flags;
    public uint Time;
    public nuint ExtraInfo;
}

[StructLayout(LayoutKind.Sequential)]
struct MouseHookData
{
    public NativePoint Point;
    public uint MouseData;
    public uint Flags;
    public uint Time;
    public nuint ExtraInfo;
}

[StructLayout(LayoutKind.Explicit)]
struct InputUnion
{
    [FieldOffset(0)]
    public KeyboardInput Keyboard;

    [FieldOffset(0)]
    public MouseInput Mouse;
}

[StructLayout(LayoutKind.Sequential)]
struct KeyboardInput
{
    public ushort Vk;
    public ushort Scan;
    public uint Flags;
    public uint Time;
    public nuint ExtraInfo;
}

[StructLayout(LayoutKind.Sequential)]
struct MouseInput
{
    public int Dx;
    public int Dy;
    public uint MouseData;
    public uint Flags;
    public uint Time;
    public nuint ExtraInfo;
}

[StructLayout(LayoutKind.Sequential)]
struct NativeInput
{
    public uint Type;
    public InputUnion Union;
}

[StructLayout(LayoutKind.Sequential)]
struct PropertyKey
{
    public Guid FormatId;
    public uint PropertyId;
}

[StructLayout(LayoutKind.Sequential)]
struct PropVariant
{
    public ushort Type;
    public ushort Reserved1;
    public ushort Reserved2;
    public ushort Reserved3;
    public nint Value;
    public nint Value2;
}

[StructLayout(LayoutKind.Sequential)]
struct BitmapInfoHeader
{
    public int Size;
    public int Width;
    public int Height;
    public ushort Planes;
    public ushort BitCount;
    public uint Compression;
    public uint SizeImage;
    public int XPelsPerMeter;
    public int YPelsPerMeter;
    public uint ClrUsed;
    public uint ClrImportant;
}

[StructLayout(LayoutKind.Sequential)]
struct NativeSize
{
    public int Width;
    public int Height;
}

[StructLayout(LayoutKind.Sequential)]
struct BitmapObject
{
    public int Type;
    public int Width;
    public int Height;
    public int WidthBytes;
    public ushort Planes;
    public ushort BitsPixel;
    public nint Bits;
}

[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
unsafe struct NotifyIconData
{
    public int Size;
    public nint Window;
    public uint Id;
    public uint Flags;
    public uint CallbackMessage;
    public nint Icon;
    public fixed char Tip[128];
    public uint State;
    public uint StateMask;
    public fixed char Info[256];
    public uint Version;
    public fixed char InfoTitle[64];
    public uint InfoFlags;
    public Guid Item;
    public nint BalloonIcon;
}




static class NativeMethods
{
    public const int WhKeyboardLl = 13;
    public const int WhMouseLl = 14;
    public const int WmMouseMove = 0x0200;
    public const int WmMouseWheel = 0x020A;
    public const int HcAction = 0;
    public const uint LlkhfAltDown = 0x20;
    public const uint LlkhfUp = 0x80;

    public const uint EventSystemForeground = 0x0003;
    public const uint EventObjectDestroy = 0x8001;
    public const uint WinEventSkipOwnProcess = 0x0002;
    public const int ObjIdWindow = 0;

    public const uint SpiGetClientAreaAnimation = 0x1042;

    public const int VkTab = 0x09;
    public const int VkShift = 0x10;
    public const int VkControl = 0x11;
    public const int VkMenu = 0x12;
    public const int VkEscape = 0x1B;
    public const int VkLeft = 0x25;
    public const int VkUp = 0x26;
    public const int VkRight = 0x27;
    public const int VkDown = 0x28;
    public const int VkE = 0x45;
    public const int VkQ = 0x51;
    public const int VkLMenu = 0xA4;
    public const int VkRMenu = 0xA5;
    public const int VkUnassigned = 0xE8;

    public const uint InputKeyboard = 1;
    public const uint KeyEventFKeyUp = 0x0002;

    public const int GwlExStyle = -20;
    public const nint WsExToolWindow = 0x80;
    public const nint WsExAppWindow = 0x40000;
    public const nint WsExNoActivate = 0x08000000;

    public const uint GwOwner = 4;
    public const int DwmaCloak = 13;
    public const int DwmaCloaked = 14;
    public const uint ProcessQueryLimitedInformation = 0x1000;

    public const uint WmGetIcon = 0x007F;
    public const nint IconBig = 1;
    public const int GclpHIcon = -14;
    public const uint SmtoAbortIfHung = 0x0002;

    public const nint CurrentProcess = -1;

    public const int SwRestore = 9;
    public const uint SwpNoSize = 0x0001;
    public const uint SwpNoZOrder = 0x0004;
    public const uint SwpNoActivate = 0x0010;
    public const uint SwpShowWindow = 0x0040;
    public static readonly nint HwndTopmost = -1;

    public const uint MonitorDefaultToNearest = 2;
    public const int MdtEffectiveDpi = 0;

    public const uint SrcCopy = 0x00CC0020;

    public const uint SndAsync = 0x0001;
    public const uint SndNoDefault = 0x0002;
    public const uint SndMemory = 0x0004;

    public const int ErrorCancelled = 1223;
    public const uint ClsctxLocalServer = 4;
    public const int AoNoErrorUi = 2;
    public const int SiigbfIconOnly = 4;

    public const uint NimAdd = 0;
    public const uint NimDelete = 2;
    public const uint NifMessage = 0x1;
    public const uint NifIcon = 0x2;
    public const uint NifTip = 0x4;
    public const int WmRButtonUp = 0x0205;
    public const int WmLButtonDblClk = 0x0203;
    public const int WmTray = 0x8001;
    public const nint IdiApplication = 32512;
    public const uint MfChecked = 0x8;
    public const uint MfSeparator = 0x800;
    public const uint TpmRightButton = 0x2;
    public const uint TpmReturnCmd = 0x100;

    [DllImport("winmm.dll", EntryPoint = "PlaySoundW")]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool PlaySound(nint sound, nint module, uint flags);

    [DllImport("user32.dll", EntryPoint = "SystemParametersInfoW")]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool SystemParametersInfo(
        uint action, uint parameter, [MarshalAs(UnmanagedType.Bool)] out bool value, uint notify);

    /// <summary>Windows' animation effects setting right now. WPF's SystemParameters kept the old value after a change.</summary>
    public static bool AnimationEffectsOn() =>
        !SystemParametersInfo(SpiGetClientAreaAnimation, 0, out var on, 0) || on;

    [DllImport("user32.dll", EntryPoint = "SetWindowsHookExW", SetLastError = true)]
    internal static extern nint SetWindowsHookEx(int hookId, HookProc proc, nint module, uint threadId);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool UnhookWindowsHookEx(nint hook);

    [DllImport("user32.dll")]
    internal static extern nint CallNextHookEx(nint hook, int code, nint wParam, nint lParam);

    [DllImport("user32.dll")]
    internal static extern nint SetWinEventHook(
        uint eventMin, uint eventMax, nint module, WinEventProc proc, uint processId, uint threadId, uint flags);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool UnhookWinEvent(nint hook);

    [DllImport("user32.dll")]
    internal static extern short GetAsyncKeyState(int vk);

    [DllImport("user32.dll", SetLastError = true)]
    internal static extern uint SendInput(uint count, NativeInput[] inputs, int size);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool EnumWindows(EnumWindowsProc callback, nint lParam);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool IsWindowVisible(nint hwnd);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool IsWindow(nint hwnd);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool IsIconic(nint hwnd);

    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")]
    internal static extern nint GetWindowLongPtr(nint hwnd, int index);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")]
    internal static extern nint SetWindowLongPtr(nint hwnd, int index, nint value);

    [DllImport("user32.dll", EntryPoint = "GetClassLongPtrW")]
    internal static extern nint GetClassLongPtr(nint hwnd, int index);

    [DllImport("user32.dll")]
    internal static extern nint GetWindow(nint hwnd, uint command);

    [DllImport("user32.dll", EntryPoint = "GetWindowTextW")]
    internal static extern unsafe int GetWindowText(nint hwnd, char* text, int max);

    [DllImport("user32.dll")]
    internal static extern uint GetWindowThreadProcessId(nint hwnd, out uint processId);

    [DllImport("user32.dll", EntryPoint = "SendMessageTimeoutW")]
    internal static extern nint SendMessageTimeout(
        nint hwnd, uint message, nint wParam, nint lParam, uint flags, uint timeoutMs, out nint result);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool ShowWindow(nint hwnd, int command);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool SetForegroundWindow(nint hwnd);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool BringWindowToTop(nint hwnd);

    [DllImport("user32.dll")]
    internal static extern nint GetForegroundWindow();

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool AttachThreadInput(uint attachThread, uint toThread, [MarshalAs(UnmanagedType.Bool)] bool attach);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool GetCursorPos(out NativePoint point);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool SetCursorPos(int x, int y);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool GetWindowRect(nint hwnd, out NativeRect rect);

    [DllImport("user32.dll")]
    internal static extern nint MonitorFromPoint(NativePoint point, uint flags);

    [DllImport("user32.dll", EntryPoint = "GetMonitorInfoW")]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool GetMonitorInfo(nint monitor, ref MonitorInfo info);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool SetWindowPos(nint hwnd, nint after, int x, int y, int cx, int cy, uint flags);

    [DllImport("kernel32.dll", EntryPoint = "GetModuleHandleW", CharSet = CharSet.Unicode)]
    internal static extern nint GetModuleHandle(string? name);

    /// <summary>With -1 for both sizes, moves the process's memory out of physical RAM until it is touched again.</summary>
    [DllImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool SetProcessWorkingSetSize(nint process, nint min, nint max);

    [DllImport("kernel32.dll")]
    internal static extern uint GetCurrentProcessId();

    [DllImport("kernel32.dll")]
    internal static extern uint GetCurrentThreadId();

    [DllImport("kernel32.dll", SetLastError = true)]
    internal static extern nint OpenProcess(uint access, [MarshalAs(UnmanagedType.Bool)] bool inherit, uint processId);

    [DllImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool CloseHandle(nint handle);

    [DllImport("kernel32.dll", EntryPoint = "QueryFullProcessImageNameW")]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern unsafe bool QueryFullProcessImageName(nint process, uint flags, char* path, ref uint size);

    [DllImport("kernel32.dll")]
    internal static extern unsafe int GetApplicationUserModelId(nint process, ref uint length, char* appUserModelId);

    [DllImport("ole32.dll")]
    internal static extern int CoCreateInstance(in Guid clsid, nint outer, uint context, in Guid iid, out nint instance);

    [DllImport("ole32.dll")]
    internal static extern int CoAllowSetForegroundWindow(nint instance, nint reserved);

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    internal static extern int SHCreateItemFromParsingName(string name, nint bindContext, in Guid iid, out nint item);

    [DllImport("gdi32.dll", EntryPoint = "GetObjectW")]
    internal static extern unsafe int GetObject(nint obj, int size, void* buffer);

    [DllImport("gdi32.dll")]
    internal static extern unsafe int GetDIBits(
        nint dc, nint bitmap, uint start, uint lines, void* bits, BitmapInfoHeader* info, uint usage);

    [DllImport("dwmapi.dll")]
    internal static extern int DwmGetWindowAttribute(nint hwnd, int attribute, out int value, int size);

    [DllImport("dwmapi.dll")]
    internal static extern int DwmSetWindowAttribute(nint hwnd, int attribute, in int value, int size);

    [DllImport("dwmapi.dll")]
    internal static extern int DwmRegisterThumbnail(nint destination, nint source, out nint thumbnail);

    [DllImport("dwmapi.dll")]
    internal static extern int DwmUnregisterThumbnail(nint thumbnail);

    [DllImport("dwmapi.dll")]
    internal static extern int DwmUpdateThumbnailProperties(nint thumbnail, in ThumbnailProperties properties);

    [DllImport("dwmapi.dll")]
    internal static extern int DwmQueryThumbnailSourceSize(nint thumbnail, out NativeSize size);

    [DllImport("shell32.dll")]
    internal static extern int SHGetPropertyStoreForWindow(nint hwnd, in Guid iid, out nint store);

    [DllImport("ole32.dll")]
    internal static extern unsafe int PropVariantClear(PropVariant* value);

    [DllImport("shcore.dll")]
    internal static extern int GetDpiForMonitor(nint monitor, int type, out uint dpiX, out uint dpiY);

    [DllImport("user32.dll")]
    internal static extern nint GetDC(nint hwnd);

    [DllImport("user32.dll")]
    internal static extern int ReleaseDC(nint hwnd, nint dc);

    [DllImport("gdi32.dll")]
    internal static extern nint CreateCompatibleDC(nint dc);

    [DllImport("gdi32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool DeleteDC(nint dc);

    [DllImport("gdi32.dll")]
    internal static extern nint CreateDIBSection(nint dc, in BitmapInfoHeader info, uint usage, out nint bits, nint section, uint offset);

    [DllImport("gdi32.dll")]
    internal static extern nint SelectObject(nint dc, nint obj);

    [DllImport("gdi32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool DeleteObject(nint obj);

    [DllImport("gdi32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool BitBlt(nint dest, int x, int y, int cx, int cy, nint src, int srcX, int srcY, uint rop);

    [DllImport("shell32.dll", EntryPoint = "Shell_NotifyIconW")]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern unsafe bool ShellNotifyIcon(uint message, NotifyIconData* data);

    [DllImport("user32.dll", EntryPoint = "RegisterWindowMessageW", CharSet = CharSet.Unicode)]
    internal static extern uint RegisterWindowMessage(string name);

    [DllImport("user32.dll", EntryPoint = "LoadIconW")]
    internal static extern nint LoadIcon(nint module, nint name);

    [DllImport("user32.dll")]
    internal static extern nint CreatePopupMenu();

    [DllImport("user32.dll", EntryPoint = "AppendMenuW", CharSet = CharSet.Unicode)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool AppendMenu(nint menu, uint flags, nint id, string text);

    [DllImport("user32.dll")]
    internal static extern int TrackPopupMenuEx(nint menu, uint flags, int x, int y, nint hwnd, nint exclude);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool DestroyMenu(nint menu);
}
