namespace Quickdraw.Core.Tests;

public class PinTests
{
    static int _next;

    static readonly WheelEvent Open = new WheelEvent.Tab(false);
    static readonly WheelEvent RightClick = new WheelEvent.RightClick();
    static readonly WheelEvent PinnedPage = new WheelEvent.StepPage(true);
    static readonly WheelEvent AppsPage = new WheelEvent.StepPage(false);
    static readonly WheelEffect Error = new WheelEffect.PlaySound(Sound.Error);

    static WindowInfo Win(string appId, bool minimized = false) =>
        new(new WindowHandle(++_next), $"w{_next}", appId, $"name of {appId}", WindowTraits.Visible, minimized, false);

    static Pin PinOf(string appId) => new(appId, $"name of {appId}");

    static string[] AppRange(int count) => [.. Enumerable.Range(0, count).Select(i => $"app{i}")];

    static IReadOnlyList<Pin> Pins(params string[] appIds) => [.. appIds.Select(PinOf)];

    /// <summary>A session with its Wheel open on the first Apps Page.</summary>
    static WheelSession OpenSession(IReadOnlyList<WindowInfo> windows, IReadOnlyList<Pin>? pins = null)
    {
        var s = new WheelSession(() => windows, _ => true, pins);
        Reopen(s);
        return s;
    }

    static void Reopen(WheelSession s)
    {
        s.Handle(new WheelEvent.Escape());
        s.Handle(Open);
        s.Handle(new WheelEvent.Tick(WheelSession.ShowDelay));
    }

    /// <summary>Selects a Slot of the current Page with Tab.</summary>
    static void Select(WheelSession s, int slot)
    {
        while (s.State.Selection != slot)
            s.Handle(Open);
    }

    static void AimAt(WheelSession s, int slot) => s.Handle(Pointer.Toward(slot * 45));

    static void AimAtHub(WheelSession s) => s.Handle(Pointer.At(0, 0));

    static IReadOnlyList<Pin> Changed(IReadOnlyList<WheelEffect> effects) =>
        Assert.IsType<WheelEffect.PinsChanged>(Assert.Single(effects)).Pins;

    static IReadOnlyList<AppSlot> PinnedSlots(WheelSession s) => s.State.Pages.Single(p => p.Kind == PageKind.Pinned).Slots;

    static string[] PinnedIds(WheelSession s) => [.. PinnedSlots(s).Select(x => x.AppId)];

    [Fact]
    public void Handle_Open_PinnedPageIsLastAndKindsMatch()
    {
        var s = OpenSession([.. AppRange(9).Select(id => Win(id))]);

        Assert.Equal([PageKind.Apps, PageKind.Apps, PageKind.Pinned], s.State.Pages.Select(p => p.Kind));
    }

    [Fact]
    public void Handle_OpenWithPins_PinnedPageKeepsPinOrderWithRunningWindows()
    {
        var b = Win("b");
        var s = OpenSession([Win("a"), b], Pins("closed", "B", "a"));

        Assert.Equal(["closed", "B", "a"], PinnedIds(s));
        Assert.Empty(PinnedSlots(s)[0].Windows);
        Assert.Equal([b], PinnedSlots(s)[1].Windows);
        Assert.All(PinnedSlots(s), slot => Assert.True(slot.IsPinned));
    }

    [Fact]
    public void Handle_OpenWithPins_MarksPinnedSlotsOnAppsPages()
    {
        var s = OpenSession([Win("a"), Win("b")], Pins("B"));

        Assert.Equal([false, true], s.State.Slots.Select(x => x.IsPinned));
    }

    [Fact]
    public void Handle_RightClickOnAppsPage_PinsSelectedAppInOrder()
    {
        var s = OpenSession([Win("a"), Win("b"), Win("c")]);

        var first = Changed(s.Handle(RightClick));
        Select(s, 0);
        var second = Changed(s.Handle(RightClick));

        Assert.Equal(Pins("b"), first);
        Assert.Equal(Pins("b", "a"), second);
        Assert.Equal(["b", "a"], PinnedIds(s));
        Assert.Equal([true, true, false], s.State.Slots.Select(x => x.IsPinned));
    }

