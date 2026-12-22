namespace Quickdraw.Core.Tests;

public class WheelSessionTests
{
    const WindowTraits Normal = WindowTraits.Visible;

    static int _next;

    static WindowInfo Win(
        string appId,
        WindowTraits traits = Normal,
        bool minimized = false,
        bool own = false,
        string? name = null) =>
        new(new WindowHandle(++_next), $"w{_next}", appId, name ?? appId, traits, minimized, own);

    static WheelSession Session(params WindowInfo[] windows) => new(() => windows, _ => true);

    static WheelEvent Fwd => new WheelEvent.Tab(false);

    static WheelEvent Back => new WheelEvent.Tab(true);

    static WheelEvent Older => new WheelEvent.CycleWindow(false);

    static WheelEvent Newer => new WheelEvent.CycleWindow(true);

    static IReadOnlyList<WheelEffect> ReachShowDelay(WheelSession s) => s.Handle(new WheelEvent.Tick(WheelSession.ShowDelay));

    static string[] Ids(WheelSession s) => [.. s.State.Slots.Select(x => x.AppId)];

    [Theory]
    [InlineData(WindowTraits.Visible | WindowTraits.Cloaked)]
    [InlineData(WindowTraits.Visible | WindowTraits.ToolWindow)]
    [InlineData(WindowTraits.Visible | WindowTraits.Owned)]
    [InlineData(WindowTraits.Visible | WindowTraits.NoActivate)]
    [InlineData(WindowTraits.None)]
    public void Handle_OpenExcludedTrait_WindowNotListed(WindowTraits traits)
    {
        var s = Session(Win("a"), Win("hidden", traits));

        s.Handle(Fwd);
        ReachShowDelay(s);

        Assert.Equal(["a"], Ids(s));
    }

    [Fact]
    public void Handle_OpenOwnWindow_NotListed()
    {
        var s = Session(Win("a"), Win("us", own: true));

        s.Handle(Fwd);
        ReachShowDelay(s);

        Assert.Equal(["a"], Ids(s));
    }

    [Fact]
    public void Handle_OpenOwnedAppWindow_Listed()
    {
        var s = Session(Win("a", Normal | WindowTraits.AppWindow | WindowTraits.Owned));

        s.Handle(Fwd);
        ReachShowDelay(s);

        Assert.Equal(["a"], Ids(s));
    }

    [Theory]
    [InlineData(WindowTraits.Cloaked)]
    [InlineData(WindowTraits.ToolWindow)]
    [InlineData(WindowTraits.NoActivate)]
    public void Handle_OpenAppWindowWithOtherExclusion_NotListed(WindowTraits excluded)
    {
        var s = Session(Win("a", Normal | WindowTraits.AppWindow | excluded));

        s.Handle(Fwd);
        ReachShowDelay(s);

        Assert.Empty(s.State.Slots);
    }

    [Fact]
    public void Handle_OpenSameExeDifferentCase_GroupedIntoOneSlot()
    {
        var s = Session(Win(@"C:\Apps\Edge.exe"), Win(@"c:\apps\edge.EXE"), Win("b"));

        s.Handle(Fwd);
        ReachShowDelay(s);

        Assert.Equal(2, s.State.Slots.Count);
        Assert.Equal(2, s.State.Slots[0].Windows.Count);
    }

    [Fact]
    public void Handle_OpenStoreAppsFromSameHost_StaySeparateByAumid()
    {
        var s = Session(Win("Microsoft.Calc!App"), Win("Microsoft.Photos!App"));

        s.Handle(Fwd);
        ReachShowDelay(s);

        Assert.Equal(["Microsoft.Calc!App", "Microsoft.Photos!App"], Ids(s));
    }

    [Fact]
    public void Handle_OpenSlots_FollowSnapshotOrderOfFirstAppearance()
    {
        var s = Session(Win("a"), Win("b"), Win("a"), Win("c"));

        s.Handle(Fwd);
        ReachShowDelay(s);

        Assert.Equal(["a", "b", "c"], Ids(s));
        Assert.Equal(2, s.State.Slots[0].Windows.Count);
    }

    [Fact]
    public void Handle_OpenSlotName_ComesFromFirstWindow()
    {
        var s = Session(Win("a", name: "Alpha"), Win("a", name: "Other"));

        s.Handle(Fwd);
        ReachShowDelay(s);

        Assert.Equal("Alpha", s.State.Slots[0].Name);
    }

    [Fact]
    public void Handle_TabForwardHeld_ShowsWithSecondSlotSelected()
    {
        var s = Session(Win("a"), Win("b"), Win("c"));
        s.Handle(Fwd);

        var effects = ReachShowDelay(s);

        Assert.Equal([new WheelEffect.Show()], effects);
        Assert.True(s.State.IsShown);
        Assert.Equal(1, s.State.Selection);
    }

    [Fact]
    public void Handle_TabBackward_SelectsLastSlot()
    {
        var s = Session(Win("a"), Win("b"), Win("c"));

        s.Handle(Back);
        ReachShowDelay(s);

        Assert.Equal(2, s.State.Selection);
    }

