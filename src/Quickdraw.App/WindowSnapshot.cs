using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using Quickdraw.Core;

namespace Quickdraw.App;

/// <summary>Reads the visible top-level windows in z-order as <see cref="WindowInfo"/>.</summary>
static unsafe class WindowSnapshot
{
    static readonly uint OwnProcessId = NativeMethods.GetCurrentProcessId();

    readonly record struct ProcessInfo(string? Path, string? PackageAumid);

    static readonly Guid PropertyStoreId = new("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99");
    static readonly PropertyKey AppUserModelId = new()
    {
        FormatId = new Guid("9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3"),
        PropertyId = 5,
    };

    static readonly Dictionary<string, string> AppNames = new(StringComparer.OrdinalIgnoreCase);

    public static IReadOnlyList<WindowInfo> Take()
    {
        var windows = new List<WindowInfo>();
        var processes = new Dictionary<uint, ProcessInfo>();
        NativeMethods.EnumWindows((hwnd, _) =>
        {
            try
            {
                if (Describe(hwnd, processes) is { } info)
                    windows.Add(info);
            }
            catch (Exception)
            {
            }

            return true;
        }, 0);
        return windows;
    }

    static WindowInfo? Describe(nint hwnd, Dictionary<uint, ProcessInfo> processes)
    {
        if (!NativeMethods.IsWindowVisible(hwnd))
            return null;

        var title = GetTitle(hwnd);
        if (title.Length == 0)
            return null;

        _ = NativeMethods.GetWindowThreadProcessId(hwnd, out var pid);
        var (path, packageAumid) = Resolve(pid, processes);
        var hostedAumid = IsFrameHost(path) ? GetAppUserModelId(hwnd) : null;

        // A packaged app's path changes with every update and may not be startable, so its AUMID identifies it.
        var appId = hostedAumid ?? packageAumid ?? path ?? $"pid:{pid}";
        var canLaunch = hostedAumid is not null || packageAumid is not null || (path is not null && !IsFrameHost(path));
        var name = hostedAumid is not null ? title : NameFromPath(path) ?? title;

        return new WindowInfo(
            new WindowHandle(hwnd), title, appId, name, GetTraits(hwnd),
            NativeMethods.IsIconic(hwnd), pid == OwnProcessId, canLaunch);
    }

    public static WindowTraits GetTraits(nint hwnd)
    {
        var traits = WindowTraits.Visible;
        if (NativeMethods.DwmGetWindowAttribute(hwnd, NativeMethods.DwmaCloaked, out var cloaked, sizeof(int)) == 0
            && cloaked != 0)
            traits |= WindowTraits.Cloaked;

        var style = NativeMethods.GetWindowLongPtr(hwnd, NativeMethods.GwlExStyle);
        if ((style & NativeMethods.WsExToolWindow) != 0)
            traits |= WindowTraits.ToolWindow;
        if ((style & NativeMethods.WsExAppWindow) != 0)
            traits |= WindowTraits.AppWindow;
        if ((style & NativeMethods.WsExNoActivate) != 0)
            traits |= WindowTraits.NoActivate;
        if (NativeMethods.GetWindow(hwnd, NativeMethods.GwOwner) != 0)
            traits |= WindowTraits.Owned;
        return traits;
    }

    static string GetTitle(nint hwnd)
    {
        const int Capacity = 512;
        var buffer = stackalloc char[Capacity];
        var length = NativeMethods.GetWindowText(hwnd, buffer, Capacity);
        return length > 0 ? new string(buffer, 0, length) : string.Empty;
    }

    static ProcessInfo Resolve(uint pid, Dictionary<uint, ProcessInfo> cache)
    {
        if (cache.TryGetValue(pid, out var cached))
            return cached;

        var info = Query(pid);
        cache[pid] = info;
        return info;
    }

    /// <summary>The image path of the process that owns the foreground window, or null.</summary>
    public static string? ForegroundProcessPath()
    {
        _ = NativeMethods.GetWindowThreadProcessId(NativeMethods.GetForegroundWindow(), out var pid);
        var process = NativeMethods.OpenProcess(NativeMethods.ProcessQueryLimitedInformation, false, pid);
        if (process == 0)
            return null;

        try
        {
            return QueryPath(process);
        }
        finally
        {
            NativeMethods.CloseHandle(process);
        }
    }

    static ProcessInfo Query(uint pid)
    {
        var process = NativeMethods.OpenProcess(NativeMethods.ProcessQueryLimitedInformation, false, pid);
        if (process == 0)
            return default;

        try
        {
            return new ProcessInfo(QueryPath(process), QueryPackageAumid(process));
        }
        finally
        {
            NativeMethods.CloseHandle(process);
        }
    }

    static string? QueryPath(nint process)
    {
        const int Capacity = 1024;
        var buffer = stackalloc char[Capacity];
        var size = (uint)Capacity;
        return NativeMethods.QueryFullProcessImageName(process, 0, buffer, ref size)
            ? new string(buffer, 0, (int)size)
            : null;
    }

    /// <summary>The AUMID of a process with package identity, otherwise null.</summary>
    static string? QueryPackageAumid(nint process)
    {
        const int Capacity = 256;
        var buffer = stackalloc char[Capacity];
        var length = (uint)Capacity;
        return NativeMethods.GetApplicationUserModelId(process, ref length, buffer) == 0 ? new string(buffer) : null;
    }

    static string? GetAppUserModelId(nint hwnd)
    {
        var iid = PropertyStoreId;
        if (NativeMethods.SHGetPropertyStoreForWindow(hwnd, iid, out var store) != 0 || store == 0)
            return null;

        try
        {
            var vtable = *(nint**)store;
            var getValue = (delegate* unmanaged[Stdcall]<nint, PropertyKey*, PropVariant*, int>)vtable[5];
            var key = AppUserModelId;
            PropVariant value = default;
            if (getValue(store, &key, &value) != 0)
                return null;

            try
            {
                const ushort VtLpwstr = 31;
                return value.Type == VtLpwstr && value.Value != 0
                    ? Marshal.PtrToStringUni(value.Value) is { Length: > 0 } text ? text : null
                    : null;
            }
            finally
            {
                _ = NativeMethods.PropVariantClear(&value);
            }
        }
        finally
        {
            var release = (delegate* unmanaged[Stdcall]<nint, uint>)(*(nint**)store)[2];
            release(store);
        }
    }

    static bool IsFrameHost(string? path) =>
        path is not null && Path.GetFileName(path).Equals("ApplicationFrameHost.exe", StringComparison.OrdinalIgnoreCase);

    static string? NameFromPath(string? path)
    {
        if (path is null)
            return null;

        if (AppNames.TryGetValue(path, out var cached))
            return cached;

        string name;
        try
        {
            name = FileVersionInfo.GetVersionInfo(path).FileDescription is { Length: > 0 } description
                ? description
                : Path.GetFileNameWithoutExtension(path);
        }
        catch (Exception)
        {
            name = Path.GetFileNameWithoutExtension(path);
        }

        AppNames[path] = name;
        return name;
    }
}
