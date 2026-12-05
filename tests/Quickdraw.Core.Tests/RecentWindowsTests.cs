namespace Quickdraw.Core.Tests;

public class RecentWindowsTests
{
    const WindowTraits Normal = WindowTraits.Visible;

    readonly RecentWindows _recent = new();

    static WindowInfo Win(nint handle, string appId = "app", bool minimized = false) =>
        new(new WindowHandle(handle), $"w{handle}", appId, appId, Normal, minimized, IsOwn: false);

    void Activate(params (nint Handle, WindowTraits Traits)[] windowThenOwners) =>
        _recent.Activated(windowThenOwners.Select(w => (new WindowHandle(w.Handle), w.Traits)));

    void ActivateEach(params nint[] handles)
    {
        foreach (var handle in handles)
            Activate((handle, Normal));
    }

    nint[] Order(params nint[] zOrder) =>
        [.. _recent.Order([.. zOrder.Select(h => Win(h))]).Select(w => w.Handle.Value)];

    [Fact]
    public void Order_NothingRecorded_IsZOrder()
    {
        Assert.Equal([3, 1, 2], Order(3, 1, 2));
    }

    [Fact]
    public void Order_SomeRecorded_RecordedNewestFirstThenRestInZOrder()
    {
        ActivateEach(4, 2);

        Assert.Equal([2, 4, 5, 1, 3], Order(5, 4, 1, 3, 2));
    }

    [Fact]
    public void Order_WindowActivatedAgain_MovesToFrontOnce()
    {
        ActivateEach(1, 2, 1);

        Assert.Equal([1, 2, 3], Order(3, 2, 1));
    }

    [Fact]
    public void Order_RecordedWindowNotInSnapshot_IsNotAdded()
    {
        ActivateEach(1, 9, 2);

        Assert.Equal([2, 1], Order(1, 2));
    }

    [Fact]
    public void Order_RecordedWindowMissingFromOneSnapshot_KeepsItsPlace()
    {
        ActivateEach(1, 2);
        Order(1);

        Assert.Equal([2, 1], Order(1, 2));
    }

    [Fact]
    public void Order_MinimizedWindow_KeepsItsPlaceAmongAppsAndItsAppsWindows()
    {
        ActivateEach(5, 1, 3, 4, 2);
        WindowInfo[] zOrder = [Win(2, "b"), Win(5, "d"), Win(3, "c"), Win(1, "c"), Win(4, "c", minimized: true)];
        var session = new WheelSession(() => _recent.Order(zOrder), _ => true);

        session.Handle(new WheelEvent.Tab(false));
        session.Handle(new WheelEvent.Tick(WheelSession.ShowDelay));

        Assert.Equal(["b", "c", "d"], session.State.Slots.Select(s => s.AppId));
        Assert.Equal(["w4", "w3", "w1"], session.State.Slots[1].Windows.Select(w => w.Title));
    }

    [Fact]
    public void Handle_QuickTapAfterMinimizingActiveWindow_RestoresIt()
    {
        ActivateEach(1, 2, 3, 2);
        WindowInfo[] zOrder = [Win(2, "b"), Win(1, "a"), Win(3, "c", minimized: true)];
        var session = new WheelSession(() => _recent.Order(zOrder), _ => true);

        session.Handle(new WheelEvent.Tab(false));
        var effects = session.Handle(new WheelEvent.AltUp());

        Assert.Contains(new WheelEffect.SwitchTo(new WindowHandle(3), true), effects);
    }

    [Fact]
    public void Closed_ReusedHandle_DoesNotInheritPlace()
    {
        ActivateEach(1, 2, 3);
        _recent.Closed(new WindowHandle(3));

        Assert.Equal([2, 1, 4, 3], Order(4, 3, 1, 2));
    }

    [Fact]
    public void Closed_NeverRecorded_ChangesNothing()
    {
        ActivateEach(1, 2);
        _recent.Closed(new WindowHandle(9));

        Assert.Equal([2, 1], Order(1, 2));
    }

    [Theory]
    [InlineData(WindowTraits.Owned)]
    [InlineData(WindowTraits.Owned | WindowTraits.ToolWindow)]
    [InlineData(WindowTraits.ToolWindow)]
    [InlineData(WindowTraits.NoActivate | WindowTraits.AppWindow)]
    public void Activated_UnlistedWindow_RecordsItsOwner(WindowTraits traits)
    {
        ActivateEach(1, 2);
        Activate((8, Normal | traits), (1, Normal));

        Assert.Equal([1, 2, 8], Order(8, 2, 1));
    }

    [Fact]
    public void Activated_DialogOfDialog_RecordsTheFirstListedOwner()
    {
        ActivateEach(1, 2);
        Activate((8, Normal | WindowTraits.Owned), (9, Normal | WindowTraits.Owned), (1, Normal));

        Assert.Equal([1, 2], Order(2, 1));
    }

    [Fact]
    public void Activated_ListedOwnedWindow_IsRecordedItself()
    {
        ActivateEach(1, 2);
        Activate((8, Normal | WindowTraits.Owned | WindowTraits.AppWindow), (1, Normal));

        Assert.Equal([8, 2, 1], Order(2, 1, 8));
    }

    [Fact]
    public void Activated_WindowNotShownYet_IsRecorded()
    {
        ActivateEach(1);
        Activate((2, WindowTraits.Cloaked));

        Assert.Equal([2, 1], Order(1, 2));
    }

    [Fact]
    public void Activated_UnlistedWindowWithoutOwner_ChangesNothing()
    {
        ActivateEach(1, 2);
        Activate((8, Normal | WindowTraits.ToolWindow));

        Assert.Equal([2, 1, 8], Order(8, 1, 2));
    }
}
