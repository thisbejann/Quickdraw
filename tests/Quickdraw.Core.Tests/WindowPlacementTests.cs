namespace Quickdraw.Core.Tests;

public class WindowPlacementTests
{
    [Fact]
    public void Center_PutsTheWindowInTheMiddleOfTheWorkArea() =>
        Assert.Equal((660, 340, 360), WindowPlacement.Center(0, 0, 1920, 1040, 600, 360));

    [Fact]
    public void Center_OnAMonitorLeftOfThePrimary_KeepsTheNegativeOrigin() =>
        Assert.Equal((-1260, 340, 360), WindowPlacement.Center(-1920, 0, 0, 1040, 600, 360));

    [Fact]
    public void Center_WindowTallerThanTheWorkArea_FillsItsHeight() =>
        Assert.Equal((395, 40, 708), WindowPlacement.Center(0, 40, 1366, 748, 575, 750));
}
