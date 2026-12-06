using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using Quickdraw.Core;

namespace Quickdraw.App;

/// <summary>Starts a Pin's App.</summary>
static unsafe class AppLauncher
{
    static readonly Guid ActivationManagerClass = new("45BA127D-10A8-46EA-8AB7-56EA9078943C");
    static readonly Guid ActivationManagerId = new("2E941141-7F97-4756-BA1D-9DECDE894A3D");

    /// <summary>Starts the App without blocking the caller, and calls <paramref name="failed"/> on another thread if it won't start.</summary>
    public static void Launch(Pin pin, Action failed)
    {
        // Starting can take seconds, and a blocked UI thread would stall the keyboard hook.
        var thread = new Thread(() =>
        {
            if (!TryStart(pin.AppId))
                failed();
        })
        { IsBackground = true };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
    }

    static bool TryStart(string appId)
    {
        try
        {
            if (!Path.IsPathRooted(appId))
                return Activate(appId);

            var exe = ExeToStart(appId);
            if (exe is null)
                return false;

            var start = new ProcessStartInfo(exe) { UseShellExecute = true, WorkingDirectory = Path.GetDirectoryName(exe) };
            using var process = Process.Start(start);
            return true;
        }
        catch (Win32Exception e) when (e.NativeErrorCode == NativeMethods.ErrorCancelled)
        {
            // The user declined the UAC prompt, so nothing is wrong with the App.
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }

    /// <summary>
    /// The executable a Pin's path starts: the newest Version Folder's copy when the App updates into new folders, or
    /// null when none holds it.
    /// </summary>
    public static string? ExeToStart(string path) => AppPath.ExeToStart(path, FoldersIn, File.Exists);

    static IEnumerable<string> FoldersIn(string folder)
    {
        try
        {
            return [.. Directory.EnumerateDirectories(folder).Select(Path.GetFileName)];
        }
        catch (Exception)
        {
            return [];
        }
    }

    /// <summary>Starts a Store app by its AUMID.</summary>
    static bool Activate(string appUserModelId)
    {
        var clsid = ActivationManagerClass;
        var iid = ActivationManagerId;
        if (NativeMethods.CoCreateInstance(clsid, 0, NativeMethods.ClsctxLocalServer, iid, out var manager) != 0)
            return false;

        try
        {
            // The activation service opens the window, and without this Windows keeps it behind the focused App.
            _ = NativeMethods.CoAllowSetForegroundWindow(manager, 0);
            var vtable = *(nint**)manager;
            var activate = (delegate* unmanaged[Stdcall]<nint, char*, char*, int, uint*, int>)vtable[3];
            uint pid;
            fixed (char* id = appUserModelId)
                return activate(manager, id, null, NativeMethods.AoNoErrorUi, &pid) >= 0;
        }
        finally
        {
            Marshal.Release(manager);
        }
    }
}