    [Fact]
    public void Handle_TabWithOneApp_SelectsSlotZeroEitherDirection()
    {
        var f = Session(Win("a"));
        var b = Session(Win("a"));

        f.Handle(Fwd);
        ReachShowDelay(f);
        b.Handle(Back);
        ReachShowDelay(b);

        Assert.Equal(0, f.State.Selection);
        Assert.Equal(0, b.State.Selection);
    }

    [Fact]
    public void Handle_TabWithNoApps_ShowsWithNoSelection()
    {
        var s = Session();
        s.Handle(Fwd);

        var effects = ReachShowDelay(s);

        Assert.Equal([new WheelEffect.Show()], effects);
        Assert.True(s.State.IsShown);
        Assert.Equal(-1, s.State.Selection);
    }

    [Fact]
    public void Handle_TabWhileOpen_StepsForwardAndWraps()
    {
        var s = Session(Win("a"), Win("b"), Win("c"));
        s.Handle(Fwd);
        ReachShowDelay(s);

        var e1 = s.Handle(Fwd);
        var afterFirst = s.State.Selection;
        s.Handle(Fwd);

        Assert.Contains(new WheelEffect.PlaySound(Sound.Tick), e1);
        Assert.Equal(2, afterFirst);
        Assert.Equal(0, s.State.Selection);
    }

    [Fact]
    public void Handle_BackwardTabWhileOpen_StepsBackAndWraps()
    {
        var s = Session(Win("a"), Win("b"), Win("c"));
        s.Handle(Fwd);
        ReachShowDelay(s);

        s.Handle(Back);
        var afterFirst = s.State.Selection;
        s.Handle(Back);

        Assert.Equal(0, afterFirst);
        Assert.Equal(2, s.State.Selection);
    }

    [Fact]
    public void Handle_TabWhileOpenWithNoApps_KeepsNoSelection()
    {
        var s = Session();
        s.Handle(Fwd);
        ReachShowDelay(s);

        s.Handle(Fwd);

        Assert.Equal(-1, s.State.Selection);
    }

    [Fact]
    public void Handle_Escape_HidesWithoutSwitching()
    {
        var s = Session(Win("a"), Win("b"));
        s.Handle(Fwd);
        ReachShowDelay(s);

        var effects = s.Handle(new WheelEvent.Escape());

        Assert.Equal([new WheelEffect.Hide()], effects);
        Assert.False(s.State.IsShown);
        Assert.Equal(-1, s.State.Selection);
    }

    [Fact]
    public void Handle_AltUp_HidesThenSwitchesToSelectedAppsMostRecentWindow()
    {
        var b1 = Win("b");
        var s = Session(Win("a"), b1, Win("b"));
        s.Handle(Fwd);
        ReachShowDelay(s);

        var effects = s.Handle(new WheelEvent.AltUp());

        Assert.Equal([new WheelEffect.Hide(), new WheelEffect.PlaySound(Sound.Switch), new WheelEffect.SwitchTo(b1.Handle, false)], effects);
        Assert.False(s.State.IsShown);
    }

    [Fact]
    public void Handle_AltUpOnMinimizedWindow_RequestsRestore()
    {
        var b = Win("b", minimized: true);
        var s = Session(Win("a"), b);
        s.Handle(Fwd);
        ReachShowDelay(s);

        var effects = s.Handle(new WheelEvent.AltUp());

        Assert.Contains(new WheelEffect.SwitchTo(b.Handle, true), effects);
    }

    [Fact]
    public void Handle_AltUpAfterStepping_SwitchesToSteppedSlot()
    {
        var c = Win("c");
        var s = Session(Win("a"), Win("b"), c);
        s.Handle(Fwd);
        ReachShowDelay(s);
        s.Handle(Fwd);

        var effects = s.Handle(new WheelEvent.AltUp());

        Assert.Contains(new WheelEffect.SwitchTo(c.Handle, false), effects);
    }

    [Fact]
    public void Handle_AltUpWithNoApps_OnlyHides()
    {
        var s = Session();
        s.Handle(Fwd);
        ReachShowDelay(s);

        var effects = s.Handle(new WheelEvent.AltUp());

        Assert.Equal([new WheelEffect.Hide()], effects);
    }

    [Fact]
    public void Handle_OpenBackwardWithMoreThanEightApps_SelectsLastSlotOfFirstPage()
    {
        var s = Session([.. Enumerable.Range(0, 12).Select(i => Win($"app{i}"))]);

        s.Handle(Back);
        ReachShowDelay(s);

        Assert.Equal(WheelSession.SlotCount, s.State.Slots.Count);
        Assert.Equal("app0", s.State.Slots[0].AppId);
        Assert.Equal(7, s.State.Selection);
    }

    [Fact]
    public void Handle_EscapeOrAltUpWhileHidden_DoesNothing()
    {
        var s = Session(Win("a"), Win("b"));

        var esc = s.Handle(new WheelEvent.Escape());
        var up = s.Handle(new WheelEvent.AltUp());

        Assert.Empty(esc);
        Assert.Empty(up);
        Assert.False(s.State.IsShown);
    }

    [Fact]
    public void Handle_ReopenAfterHide_TakesFreshSnapshot()
    {
        List<WindowInfo> windows = [Win("a"), Win("b")];
        var s = new WheelSession(() => windows, _ => true);
        s.Handle(Fwd);
        ReachShowDelay(s);
        s.Handle(new WheelEvent.Escape());
        windows.Add(Win("c"));

        s.Handle(Fwd);
        ReachShowDelay(s);

        Assert.Equal(["a", "b", "c"], Ids(s));
    }