    [Fact]
    public void Handle_RightClickOnPinnedApp_DoesNothing()
    {
        var s = OpenSession([Win("a"), Win("b")], Pins("B"));

        Assert.Empty(s.Handle(RightClick));
        Assert.Equal(["B"], PinnedIds(s));
    }

    [Fact]
    public void Handle_RightClick_ReplacesPagesSoTheViewRedraws()
    {
        var s = OpenSession([Win("a"), Win("b")]);
        var before = s.State.Pages;

        s.Handle(RightClick);

        Assert.NotSame(before, s.State.Pages);
    }

    [Fact]
    public void Handle_RightClickNinthApp_ShowsFullNoticeAndPinsNothing()
    {
        var s = OpenSession([Win("a"), Win("b")], Pins(AppRange(WheelSession.MaxPins)));

        var effects = s.Handle(RightClick);

        Assert.Empty(effects);
        Assert.Equal("Pinned Page is full", s.State.HubDetail);
        Assert.Equal(AppRange(WheelSession.MaxPins), PinnedIds(s));
    }

    [Fact]
    public void Handle_RightClickEighthApp_Pins()
    {
        var s = OpenSession([Win("a"), Win("b")], Pins(AppRange(WheelSession.MaxPins - 1)));

        Assert.Equal(WheelSession.MaxPins, Changed(s.Handle(RightClick)).Count);
    }

    static WheelSession OpenWithFullNotice()
    {
        var s = OpenSession([Win("a"), Win("b"), Win("b")], Pins(AppRange(WheelSession.MaxPins)));
        s.Handle(RightClick);
        return s;
    }

    [Fact]
    public void Handle_StayingOnSlot_KeepsNotice()
    {
        var s = OpenWithFullNotice();

        AimAtHub(s);

        Assert.Equal("Pinned Page is full", s.State.HubDetail);
    }

    [Fact]
    public void Handle_CycleWindow_ClearsNotice()
    {
        var s = OpenWithFullNotice();

        s.Handle(new WheelEvent.CycleWindow(false));

        Assert.Equal(s.State.SelectedWindow!.Title, s.State.HubDetail);
    }

    [Fact]
    public void Handle_RightClickOnAppThatCantLaunch_ShowsNoticeAndPinsNothing()
    {
        var s = OpenSession([Win("a"), Win("pid:7") with { CanLaunch = false }]);

        Assert.Empty(s.Handle(RightClick));
        Assert.Equal("Can't be pinned", s.State.HubDetail);
        Assert.Empty(PinnedIds(s));
    }

    [Fact]
    public void Handle_RightClickWithPointerOnHub_ActsOnSelection()
    {
        var s = OpenSession([Win("a")], Pins("x", "y"));
        AimAtHub(s);
        s.Handle(RightClick);
        Assert.Equal(["x", "y", "a"], PinnedIds(s));

        s.Handle(PinnedPage);
        AimAtHub(s);
        s.Handle(RightClick);

        Assert.Equal(["y", "a"], PinnedIds(s));
    }

    [Fact]
    public void Handle_RightClickAfterTab_ActsOnSlotTabSelected()
    {
        var s = OpenSession([Win("a")], Pins("x", "y", "z"));
        s.Handle(PinnedPage);
        AimAt(s, 0);

        s.Handle(Open);
        s.Handle(RightClick);

        Assert.Equal(["x", "z"], PinnedIds(s));
    }

    [Fact]
    public void Handle_SecondRightClickAfterUnpinningLastSlot_UnpinsTheNewSelection()
    {
        var s = OpenSession([Win("a")], Pins("x", "y"));
        s.Handle(PinnedPage);
        Select(s, 1);
        s.Handle(RightClick);

        s.Handle(RightClick);
        Assert.Empty(PinnedIds(s));
    }

