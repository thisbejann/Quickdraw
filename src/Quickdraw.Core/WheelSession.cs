namespace Quickdraw.Core;

/// <summary>The Wheel's behavior: hidden, waiting to show, or open on a Page of Slots with a Selection.</summary>
public sealed class WheelSession
{
    public const int SlotCount = 8;

    /// <summary>The Pinned Page is a single Page.</summary>
    public const int MaxPins = SlotCount;

    /// <summary>A pointer closer to the Hub than this is over no Slot, so a bump of the mouse as the Wheel opens keeps the Selection.</summary>
    public const double DeadZone = 30;

    /// <summary>
    /// The pointer stops this far from the Hub, like a gamepad stick at its rim, so moving it sideways the same distance
    /// changes Slot however far the mouse was pushed.
    /// </summary>
    public const double Reach = 100;

    /// <summary>Alt+Tab held this long shows the Wheel. Released sooner, it is a Quick tap.</summary>
    public static readonly TimeSpan ShowDelay = TimeSpan.FromMilliseconds(150);

    abstract record Phase
    {
        public sealed record Hidden : Phase;

        /// <summary>Alt+Tab is down but the Wheel is not shown yet, so releasing now is a Quick tap.</summary>
        public sealed record Waiting(IReadOnlyList<WheelPage> Pages, int Selection) : Phase
        {
            public IReadOnlyList<AppSlot> Slots => Pages[0].Slots;
        }

        /// <summary>WindowIndex indexes the selected Slot's Windows; it goes back to 0 whenever the Selection moves to another Slot. StripStart is the first Window the Strip shows.</summary>
        public sealed record Open(
            IReadOnlyList<WheelPage> Pages,
            int Selection,
            int PageIndex = 0,
            int WindowIndex = 0,
            int SlotUnderPointer = -1,
            string? Notice = null,
            int StripStart = 0) : Phase
        {
            public WheelPage Page => Pages[PageIndex];

            public IReadOnlyList<AppSlot> Slots => Page.Slots;

            public Open Select(int slot) =>
                slot == Selection ? this : this with { Selection = slot, WindowIndex = 0, StripStart = 0, Notice = null };
        }
    }

    /// <summary>
    /// The processes of the Shell overlays: Start, Search, Notification Center and Quick Settings.
    /// Windows 10 hosts Search in SearchApp (2004 and later) or SearchUI (1903 and 1909).
    /// </summary>
    static readonly string[] ShellOverlays =
        ["StartMenuExperienceHost", "SearchHost", "SearchApp", "SearchUI", "ShellExperienceHost", "ShellHost"];

    readonly Func<IReadOnlyList<WindowInfo>> _snapshot;
    readonly Func<WindowHandle, bool> _stillOpen;
    readonly HashSet<string> _failedToLaunch = new(StringComparer.OrdinalIgnoreCase);
    readonly Func<string?> _foregroundProcess;
    IReadOnlyList<Pin> _pins;
    Phase _phase = new Phase.Hidden();

    /// <param name="snapshot">The desktop's windows, most recently used first.</param>
    /// <param name="stillOpen">Whether a Window from an earlier snapshot still exists, checked at Switch time.</param>
    /// <param name="pins">The saved Pins in Slot order, at most <see cref="MaxPins"/> with one per App.</param>
    /// <param name="foregroundProcess">The path or name of the process that owns the foreground window, or null.</param>
    public WheelSession(
        Func<IReadOnlyList<WindowInfo>> snapshot,
        Func<WindowHandle, bool> stillOpen,
        IReadOnlyList<Pin>? pins = null,
        Func<string?>? foregroundProcess = null)
    {
        _snapshot = snapshot;
        _stillOpen = stillOpen;
        _pins = pins ?? [];
        _foregroundProcess = foregroundProcess ?? (() => null);
    }

    public WheelState State => _phase switch
    {
        Phase.Open open =>
            new WheelState(true, open.Pages, open.PageIndex, open.Selection, open.WindowIndex, open.Notice, open.StripStart),
        _ => new WheelState(false, [], 0, -1, 0),
    };

    /// <summary>True while the host should keep sending <see cref="WheelEvent.Tick"/>.</summary>
    public bool IsWaitingToShow => _phase is Phase.Waiting;