    static WheelSession OpenWith(int apps)
    {
        var s = Session([.. Enumerable.Range(0, apps).Select(i => Win($"app{i}"))]);
        s.Handle(Fwd);
        ReachShowDelay(s);
        return s;
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(45, 1)]
    [InlineData(90, 2)]
    [InlineData(180, 4)]
    [InlineData(270, 6)]
    [InlineData(315, 7)]
    public void Handle_PointerAtSlotCenter_SelectsThatSlot(double degrees, int slot)
    {
        var s = OpenWith(8);

        s.Handle(Pointer.Toward(degrees));

        Assert.Equal(slot, s.State.Selection);
    }

    [Theory]
    [InlineData(22, 0)]
    [InlineData(23, 1)]
    [InlineData(338, 0)]
    [InlineData(337, 7)]
    [InlineData(-10, 0)]
    public void Handle_PointerNearSlotBoundary_SelectsSlotUnderPointer(double degrees, int slot)
    {
        var s = OpenWith(8);
        s.Handle(Pointer.Toward(180));

        s.Handle(Pointer.Between((180, 60), (degrees, 60)));

        Assert.Equal(slot, s.State.Selection);
    }

    [Fact]
    public void Handle_PointerInDeadZone_KeepsSelection()
    {
        var s = OpenWith(8);

        s.Handle(Pointer.Toward(180, distance: 29));

        Assert.Equal(1, s.State.Selection);
    }

    [Fact]
    public void Handle_PointerJustOutsideDeadZone_Selects()
    {
        var s = OpenWith(8);

        s.Handle(Pointer.Toward(180, distance: 31));

        Assert.Equal(4, s.State.Selection);
    }

    [Fact]
    public void Handle_PointerAtEmptySlot_KeepsSelection()
    {
        var s = OpenWith(3);

        s.Handle(Pointer.Toward(180));

        Assert.Equal(1, s.State.Selection);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(90, 2)]
    [InlineData(135, 3)]
    [InlineData(270, 6)]
    public void Handle_PointerFarFromHub_SelectsSlotInItsDirection(double degrees, int slot)
    {
        var s = OpenWith(8);

        s.Handle(Pointer.Toward(degrees, distance: 500));

        Assert.Equal(slot, s.State.Selection);
    }

    [Fact]
    public void Handle_PointerMovingOutToReachInSameDirection_KeepsSelection()
    {
        var s = OpenWith(8);
        s.Handle(Pointer.Toward(90));

        Assert.Empty(s.Handle(Pointer.Between((90, 60), (100, WheelSession.Reach - 10))));
        Assert.Empty(s.Handle(Pointer.Between((100, WheelSession.Reach - 10), (80, WheelSession.Reach))));
        Assert.Equal(2, s.State.Selection);
    }

    [Fact]
    public void Handle_SidewaysNudgeFarFromHub_KeepsSelection()
    {
        var s = OpenWith(8);
        s.Handle(Pointer.Move(400, 0));

        s.Handle(Pointer.Move(0, 24));

        Assert.Equal(2, s.State.Selection);
    }

    [Fact]
    public void Handle_PointerBeyondReach_StopsOnTheRimInTheSameDirection()
    {
        var s = OpenWith(8);

        Assert.Equal([TickEffect], s.Handle(Pointer.Toward(90, distance: 2000)));

        // From the rim, this far back ends just inside the middle circle on the other side, and 2 more leaves it.
        s.Handle(Pointer.Move(-(WheelSession.Reach + WheelSession.DeadZone - 1), 0));
        Assert.Equal(2, s.State.Selection);
        s.Handle(Pointer.Move(-2, 0));
        Assert.Equal(6, s.State.Selection);
    }

    [Theory]
    [InlineData(150)]
    [InlineData(2000)]
    public void Handle_SidewaysMoveAfterPushingOut_ChangesSlotHoweverFarThePushWent(double push)
    {
        var s = OpenWith(8);
        s.Handle(Pointer.Move(0, -push));

        // Moved sideways by 60% of the Reach from the rim, the pointer is 31° clockwise from the top: past Slot 0's edge.
        s.Handle(Pointer.Move(WheelSession.Reach * 0.6, 0));

        Assert.Equal(1, s.State.Selection);
    }

    [Fact]
    public void Handle_PointerBackInDeadZone_KeepsSelectionAndAltUpSwitchesToIt()
    {
        var target = Win("e");
        var s = Session(Win("a"), Win("b"), Win("c"), Win("d"), target);
        s.Handle(Fwd);
        ReachShowDelay(s);
        s.Handle(Pointer.Toward(180, distance: 400));

        // The first movement stopped on the rim, so this one starts there.
        Assert.Empty(s.Handle(Pointer.Between((180, WheelSession.Reach), (0, WheelSession.DeadZone - 1))));
        Assert.Equal(4, s.State.Selection);
        Assert.Contains(new WheelEffect.SwitchTo(target.Handle, false), s.Handle(new WheelEvent.AltUp()));
    }