    [Fact]
    public void Handle_NewSelection_ClearsNotice()
    {
        var s = OpenWithFullNotice();

        s.Handle(Open);

        Assert.Equal(s.State.SelectedWindow!.Title, s.State.HubDetail);
    }

    [Fact]
    public void Handle_PageChange_ClearsNotice()
    {
        var s = OpenWithFullNotice();

        s.Handle(AppsPage);

        Assert.Null(s.State.Notice);
    }

    [Fact]
    public void Handle_RightClickWithNoSelection_DoesNothing()
    {
        var s = OpenSession([Win("a")]);
        s.Handle(PinnedPage);

        Assert.Empty(s.Handle(RightClick));
    }

    [Fact]
    public void Handle_RightClickWhileWaiting_DoesNothing()
    {
        var s = new WheelSession(() => [Win("a")], _ => true);
        s.Handle(Open);

        Assert.Empty(s.Handle(RightClick));
    }

    [Fact]
    public void Handle_RightClickOnPin_Unpins()
    {
        var s = OpenSession([Win("a")], Pins("x", "y", "z"));
        s.Handle(PinnedPage);
        Select(s, 1);

        var changed = Changed(s.Handle(RightClick));

        Assert.Equal(Pins("x", "z"), changed);
        Assert.Equal(["x", "z"], PinnedIds(s));
        Assert.Equal(1, s.State.Selection);
    }

    [Fact]
    public void Handle_UnpinLastSlot_SelectionMovesBackAndWindowIndexResets()
    {
        var s = OpenSession([Win("y"), Win("y")], Pins("x", "y"));
        s.Handle(PinnedPage);
        Select(s, 1);
        s.Handle(new WheelEvent.CycleWindow(false));

        s.Handle(RightClick);

        Assert.Equal(0, s.State.Selection);
        Assert.Equal(0, s.State.WindowIndex);
    }

    [Fact]
    public void Handle_UnpinOnlyPin_LeavesNoSelectionAndUnmarksTheApp()
    {
        var s = OpenSession([Win("a")], Pins("a"));
        s.Handle(PinnedPage);

        var changed = Changed(s.Handle(RightClick));

        Assert.Empty(changed);
        Assert.Equal(-1, s.State.Selection);
        Assert.Equal("No Pins yet", s.State.HubName);
        Assert.False(s.State.Pages[0].Slots[0].IsPinned);
    }

    [Fact]
    public void Handle_AltUpOnRunningPin_SwitchesToMostRecentWindow()
    {
        var b = Win("b", minimized: true);
        var s = OpenSession([Win("a"), b, Win("b")], Pins("b"));
        s.Handle(PinnedPage);

        var effects = s.Handle(new WheelEvent.AltUp());

        Assert.Equal([new WheelEffect.Hide(), new WheelEffect.PlaySound(Sound.Switch), new WheelEffect.SwitchTo(b.Handle, true)], effects);
    }

    [Fact]
    public void Handle_ClickOnClosedPin_HidesThenLaunches()
    {
        var s = OpenSession([Win("a")], Pins("x"));
        s.Handle(PinnedPage);

        var effects = s.Handle(new WheelEvent.Click());

        Assert.Equal([new WheelEffect.Hide(), new WheelEffect.Launch(PinOf("x"))], effects);
        Assert.False(s.State.IsShown);
    }

    [Fact]
    public void Handle_AltUpOnPinWhoseWindowsClosedSinceSnapshot_Launches()
    {
        var s = new WheelSession(() => [Win("x")], _ => false, Pins("x"));
        Reopen(s);
        s.Handle(PinnedPage);

        Assert.Equal([new WheelEffect.Hide(), new WheelEffect.Launch(PinOf("x"))], s.Handle(new WheelEvent.AltUp()));
    }

    [Fact]
    public void Handle_ClosedPin_HubShowsNameWithoutWindowAndCycleDoesNothing()
    {
        var s = OpenSession([Win("a")], Pins("x"));
        s.Handle(PinnedPage);

        Assert.Empty(s.Handle(new WheelEvent.CycleWindow(false)));
        Assert.Null(s.State.SelectedWindow);
        Assert.Equal("name of x", s.State.HubName);
        Assert.Equal("", s.State.HubDetail);
        Assert.Equal("", s.State.WindowCounter);
    }

