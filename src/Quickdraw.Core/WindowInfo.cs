namespace Quickdraw.Core;

/// <summary>Window properties that decide whether Alt+Tab lists a window.</summary>
[Flags]
public enum WindowTraits
{
    None = 0,
    Visible = 1,
    Cloaked = 2,
    ToolWindow = 4,
    AppWindow = 8,
    Owned = 16,
    NoActivate = 32,
}

public static class WindowTraitsExtensions
{
    /// <summary>Whether Alt+Tab would list a window with these traits while it is shown.</summary>
    public static bool HasListableStyle(this WindowTraits traits) =>
        !traits.HasFlag(WindowTraits.ToolWindow)
        && !traits.HasFlag(WindowTraits.NoActivate)
        && (!traits.HasFlag(WindowTraits.Owned) || traits.HasFlag(WindowTraits.AppWindow));
}

/// <summary>One top-level window from a snapshot. AppId is the executable path, or the AUMID for Store apps; CanLaunch is false when neither could be read, so AppId can't start the App.</summary>
public sealed record WindowInfo(
    WindowHandle Handle,
    string Title,
    string AppId,
    string AppName,
    WindowTraits Traits,
    bool Minimized,
    bool IsOwn,
    bool CanLaunch = true);