    public IReadOnlyList<WheelEffect> Handle(WheelEvent e)
    {
        switch (_phase, e)
        {
            case (Phase.Hidden, WheelEvent.Tab tab):
                var windows = _snapshot();
                var apps = BuildAppsPages(windows);
                var runningIds = apps.SelectMany(p => p.Slots).Select(s => s.AppId).ToList();
                _failedToLaunch.RemoveWhere(id => runningIds.Any(r => AppPath.SameApp(r, id)));
                var pages = WithPins(apps);
                _phase = new Phase.Waiting(pages, InitialSelection(pages[0].Slots.Count, tab.Backward, OwnWindowInFront(windows)));
                return ShellOverlayFocused() ? [new WheelEffect.CloseShellOverlay()] : [];

            case (Phase.Waiting waiting, WheelEvent.Tab tab):
                _phase = waiting with { Selection = Step(waiting.Selection, waiting.Slots.Count, tab.Backward) };
                return [];

            // The Wheel can't draw above a Shell overlay, so Windows' own Alt+Tab takes over.
            case (Phase.Waiting, WheelEvent.Tick tick) when tick.Held >= ShowDelay && ShellOverlayFocused():
                _phase = new Phase.Hidden();
                return [new WheelEffect.FallBackToWindows()];

            case (Phase.Waiting waiting, WheelEvent.Tick tick) when tick.Held >= ShowDelay:
                _phase = new Phase.Open(waiting.Pages, waiting.Selection);
                return [new WheelEffect.Show()];

            case (Phase.Waiting, WheelEvent.Escape):
                _phase = new Phase.Hidden();
                return [];

            case (Phase.Waiting waiting, WheelEvent.AltUp):
                _phase = new Phase.Hidden();
                return SwitchEffects(waiting.Slots, waiting.Selection, 0);

            case (Phase.Open open, WheelEvent.Tab tab):
                var stepped = Step(open.Selection, open.Slots.Count, tab.Backward);
                _phase = open.Select(stepped) with { SlotUnderPointer = -1 };
                return stepped == open.Selection ? [ToHub] : [new WheelEffect.PlaySound(Sound.Tick), ToHub];

            case (Phase.Open open, WheelEvent.CycleWindow cycle)
                when open.Selection >= 0 && open.Slots[open.Selection].Windows.Count > 0:
                var window = Step(open.WindowIndex, open.Slots[open.Selection].Windows.Count, cycle.Backward);
                if (window == open.WindowIndex)
                    return [];

                var count = open.Slots[open.Selection].Windows.Count;
                var start = Compat.Clamp(open.StripStart, window - (WheelState.StripCapacity - 1), window);
                start = Compat.Clamp(start, 0, Math.Max(0, count - WheelState.StripCapacity));
                _phase = open with { WindowIndex = window, StripStart = start, Notice = null };
                return [new WheelEffect.PlaySound(Sound.Tick)];

            case (Phase.Open open, WheelEvent.StepPage step):
                return ChangePage(open, Step(open.PageIndex, open.Pages.Count, step.Backward));

            case (Phase.Open, WheelEvent.Escape):
                _phase = new Phase.Hidden();
                return [new WheelEffect.Hide()];

            case (Phase.Open open, WheelEvent.AltUp or WheelEvent.Click):
                _phase = new Phase.Hidden();

                // Hide first: the host puts the pointer back, which Windows refuses once an elevated App is in front.
                return [new WheelEffect.Hide(), .. ChooseEffects(open)];

            case (Phase.Open open, WheelEvent.RightClick) when open.Selection >= 0:
                return open.Page.Kind == PageKind.Pinned ? Unpin(open) : PinSelected(open);

            case (_, WheelEvent.LaunchFailed failed):
                return LaunchFailed(failed.Pin);

            case (Phase.Open open, WheelEvent.PointerMoved moved):
                var pointer = moved.Offset.Within(Reach);
                var under = SlotAt(pointer);
                var selection = under != open.SlotUnderPointer && under >= 0 && under < open.Slots.Count ? under : open.Selection;
                _phase = open.Select(selection) with { SlotUnderPointer = under };

                WheelEffect[] heldAtRim = pointer == moved.Offset ? [] : [new WheelEffect.MovePointer(pointer)];
                return selection == open.Selection ? heldAtRim : [new WheelEffect.PlaySound(Sound.Tick), .. heldAtRim];

            default:
                return [];
        }
    }