    /// <summary>A Wheel whose launch of the closed Pin "x" failed after it closed.</summary>
    static WheelSession AfterFailedLaunch(IReadOnlyList<WindowInfo> windows)
    {
        var s = OpenSession(windows, Pins("x"));
        s.Handle(PinnedPage);
        s.Handle(new WheelEvent.AltUp());
        s.Handle(new WheelEvent.LaunchFailed(PinOf("x")));
        return s;
    }

    [Fact]
    public void Handle_LaunchFailed_PlaysErrorAndPinStaysAsCantLaunch()
    {
        var s = OpenSession([Win("a")], Pins("x"));

        var effects = s.Handle(new WheelEvent.LaunchFailed(PinOf("x")));
        s.Handle(PinnedPage);

        Assert.Equal([Error], effects);
        Assert.True(s.State.SelectedSlot!.CantLaunch);
        Assert.Equal("Can't launch", s.State.HubDetail);
    }

    [Fact]
    public void Handle_LaunchFailedWhileHidden_NextOpenShowsCantLaunch()
    {
        var s = AfterFailedLaunch([Win("a")]);

        Reopen(s);

        Assert.True(PinnedSlots(s)[0].CantLaunch);
        Assert.Equal(["x"], PinnedIds(s));
    }

    [Fact]
    public void Handle_LaunchFailedWhileWaiting_IsShownOnceOpen()
    {
        var s = new WheelSession(() => [Win("a")], _ => true, Pins("x"));
        s.Handle(Open);

        var effects = s.Handle(new WheelEvent.LaunchFailed(PinOf("x")));
        s.Handle(new WheelEvent.Tick(WheelSession.ShowDelay));

        Assert.Equal([Error], effects);
        Assert.True(PinnedSlots(s)[0].CantLaunch);
    }

    [Fact]
    public void Handle_LaunchFailedForUnpinnedApp_NotRememberedWhenPinned()
    {
        List<WindowInfo> windows = [Win("a")];
        var s = OpenSession(windows);

        var effects = s.Handle(new WheelEvent.LaunchFailed(PinOf("a")));
        s.Handle(RightClick);

        Assert.Equal([Error], effects);
        windows.Clear();
        Reopen(s);
        Assert.False(PinnedSlots(s)[0].CantLaunch);
    }

    [Fact]
    public void Handle_AppSeenRunningAfterFailure_ForgetsTheFailure()
    {
        List<WindowInfo> windows = [Win("a")];
        var s = AfterFailedLaunch(windows);
        windows.Add(Win("X"));
        Reopen(s);
        Assert.False(PinnedSlots(s)[0].CantLaunch);

        windows.RemoveAt(1);
        Reopen(s);

        Assert.False(PinnedSlots(s)[0].CantLaunch);
    }

    [Fact]
    public void Handle_LaunchFailedForRunningApp_IsNotCantLaunch()
    {
        var s = OpenSession([Win("x")], Pins("x"));

        s.Handle(new WheelEvent.LaunchFailed(PinOf("x")));

        Assert.False(PinnedSlots(s)[0].CantLaunch);
    }

    [Fact]
    public void Handle_RetryAfterFailure_LaunchesAndStartsClean()
    {
        var s = AfterFailedLaunch([Win("a")]);
        Reopen(s);
        s.Handle(PinnedPage);

        var effects = s.Handle(new WheelEvent.AltUp());
        Reopen(s);

        Assert.Equal([new WheelEffect.Hide(), new WheelEffect.Launch(PinOf("x"))], effects);
        Assert.False(PinnedSlots(s)[0].CantLaunch);
    }

    const string OldDiscord = @"C:\Users\u\AppData\Local\Discord\app-1.0.9034\Discord.exe";
    const string NewDiscord = @"c:\users\u\appdata\local\discord\app-1.0.10000\discord.exe";

