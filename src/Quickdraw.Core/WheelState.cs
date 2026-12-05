namespace Quickdraw.Core;

/// <summary>A Slot's App with its Windows, most recently used first. A Pin whose App isn't running has none, and CantLaunch says the last try to launch it failed.</summary>
public sealed record AppSlot(
    string AppId,
    string Name,
    IReadOnlyList<WindowInfo> Windows,
    bool IsPinned = false,
    bool CantLaunch = false);

public enum PageKind
{
    /// <summary>Running Apps, most recently used first.</summary>
    Apps,

    /// <summary>Pins, in the order they were pinned.</summary>
    Pinned,
}

/// <summary>One set of Slots, and the Label its tab shows in the Hub. EmptyText takes the App name's place when no Slot holds an App.</summary>
public sealed record WheelPage(PageKind Kind, string Label, string EmptyText, IReadOnlyList<AppSlot> Slots);

/// <summary>What the Wheel shows. Selection is -1 when the Wheel is hidden or its Page has no Apps; WindowIndex indexes the selected Slot's Windows. Pages is empty while the Wheel is hidden. Notice is a message about the last action, until the Selection, Page or Pins change.</summary>
public sealed record WheelState(
    bool IsShown,
    IReadOnlyList<WheelPage> Pages,
    int PageIndex,
    int Selection,
    int WindowIndex,
    string? Notice = null)
{
    public IReadOnlyList<AppSlot> Slots => IsShown ? Pages[PageIndex].Slots : [];

    /// <summary>The selected App's name or, when the Page has no Apps, why.</summary>
    public string HubName => SelectedSlot?.Name ?? (IsShown ? Pages[PageIndex].EmptyText : "");

    public AppSlot? SelectedSlot => Selection >= 0 ? Slots[Selection] : null;

    public WindowInfo? SelectedWindow => SelectedSlot is { Windows.Count: > 0 } slot ? slot.Windows[WindowIndex] : null;

    /// <summary>The Hub's second line: the Notice, why the selected App can't be reached, or its Window's title.</summary>
    public string HubDetail =>
        Notice ?? (SelectedSlot is { CantLaunch: true } ? "Can't launch" : SelectedWindow?.Title ?? "");

    /// <summary>The Hub's "n/m" for an App with more than one Window, otherwise empty.</summary>
    public string WindowCounter =>
        SelectedSlot is { Windows.Count: > 1 } slot ? $"{WindowIndex + 1}/{slot.Windows.Count}" : "";
}
