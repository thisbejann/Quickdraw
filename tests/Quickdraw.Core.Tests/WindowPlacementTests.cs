namespace Quickdraw.Core.Tests;

public class WindowPlacementTests
{
    [Fact]
    public void Center_PutsTheWindowInTheMiddleOfTheWorkArea() =>
        Assert.Equal((660, 340), WindowPlacement.Center(0, 0, 1920, 1040, 600, 360));

    [Fact]
    public void Center_OnAMonitorLeftOfThePrimary_KeepsTheNegativeOrigin() =>
        Assert.Equal((-1260, 340), WindowPlacement.Center(-1920, 0, 0, 1040, 600, 360));
}
