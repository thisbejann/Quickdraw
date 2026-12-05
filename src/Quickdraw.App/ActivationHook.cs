using Quickdraw.Core;

namespace Quickdraw.App;

/// <summary>Reports the window that is active at install, each one that becomes active after it, and windows that close.</summary>
sealed class ActivationHook : IDisposable
{
    readonly RecentWindows _recent;
    readonly WinEventProc _proc;
    readonly List<nint> _hooks = [];

    ActivationHook(RecentWindows recent)
    {
        _recent = recent;
        _proc = Callback;
    }

    public static ActivationHook? TryInstall(RecentWindows recent)
    {
        var hook = new ActivationHook(recent);
        if (!hook.Listen(NativeMethods.EventSystemForeground) || !hook.Listen(NativeMethods.EventObjectDestroy))
        {
            hook.Dispose();
            return null;
        }

        hook.ReportActive();
        return hook;
    }

    /// <summary>Reports the window that is active now. Windows sometimes sends no event for an activation.</summary>
    public void ReportActive() => Report(NativeMethods.GetForegroundWindow());

    public void Dispose()
    {
        foreach (var hook in _hooks)
            NativeMethods.UnhookWinEvent(hook);
        _hooks.Clear();
    }

    bool Listen(uint eventId)
    {
        var hook = NativeMethods.SetWinEventHook(
            eventId, eventId, 0, _proc, 0, 0, NativeMethods.WinEventSkipOwnProcess);
        if (hook == 0)
            return false;

        _hooks.Add(hook);
        return true;
    }

    void Callback(nint hook, uint eventId, nint hwnd, int objectId, int childId, uint thread, uint time)
    {
        if (objectId != NativeMethods.ObjIdWindow || hwnd == 0)
            return;

        try
        {
            if (eventId == NativeMethods.EventObjectDestroy)
                _recent.Closed(new WindowHandle(hwnd));
            else
                Report(hwnd);
        }
        catch (Exception)
        {
            // A missed activation is better than a crash that takes Alt+Tab down.
        }
    }

    void Report(nint hwnd) => _recent.Activated(WithOwners(hwnd));

    static IEnumerable<(WindowHandle, WindowTraits)> WithOwners(nint hwnd)
    {
        for (; hwnd != 0; hwnd = NativeMethods.GetWindow(hwnd, NativeMethods.GwOwner))
            yield return (new WindowHandle(hwnd), WindowSnapshot.GetTraits(hwnd));
    }
}