    [Fact]
    public void Handle_PointerMovedWhileHidden_Ignored()
    {
        var s = Session(Win("a"));

        Assert.Empty(s.Handle(Pointer.Move(300, 0)));
        Assert.False(s.State.IsShown);
    }

    [Fact]
    public void Handle_TabAfterFlick_StepsFromFlickedSlotAndPutsPointerOnHub()
    {
        var s = OpenWith(8);
        s.Handle(Pointer.Toward(90));

        s.Handle(Fwd);
        Assert.Equal(3, s.State.Selection);

        // Just out of the middle circle from the Hub. Added to where the Flick ended, it would point elsewhere.
        s.Handle(Pointer.Toward(0, distance: WheelSession.DeadZone + 1));

        Assert.Equal(0, s.State.Selection);
    }

    [Fact]
    public void Handle_FlickAfterTab_SelectsNewSlot()
    {
        var s = OpenWith(8);
        s.Handle(Pointer.Toward(90));
        s.Handle(Fwd);

        s.Handle(Pointer.Toward(180));

        Assert.Equal(4, s.State.Selection);
    }

    [Fact]
    public void Handle_ReopenAfterFlick_FlickSelectsAgain()
    {
        var s = OpenWith(8);
        s.Handle(Pointer.Toward(90));
        s.Handle(new WheelEvent.Escape());
        s.Handle(Fwd);
        ReachShowDelay(s);

        s.Handle(Pointer.Toward(90));

        Assert.Equal(2, s.State.Selection);
    }

    [Fact]
    public void Handle_Click_HidesThenSwitchesToSelection()
    {
        var target = Win("c");
        var s = Session(Win("a"), Win("b"), target);
        s.Handle(Fwd);
        ReachShowDelay(s);
        s.Handle(Pointer.Toward(90));

        var effects = s.Handle(new WheelEvent.Click());

        Assert.Equal([new WheelEffect.Hide(), new WheelEffect.PlaySound(Sound.Switch), new WheelEffect.SwitchTo(target.Handle, false)], effects);
        Assert.False(s.State.IsShown);
    }

    static readonly WheelEffect TickEffect = new WheelEffect.PlaySound(Sound.Tick);

    [Fact]
    public void Handle_TabChangingSelection_PlaysTick()
    {
        var s = OpenWith(3);

        Assert.Contains(TickEffect, s.Handle(Fwd));
        Assert.Contains(TickEffect, s.Handle(Back));
    }

    [Fact]
    public void Handle_TabWithOneSlot_PlaysNothing()
    {
        var s = OpenWith(1);

        Assert.DoesNotContain(TickEffect, s.Handle(Fwd));
    }

    [Fact]
    public void Handle_PointerChangingSelection_PlaysTick()
    {
        var s = OpenWith(8);

        Assert.Equal([TickEffect], s.Handle(Pointer.Toward(90)));
    }

    [Fact]
    public void Handle_PointerKeepingSelection_PlaysNothing()
    {
        var s = OpenWith(8);
        s.Handle(Pointer.Toward(90));

        Assert.Empty(s.Handle(Pointer.Between((90, 60), (95, 60))));
        Assert.Empty(s.Handle(Pointer.Between((95, 60), (90, WheelSession.DeadZone - 1))));
    }

    [Fact]
    public void Handle_PointerChangingSelectionOnTheRim_OnlyTicks()
    {
        var s = OpenWith(8);

        Assert.Equal([TickEffect], s.Handle(Pointer.Toward(90, distance: WheelSession.Reach)));
    }

    [Fact]
    public void Handle_OpeningOrEscape_PlaysNothing()
    {
        var s = Session(Win("a"), Win("b"));

        s.Handle(Fwd);
        var open = ReachShowDelay(s);
        var esc = s.Handle(new WheelEvent.Escape());

        Assert.Equal([new WheelEffect.Show()], open);
        Assert.Equal([new WheelEffect.Hide()], esc);
    }

    [Fact]
    public void Handle_ClickOrAltUpWithSelection_PlaysSwitch()
    {
        var up = OpenWith(2);
        var click = OpenWith(2);

        Assert.Contains(new WheelEffect.PlaySound(Sound.Switch), up.Handle(new WheelEvent.AltUp()));
        Assert.Contains(new WheelEffect.PlaySound(Sound.Switch), click.Handle(new WheelEvent.Click()));
    }

    [Fact]
    public void Handle_SameFlickAfterTab_SelectsThatSlotAgain()
    {
        var s = OpenWith(8);
        s.Handle(Pointer.Toward(90));
        s.Handle(Fwd);

        Assert.Equal([TickEffect], s.Handle(Pointer.Toward(90)));
        Assert.Equal(2, s.State.Selection);
    }

    [Fact]
    public void Handle_TabBeforeShowDelay_ShowsNothing()
    {
        var s = Session(Win("a"), Win("b"));

        var tab = s.Handle(Fwd);
        var early = s.Handle(new WheelEvent.Tick(WheelSession.ShowDelay - TimeSpan.FromMilliseconds(1)));

        Assert.Empty(tab);
        Assert.Empty(early);
        Assert.False(s.State.IsShown);
        Assert.True(s.IsWaitingToShow);
    }