    /// <summary>Puts the pointer back on the Hub, so the next Flick picks a Slot from there whatever was selected.</summary>
    static readonly WheelEffect ToHub = new WheelEffect.MovePointer(new PointerOffset(0, 0));

    /// <summary>Selects the Page's first Slot and puts the pointer back on the Hub.</summary>
    IReadOnlyList<WheelEffect> ChangePage(Phase.Open open, int page)
    {
        if (page == open.PageIndex)
            return [];

        _phase = open with
        {
            PageIndex = page,
            SlotUnderPointer = -1,
            Selection = open.Pages[page].Slots.Count == 0 ? -1 : 0,
            WindowIndex = 0,
            StripStart = 0,
            Notice = null,
        };
        return [new WheelEffect.PlaySound(Sound.Tick), ToHub];
    }

    IReadOnlyList<WheelEffect> PinSelected(Phase.Open open)
    {
        var slot = open.Slots[open.Selection];
        if (slot.IsPinned)
            return [];

        if (!slot.Windows[0].CanLaunch)
        {
            _phase = open with { Notice = "Can't be pinned" };
            return [];
        }

        if (_pins.Count >= MaxPins)
        {
            _phase = open with { Notice = "Pinned Page is full" };
            return [];
        }

        _pins = [.. _pins, new Pin(slot.AppId, slot.Name)];
        _phase = open with { Pages = WithPins(open.Pages), Notice = null };
        return [new WheelEffect.PinsChanged(_pins)];
    }

    IReadOnlyList<WheelEffect> Unpin(Phase.Open open)
    {
        var pin = SelectedPin(open);
        _pins = [.. _pins.Where(p => p != pin)];
        _failedToLaunch.Remove(pin.AppId);
        _phase = open with
        {
            Pages = WithPins(open.Pages),
            Selection = Math.Min(open.Selection, _pins.Count - 1),
            WindowIndex = 0,
            StripStart = 0,
            Notice = null,
        };
        return [new WheelEffect.PinsChanged(_pins)];
    }

    /// <summary>The Pinned Page's Slots are the Pins, in order.</summary>
    Pin SelectedPin(Phase.Open open) => _pins[open.Selection];

    IReadOnlyList<WheelEffect> LaunchFailed(Pin pin)
    {
        if (_pins.Any(p => string.Equals(p.AppId, pin.AppId, StringComparison.OrdinalIgnoreCase)))
            _failedToLaunch.Add(pin.AppId);

        _phase = _phase switch
        {
            Phase.Waiting waiting => waiting with { Pages = WithPins(waiting.Pages) },
            Phase.Open open => open with { Pages = WithPins(open.Pages) },
            _ => _phase,
        };
        return [new WheelEffect.PlaySound(Sound.Error)];
    }

    /// <summary>A Switch to the Selection or, for a Pin with no Window still open, a launch.</summary>
    IReadOnlyList<WheelEffect> ChooseEffects(Phase.Open open)
    {
        var switching = SwitchEffects(open.Slots, open.Selection, open.WindowIndex);
        if (switching.Count > 0 || open.Selection < 0 || open.Page.Kind != PageKind.Pinned)
            return switching;

        var pin = SelectedPin(open);
        _failedToLaunch.Remove(pin.AppId);
        return [new WheelEffect.Launch(pin)];
    }

    /// <summary>Switches to the selected Window or, if it closed since the snapshot, to the App's most recent Window still open.</summary>
    IReadOnlyList<WheelEffect> SwitchEffects(IReadOnlyList<AppSlot> slots, int selection, int windowIndex)
    {
        if (selection < 0)
            return [];

        var windows = slots[selection].Windows;
        var selectedThenMostRecent = windows.Where((_, i) => i == windowIndex).Concat(windows.Where((_, i) => i != windowIndex));
        var target = selectedThenMostRecent.FirstOrDefault(w => _stillOpen(w.Handle));

        return target is null
            ? []
            : [new WheelEffect.PlaySound(Sound.Switch), new WheelEffect.SwitchTo(target.Handle, target.Minimized)];
    }

