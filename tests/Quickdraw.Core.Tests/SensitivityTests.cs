namespace Quickdraw.Core.Tests;

public class SensitivityTests
{
    double _sensitivity = 1.0;

    /// <summary>Open on eight Apps with the second Slot selected and the pointer on the Hub.</summary>
    WheelSession Open()
    {
        WindowInfo[] windows =
        [
            .. Enumerable.Range(1, WheelSession.SlotCount)
                .Select(i => new WindowInfo(new WindowHandle(i), $"w{i}", $"app{i}", $"app{i}", WindowTraits.Visible, false, false)),
        ];
        var s = new WheelSession(() => windows, _ => true, sensitivity: () => _sensitivity);
        s.Handle(new WheelEvent.Tab(false));
        s.Handle(new WheelEvent.Tick(WheelSession.ShowDelay));
        return s;
    }

    [Theory]
    [InlineData(1.0, 1)]
    [InlineData(2.0, 4)]
    public void Handle_HalfTheMiddleCircle_PicksOnlyAtHighSensitivity(double sensitivity, int selection)
    {
        _sensitivity = sensitivity;
        var s = Open();

        s.Handle(Pointer.Move(0, WheelSession.DeadZone / 2));

        Assert.Equal(selection, s.State.Selection);
    }

    [Theory]
    [InlineData(1.0, 4)]
    [InlineData(0.5, 1)]
    public void Handle_JustOutOfTheMiddleCircle_KeepsSelectionAtLowSensitivity(double sensitivity, int selection)
    {
        _sensitivity = sensitivity;
        var s = Open();

        s.Handle(Pointer.Move(0, WheelSession.DeadZone + 1));

        Assert.Equal(selection, s.State.Selection);
    }

    [Theory]
    [InlineData(0.5)]
    [InlineData(1.0)]
    [InlineData(2.0)]
    public void Handle_SidewaysOnTheRim_NeedsMovementInInverseToSensitivity(double sensitivity)
    {
        // Slot 0 ends 22.5 degrees from the top, which is this far sideways from the top of the rim.
        var toEdge = WheelSession.Reach * Math.Tan(Math.PI / 8) / sensitivity;
        _sensitivity = sensitivity;
        var s = Open();
        s.Handle(Pointer.Move(0, -2000));

        s.Handle(Pointer.Move(toEdge - 1, 0));
        Assert.Equal(0, s.State.Selection);

        s.Handle(Pointer.Move(3, 0));
        Assert.Equal(1, s.State.Selection);
    }

    [Fact]
    public void Handle_SensitivityChangedBetweenMovements_AppliesToTheSecondOnly()
    {
        var s = Open();

        s.Handle(Pointer.Move(0, 10));
        _sensitivity = 2.0;
        s.Handle(Pointer.Move(0, 9));
        Assert.Equal(1, s.State.Selection);

        s.Handle(Pointer.Move(0, 1));
        Assert.Equal(4, s.State.Selection);
    }

    [Theory]
    [InlineData(0.5)]
    [InlineData(1.0)]
    [InlineData(2.0)]
    public void Handle_LargeMovement_StopsOnTheRimAtAnySensitivity(double sensitivity)
    {
        _sensitivity = sensitivity;
        var s = Open();
        s.Handle(Pointer.Move(2000, 0));
        Assert.Equal(2, s.State.Selection);

        // From the rim, back to just inside the middle circle on the other side, then just out of it.
        s.Handle(Pointer.Move(-(WheelSession.Reach + WheelSession.DeadZone - 1) / sensitivity, 0));
        Assert.Equal(2, s.State.Selection);
        s.Handle(Pointer.Move(-2 / sensitivity, 0));
        Assert.Equal(6, s.State.Selection);
    }
}