    [Fact]
    public void Handle_QuickTap_SwitchesToPreviousAppWithoutShowing()
    {
        var previous = Win("b");
        var s = Session(Win("a"), previous, Win("c"));
        s.Handle(Fwd);

        var effects = s.Handle(new WheelEvent.AltUp());

        Assert.Equal([new WheelEffect.PlaySound(Sound.Switch), new WheelEffect.SwitchTo(previous.Handle, false)], effects);
        Assert.False(s.State.IsShown);
        Assert.False(s.IsWaitingToShow);
    }

    [Fact]
    public void Handle_QuickTapFromOwnWindow_SwitchesToTheAppUsedBeforeIt()
    {
        var previous = Win("b");
        var s = Session(Win("settings", own: true), previous, Win("a"));
        s.Handle(Fwd);

        Assert.Contains(new WheelEffect.SwitchTo(previous.Handle, false), s.Handle(new WheelEvent.AltUp()));
    }

    [Fact]
    public void Handle_QuickTapOnMinimizedApp_RequestsRestore()
    {
        var previous = Win("b", minimized: true);
        var s = Session(Win("a"), previous);
        s.Handle(Fwd);

        Assert.Contains(new WheelEffect.SwitchTo(previous.Handle, true), s.Handle(new WheelEvent.AltUp()));
    }

    [Fact]
    public void Handle_ReleaseAfterShowDelay_ShowsThenSwitches()
    {
        var previous = Win("b");
        var s = Session(Win("a"), previous);
        s.Handle(Fwd);

        var shown = ReachShowDelay(s);
        var up = s.Handle(new WheelEvent.AltUp());

        Assert.Equal([new WheelEffect.Show()], shown);
        Assert.Equal([new WheelEffect.Hide(), new WheelEffect.PlaySound(Sound.Switch), new WheelEffect.SwitchTo(previous.Handle, false)], up);
    }

    [Fact]
    public void Handle_TabsBeforeShowDelay_StepSilentlyAndQuickTapSwitchesThere()
    {
        var c = Win("c");
        var s = Session(Win("a"), Win("b"), c);
        s.Handle(Fwd);

        var step = s.Handle(Fwd);
        var up = s.Handle(new WheelEvent.AltUp());

        Assert.Empty(step);
        Assert.Contains(new WheelEffect.SwitchTo(c.Handle, false), up);
    }

    [Fact]
    public void Handle_TabsBeforeShowDelay_WheelShowsOnSteppedSlot()
    {
        var s = Session(Win("a"), Win("b"), Win("c"));
        s.Handle(Fwd);
        s.Handle(Fwd);

        ReachShowDelay(s);

        Assert.Equal(2, s.State.Selection);
    }

    [Fact]
    public void Handle_QuickTapWithNoApps_DoesNothing()
    {
        var s = Session();
        s.Handle(Fwd);

        Assert.Empty(s.Handle(new WheelEvent.AltUp()));
    }

    [Fact]
    public void Handle_EscapeBeforeShowDelay_CancelsWithoutShowingOrSwitching()
    {
        var s = Session(Win("a"), Win("b"));
        s.Handle(Fwd);

        var esc = s.Handle(new WheelEvent.Escape());
        var late = ReachShowDelay(s);
        var up = s.Handle(new WheelEvent.AltUp());

        Assert.Empty(esc);
        Assert.Empty(late);
        Assert.Empty(up);
        Assert.False(s.IsWaitingToShow);
    }

    [Fact]
    public void Handle_TickWhileOpen_DoesNothing()
    {
        var s = OpenWith(3);

        Assert.Empty(ReachShowDelay(s));
        Assert.Equal(1, s.State.Selection);
    }

    /// <summary>Opens on App "b", the second Slot, which has three Windows.</summary>
    static (WheelSession Session, WindowInfo[] B) OpenOnThreeWindows(Func<WindowHandle, bool>? stillOpen = null)
    {
        WindowInfo[] b = [Win("b"), Win("b"), Win("b")];
        WindowInfo[] windows = [Win("a"), b[0], b[1], b[2]];
        var s = new WheelSession(() => windows, stillOpen ?? (_ => true));
        s.Handle(Fwd);
        ReachShowDelay(s);
        return (s, b);
    }

    [Fact]
    public void Handle_CycleWindow_StepsThroughTheAppsWindowsAndWraps()
    {
        var (s, b) = OpenOnThreeWindows();
        List<WindowInfo?> seen = [s.State.SelectedWindow];

        for (var i = 0; i < 3; i++)
        {
            s.Handle(Older);
            seen.Add(s.State.SelectedWindow);
        }

        Assert.Equal([b[0], b[1], b[2], b[0]], seen);
    }

    [Fact]
    public void Handle_CycleWindowBackward_WrapsToOldest()
    {
        var (s, b) = OpenOnThreeWindows();

        s.Handle(Newer);

        Assert.Equal(b[2], s.State.SelectedWindow);
    }

    [Fact]
    public void Handle_CycleWindow_PlaysTick()
    {
        var (s, _) = OpenOnThreeWindows();

        Assert.Equal([new WheelEffect.PlaySound(Sound.Tick)], s.Handle(Older));
    }

    [Fact]
    public void Handle_CycleWindowOnSingleWindowApp_DoesNothing()
    {
        var s = OpenWith(2);

        Assert.Empty(s.Handle(Older));
        Assert.Equal(0, s.State.WindowIndex);
    }