    [Fact]
    public void Handle_PinnedAppRunsFromNewerVersionFolder_PinShowsItsWindowsAndAppsSlotIsMarked()
    {
        var discord = Win(NewDiscord);
        var s = OpenSession([Win("a"), discord], Pins(OldDiscord));

        Assert.Equal([discord], PinnedSlots(s)[0].Windows);
        Assert.Equal([false, true], s.State.Slots.Select(x => x.IsPinned));
    }

    [Fact]
    public void Handle_AltUpOnPinRunningFromNewerVersionFolder_Switches()
    {
        var discord = Win(NewDiscord);
        var s = OpenSession([Win("a"), discord], Pins(OldDiscord));
        s.Handle(PinnedPage);

        var effects = s.Handle(new WheelEvent.AltUp());

        Assert.Equal([new WheelEffect.Hide(), new WheelEffect.PlaySound(Sound.Switch), new WheelEffect.SwitchTo(discord.Handle, false)], effects);
    }

    [Fact]
    public void Handle_RightClickOnNewerVersionOfPinnedApp_DoesNotPinTwice()
    {
        var s = OpenSession([Win("a"), Win(NewDiscord)], Pins(OldDiscord));

        Assert.Empty(s.Handle(RightClick));
        Assert.Equal([OldDiscord], PinnedIds(s));
    }

    [Fact]
    public void Handle_UnpinWhileNewerVersionRuns_UnmarksTheAppsSlot()
    {
        var s = OpenSession([Win(NewDiscord)], Pins(OldDiscord));
        s.Handle(PinnedPage);

        Assert.Empty(Changed(s.Handle(RightClick)));
        Assert.False(s.State.Pages[0].Slots[0].IsPinned);
    }

    [Fact]
    public void Handle_OtherVersionOfAnotherApp_IsNotThePin()
    {
        var other = @"C:\Users\u\AppData\Local\Slack\app-4.0\slack.exe";
        var s = OpenSession([Win(other)], Pins(OldDiscord));
        s.Handle(PinnedPage);

        Assert.Empty(PinnedSlots(s)[0].Windows);
        Assert.Equal([new WheelEffect.Hide(), new WheelEffect.Launch(PinOf(OldDiscord))], s.Handle(new WheelEvent.AltUp()));
    }

    [Fact]
    public void Handle_NewerVersionSeenRunningAfterFailure_ForgetsTheFailure()
    {
        List<WindowInfo> windows = [Win("a")];
        var s = OpenSession(windows, Pins(OldDiscord));
        s.Handle(new WheelEvent.LaunchFailed(PinOf(OldDiscord)));
        windows.Add(Win(NewDiscord));
        Reopen(s);

        windows.RemoveAt(1);
        Reopen(s);

        Assert.False(PinnedSlots(s)[0].CantLaunch);
    }

    [Fact]
    public void Strip_RunningPinWithSeveralWindows_ShowsOnThePinnedPage()
    {
        var windows = new[] { Win("a"), Win("a"), Win("a"), Win("a"), Win("a"), Win("a"), Win("b") };
        var s = OpenSession(windows, Pins("a"));
        s.Handle(PinnedPage);

        var strip = Assert.IsType<StripView>(s.State.Strip);
        Assert.Equal([0, 1, 2, 3, 4], strip.Items.Select(x => x.WindowIndex));
        Assert.Equal((0, 1), (strip.HiddenBefore, strip.HiddenAfter));
    }

    [Fact]
    public void Strip_RunningPinWithOneWindow_ShowsOnThePinnedPage()
    {
        var window = Win("a");
        var s = OpenSession([window, Win("b")], Pins("a"));
        s.Handle(PinnedPage);

        var strip = Assert.IsType<StripView>(s.State.Strip);
        Assert.True(strip.IsSingle);
        Assert.Equal(window, strip.Items[0].Window);
    }

    [Fact]
    public void Strip_PinThatIsNotRunning_Absent()
    {
        var s = OpenSession([Win("b")], Pins("closed"));
        s.Handle(PinnedPage);

        Assert.Null(s.State.Strip);
    }
}