    static int SlotAt(PointerOffset offset)
    {
        if (offset.Length < DeadZone)
            return -1;

        var fromTop = Math.Atan2(offset.Y, offset.X) * 180 / Math.PI + 90;
        var slotAngle = 360.0 / SlotCount;
        var index = (int)Math.Floor((fromTop + slotAngle / 2) / slotAngle);
        return (index % SlotCount + SlotCount) % SlotCount;
    }

    bool ShellOverlayFocused()
    {
        var process = _foregroundProcess();
        if (process is null)
            return false;

        var name = Path.GetFileNameWithoutExtension(process);
        return ShellOverlays.Any(o => string.Equals(o, name, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Forward starts on the second Slot, because the first is the App in use.
    /// When one of Quickdraw's own windows is in use, it isn't listed, so the first Slot is the App used before it.
    /// </summary>
    static int InitialSelection(int count, bool backward, bool ownWindowInFront) =>
        count == 0 ? -1 : backward ? count - 1 : ownWindowInFront ? 0 : Math.Min(1, count - 1);

    static bool OwnWindowInFront(IReadOnlyList<WindowInfo> newestFirst) =>
        newestFirst.FirstOrDefault(IsShown)?.IsOwn == true;

    static int Step(int selection, int count, bool backward) =>
        count == 0 ? -1 : (selection + (backward ? -1 : 1) + count) % count;

    static bool IsShown(WindowInfo w) =>
        w.Traits.HasFlag(WindowTraits.Visible)
        && !w.Traits.HasFlag(WindowTraits.Cloaked)
        && w.Traits.HasListableStyle();

    static bool IsListed(WindowInfo w) => IsShown(w) && !w.IsOwn;

    /// <summary>The Apps Pages, at least one even with nothing open.</summary>
    static List<WheelPage> BuildAppsPages(IReadOnlyList<WindowInfo> windows)
    {
        var chunks = BuildSlots(windows)
            .Select((slot, i) => (slot, page: i / SlotCount))
            .GroupBy(x => x.page, x => x.slot)
            .Select(page => page.ToArray())
            .DefaultIfEmpty([])
            .ToList();
        return [.. chunks.Select((slots, i) => new WheelPage(PageKind.Apps, AppsLabel(i, chunks.Count), "Nothing open", slots))];
    }

    /// <summary>The Apps Pages with their pinned Slots marked, then the Pinned Page. Any Pinned Page passed in is replaced.</summary>
    List<WheelPage> WithPins(IReadOnlyList<WheelPage> pages)
    {
        var apps = pages.Where(p => p.Kind == PageKind.Apps).ToList();
        var running = apps.SelectMany(p => p.Slots).ToList();
        var pinSlots = _pins.Select(pin =>
        {
            var windows = running.FirstOrDefault(s => AppPath.SameApp(s.AppId, pin.AppId))?.Windows ?? [];
            var cantLaunch = windows.Count == 0 && _failedToLaunch.Contains(pin.AppId);
            return new AppSlot(pin.AppId, pin.Name, windows, IsPinned: true, cantLaunch);
        });

        return
        [
            .. apps.Select(p => p with { Slots = [.. p.Slots.Select(s => s with { IsPinned = _pins.Any(pin => AppPath.SameApp(pin.AppId, s.AppId)) })] }),
            new WheelPage(PageKind.Pinned, "Pinned", "No Pins yet", [.. pinSlots]),
        ];
    }

    /// <summary>Only the first tab says "Apps" ("Apps 1", "2", "3"), so the tabs of many Pages still fit in the Hub.</summary>
    static string AppsLabel(int index, int count) => (index, count) switch
    {
        (_, 1) => "Apps",
        (0, _) => "Apps 1",
        _ => $"{index + 1}",
    };

    static IEnumerable<AppSlot> BuildSlots(IReadOnlyList<WindowInfo> windows) =>
        windows
            .Where(IsListed)
            .GroupBy(w => w.AppId, StringComparer.OrdinalIgnoreCase)
            .Select(g => new AppSlot(g.Key, g.First().AppName, g.ToList()));
}