    [Fact]
    public void Handle_CycleWindowWithNoApps_DoesNothing()
    {
        var s = OpenWith(0);

        Assert.Empty(s.Handle(Older));
    }

    [Fact]
    public void Handle_CycleWindowWhileWaiting_DoesNothing()
    {
        var b = Win("b");
        var s = Session(Win("a"), b, Win("b"));
        s.Handle(Fwd);

        Assert.Empty(s.Handle(Older));
        Assert.Contains(new WheelEffect.SwitchTo(b.Handle, false), s.Handle(new WheelEvent.AltUp()));
    }

    [Fact]
    public void Handle_TabToAnotherSlot_StartsAtItsMostRecentWindow()
    {
        var (s, b) = OpenOnThreeWindows();
        s.Handle(Older);

        s.Handle(Fwd);
        s.Handle(Fwd);

        Assert.Equal(1, s.State.Selection);
        Assert.Equal(b[0], s.State.SelectedWindow);
    }

    [Fact]
    public void Handle_PointerStillOnSlot_KeepsCycledWindow()
    {
        var (s, b) = OpenOnThreeWindows();
        s.Handle(Pointer.Toward(45));
        s.Handle(Older);

        s.Handle(Pointer.Between((45, 60), (50, 60)));

        Assert.Equal(b[1], s.State.SelectedWindow);
    }

    [Fact]
    public void Handle_AltUpAfterCycle_SwitchesToThatWindow()
    {
        var (s, b) = OpenOnThreeWindows();
        s.Handle(Older);

        var effects = s.Handle(new WheelEvent.AltUp());

        Assert.Equal([new WheelEffect.Hide(), new WheelEffect.PlaySound(Sound.Switch), new WheelEffect.SwitchTo(b[1].Handle, false)], effects);
    }

    [Fact]
    public void Handle_CycleWindowOnSeveralWindows_HubCounterShowsPositionOfCount()
    {
        var (s, _) = OpenOnThreeWindows();
        Assert.Equal("1/3", s.State.WindowCounter);

        s.Handle(Newer);

        Assert.Equal("3/3", s.State.WindowCounter);
    }

    [Fact]
    public void Handle_OpenOnSingleWindowAppOrNoApps_HubCounterEmpty()
    {
        Assert.Equal("", OpenWith(2).State.WindowCounter);
        Assert.Equal("", OpenWith(0).State.WindowCounter);
    }

    [Fact]
    public void Handle_SwitchWhenWindowGone_GoesToAppsMostRecentOpenWindow()
    {
        WindowHandle gone = default;
        var (s, b) = OpenOnThreeWindows(h => h != gone);
        s.Handle(Older);
        gone = b[1].Handle;

        var effects = s.Handle(new WheelEvent.AltUp());

        Assert.Contains(new WheelEffect.SwitchTo(b[0].Handle, false), effects);
    }

    [Fact]
    public void Handle_SwitchWhenWindowGone_SkipsOtherClosedWindows()
    {
        HashSet<WindowHandle> gone = [];
        var (s, b) = OpenOnThreeWindows(h => !gone.Contains(h));
        gone.Add(b[0].Handle);
        gone.Add(b[1].Handle);

        var effects = s.Handle(new WheelEvent.AltUp());

        Assert.Contains(new WheelEffect.SwitchTo(b[2].Handle, false), effects);
    }

    [Fact]
    public void Handle_SwitchWhenAllAppsWindowsGone_DoesNothing()
    {
        var (s, _) = OpenOnThreeWindows(_ => false);

        var effects = s.Handle(new WheelEvent.AltUp());

        Assert.Equal([new WheelEffect.Hide()], effects);
        Assert.False(s.State.IsShown);
    }

    [Fact]
    public void Handle_QuickTapWhenWindowGone_GoesToAppsNextOpenWindow()
    {
        WindowHandle gone = default;
        WindowInfo[] b = [Win("b"), Win("b")];
        WindowInfo[] windows = [Win("a"), b[0], b[1]];
        var s = new WheelSession(() => windows, h => h != gone);
        s.Handle(Fwd);
        gone = b[0].Handle;

        var effects = s.Handle(new WheelEvent.AltUp());

        Assert.Equal([new WheelEffect.PlaySound(Sound.Switch), new WheelEffect.SwitchTo(b[1].Handle, false)], effects);
    }

    static WheelEvent NextPage => new WheelEvent.StepPage(false);

    static WheelEvent PreviousPage => new WheelEvent.StepPage(true);

    static string[] AppRange(int start, int count) => [.. Enumerable.Range(start, count).Select(i => $"app{i}")];

    [Theory]
    [InlineData(0, new[] { "Apps", "Pinned" }, new[] { 0, 0 })]
    [InlineData(8, new[] { "Apps", "Pinned" }, new[] { 8, 0 })]
    [InlineData(9, new[] { "Apps 1", "2", "Pinned" }, new[] { 8, 1, 0 })]
    [InlineData(17, new[] { "Apps 1", "2", "3", "Pinned" }, new[] { 8, 8, 1, 0 })]
    public void Handle_Open_SplitsAppsIntoPagesOfEightThenPinnedPage(int apps, string[] labels, int[] slotCounts)
    {
        var pages = OpenWith(apps).State.Pages;

        Assert.Equal(labels, pages.Select(p => p.Label));
        Assert.Equal(slotCounts, pages.Select(p => p.Slots.Count));
        Assert.Equal(AppRange(0, apps), pages.SelectMany(p => p.Slots).Select(x => x.AppId));
    }

    [Fact]
    public void Handle_StepPageForward_VisitsEveryPageAndWraps()
    {
        var s = OpenWith(17);

        s.Handle(NextPage);
        Assert.Equal(AppRange(8, 8), Ids(s));
        s.Handle(NextPage);
        Assert.Equal(AppRange(16, 1), Ids(s));
        s.Handle(NextPage);
        Assert.Equal("Pinned", s.State.Pages[s.State.PageIndex].Label);
        s.Handle(NextPage);
        Assert.Equal(AppRange(0, 8), Ids(s));
    }

    [Fact]
    public void Handle_StepPageBackward_WrapsFromFirstToPinnedPage()
    {
        var s = OpenWith(9);

        s.Handle(PreviousPage);
        Assert.Equal(2, s.State.PageIndex);
        s.Handle(PreviousPage);
        Assert.Equal(1, s.State.PageIndex);
    }

    [Fact]
    public void Handle_PageChange_SelectsFirstSlotsMostRecentWindow()
    {
        var s = Session([Win("a"), Win("b"), Win("b"), .. AppRange(0, 7).Select(id => Win(id))]);
        s.Handle(Fwd);
        ReachShowDelay(s);
        s.Handle(Older);

        s.Handle(NextPage);

        Assert.Equal(0, s.State.Selection);
        Assert.Equal(0, s.State.WindowIndex);
    }

    [Fact]
    public void Handle_PageChange_PlaysTickAndPutsPointerBackOnHub()
    {
        var s = OpenWith(17);
        s.Handle(Pointer.Toward(90));

        Assert.Equal([TickEffect], s.Handle(NextPage));

        // Just out of the middle circle from the Hub. Added to where the Flick ended, it would point elsewhere.
        s.Handle(Pointer.Toward(180, distance: WheelSession.DeadZone + 1));
        Assert.Equal(4, s.State.Selection);
    }

    [Fact]
    public void Handle_SameFlickAfterPageChange_Selects()
    {
        var s = OpenWith(17);
        s.Handle(Pointer.Toward(180));
        s.Handle(NextPage);

        s.Handle(Pointer.Toward(180));

        Assert.Equal(4, s.State.Selection);
    }

    [Fact]
    public void Handle_TabOnLaterPage_StepsWithinThatPage()
    {
        var s = OpenWith(10);
        s.Handle(NextPage);

        s.Handle(Fwd);
        Assert.Equal(1, s.State.Selection);
        s.Handle(Fwd);
        Assert.Equal(0, s.State.Selection);
        Assert.Equal(1, s.State.PageIndex);
    }

    [Fact]
    public void Handle_AltUpOnLaterPage_SwitchesToAppThere()
    {
        var s = OpenWith(9);
        s.Handle(NextPage);
        var expected = s.State.SelectedWindow!.Handle;

        var effects = s.Handle(new WheelEvent.AltUp());

        Assert.Contains(new WheelEffect.SwitchTo(expected, false), effects);
    }

    [Fact]
    public void Handle_AltUpOnEmptyPinnedPage_OnlyHides()
    {
        var s = OpenWith(2);
        s.Handle(NextPage);

        Assert.Equal(-1, s.State.Selection);
        Assert.Equal("No Pins yet", s.State.HubName);
        Assert.Equal([new WheelEffect.Hide()], s.Handle(new WheelEvent.AltUp()));
    }

    [Fact]
    public void Handle_ReopenAfterLeavingOnLaterPage_OpensOnFirstAppsPage()
    {
        var s = OpenWith(9);
        s.Handle(NextPage);
        s.Handle(new WheelEvent.Escape());

        s.Handle(Fwd);
        ReachShowDelay(s);

        Assert.Equal(0, s.State.PageIndex);
        Assert.Equal(1, s.State.Selection);
    }

    [Fact]
    public void Handle_OpenWithNoApps_HubSaysNothingOpen() => Assert.Equal("Nothing open", OpenWith(0).State.HubName);

    [Fact]
    public void Handle_OpenWithApps_HubShowsSelectedAppName() => Assert.Equal("app1", OpenWith(2).State.HubName);

    [Fact]
    public void Handle_PageChangeWhileHiddenOrWaiting_DoesNothing()
    {
        var s = Session([.. AppRange(0, 9).Select(id => Win(id))]);
        Assert.Empty(s.Handle(NextPage));

        s.Handle(Fwd);
        Assert.Empty(s.Handle(NextPage));
        ReachShowDelay(s);

        Assert.Equal(0, s.State.PageIndex);
    }

    /// <summary>A session open on one App with the given Windows (a minimized one at each index in <paramref name="minimized"/>), plus a second App with a single Window.</summary>
    static WheelSession OpenStrip(int windows, params int[] minimized)
    {
        var app = Enumerable.Range(0, windows).Select(i => Win("a", minimized: minimized.Contains(i)));
        var s = Session([.. app, Win("other")]);
        s.Handle(Back);
        s.Handle(Fwd);
        ReachShowDelay(s);
        return s;
    }

    /// <summary>What the Strip shows: the visible Window indexes, the highlighted one, and the hidden counts.</summary>
    static (string Visible, int? Highlighted, int Before, int After) StripOf(WheelSession s)
    {
        var strip = Assert.IsType<StripView>(s.State.Strip);
        return (
            string.Concat(strip.Items.Select(x => x.WindowIndex)),
            strip.Items.Where(x => x.IsHighlighted).Select(x => (int?)x.WindowIndex).SingleOrDefault(),
            strip.HiddenBefore,
            strip.HiddenAfter);
    }

    static void Cycle(WheelSession s, WheelEvent e, int times)
    {
        for (var i = 0; i < times; i++)
            s.Handle(e);
    }

    [Fact]
    public void Strip_PageWithNoApps_Absent()
    {
        var s = OpenWith(0);
        ReachShowDelay(s);

        Assert.True(s.State.IsShown);
        Assert.Null(s.State.Strip);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Strip_OneWindow_ShowsItWithNoHighlight(bool minimized)
    {
        var s = OpenStrip(1, minimized ? [0] : []);

        Assert.Equal(("0", null, 0, 0), StripOf(s));
        var strip = Assert.IsType<StripView>(s.State.Strip);
        Assert.True(strip.IsSingle);
        Assert.Equal(minimized, strip.Items[0].IsPlaceholder);
        Assert.Equal(s.State.SelectedWindow, strip.Items[0].Window);
    }

    [Fact]
    public void Strip_OneWindow_CyclingChangesNothing()
    {
        var s = OpenStrip(1);
        var before = s.State;

        Assert.Empty(s.Handle(Older));
        Assert.Empty(s.Handle(Newer));

        Assert.Equal(before, s.State);
    }

    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(5)]
    public void Strip_TwoToFiveWindows_ShowsAllWithNoOverflow(int windows)
    {
        var s = OpenStrip(windows);

        Assert.Equal((string.Concat(Enumerable.Range(0, windows)), 0, 0, 0), StripOf(s));
        s.Handle(Older);
        Assert.Equal((string.Concat(Enumerable.Range(0, windows)), 1, 0, 0), StripOf(s));
    }

    [Fact]
    public void Strip_ForwardThroughEightWindows_SlidesOnlyWhenNeeded()
    {
        var s = OpenStrip(8);
        List<(string Visible, int? Highlighted, int Before, int After)> seen = [StripOf(s)];

        for (var i = 0; i < 7; i++)
        {
            s.Handle(Older);
            seen.Add(StripOf(s));
        }

        Assert.Equal(
            [
                ("01234", 0, 0, 3),
                ("01234", 1, 0, 3),
                ("01234", 2, 0, 3),
                ("01234", 3, 0, 3),
                ("01234", 4, 0, 3),
                ("12345", 5, 1, 2),
                ("23456", 6, 2, 1),
                ("34567", 7, 3, 0),
            ],
            seen);
    }

    [Fact]
    public void Strip_BackwardAfterSliding_StaysUntilHighlightLeavesTheRange()
    {
        var s = OpenStrip(8);
        Cycle(s, Newer, 1);
        Assert.Equal(("34567", 7, 3, 0), StripOf(s));

        Cycle(s, Newer, 4);
        Assert.Equal(("34567", 3, 3, 0), StripOf(s));

        s.Handle(Newer);
        Assert.Equal(("23456", 2, 2, 1), StripOf(s));
    }

    [Fact]
    public void Strip_ForwardWrap_PinsBackToTheStart()
    {
        var s = OpenStrip(8);
        Cycle(s, Older, 7);

        s.Handle(Older);

        Assert.Equal(("01234", 0, 0, 3), StripOf(s));
    }

    [Fact]
    public void Strip_BackwardWrap_PinsToTheEnd()
    {
        var s = OpenStrip(8);

        s.Handle(Newer);

        Assert.Equal(("34567", 7, 3, 0), StripOf(s));
    }

    [Fact]
    public void Strip_SelectionMovesToAnotherSlot_RangeStartsOverOnReturn()
    {
        var s = OpenStrip(8);
        Cycle(s, Older, 7);
        s.Handle(Fwd);
        Assert.Equal(("0", null, 0, 0), StripOf(s));

        s.Handle(Fwd);

        Assert.Equal(("01234", 0, 0, 3), StripOf(s));
    }

    [Fact]
    public void Strip_MinimizedWindows_ArePlaceholders()
    {
        var s = OpenStrip(3, 1);

        var items = Assert.IsType<StripView>(s.State.Strip).Items;

        Assert.Equal([false, true, false], items.Select(x => x.IsPlaceholder));
    }

    [Fact]
    public void Strip_WhileWaitingOrHidden_Absent()
    {
        var s = Session(Win("a"), Win("a"), Win("b"));
        Assert.Null(s.State.Strip);

        s.Handle(Fwd);
        s.Handle(Fwd);
        Assert.Null(s.State.Strip);

        ReachShowDelay(s);
        Assert.NotNull(s.State.Strip);

        s.Handle(new WheelEvent.Escape());
        Assert.Null(s.State.Strip);
    }
}
