namespace Quickdraw.Core.Tests;

public class ShutterTests
{
    static Shutter At(double milliseconds) => Shutter.At(TimeSpan.FromMilliseconds(milliseconds), Shutter.DurationAt(1));

    [Theory]
    [InlineData(-50)]
    [InlineData(0)]
    public void At_NotYetOpening_IsClosed(double milliseconds)
    {
        var shutter = At(milliseconds);

        Assert.Equal(7, shutter.Blade.InnerRadius, 6);
        Assert.Equal(65.89, shutter.Blade.Twist, 2);
        Assert.Equal(0, shutter.Contents);
        Assert.Equal(0, shutter.Backdrop);
    }

    [Theory]
    [InlineData(200)]
    [InlineData(201)]
    [InlineData(60_000)]
    public void At_Opened_IsExactlyAtRest(double milliseconds)
    {
        var shutter = At(milliseconds);

        Assert.Equal(new BladeShape(120, 9.74), shutter.Blade);
        Assert.Equal(1, shutter.Contents);
        Assert.Equal(1, shutter.Backdrop);
    }

    [Theory]
    [InlineData(0.5, 400)]
    [InlineData(1, 200)]
    [InlineData(2, 100)]
    public void DurationAt_IsInInverseToSpeed(double speed, double milliseconds) =>
        Assert.Equal(TimeSpan.FromMilliseconds(milliseconds), Shutter.DurationAt(speed));

    [Theory]
    [InlineData(0.5)]
    [InlineData(2)]
    public void At_AnotherSpeed_ShowsTheSameOpeningSoonerOrLater(double speed)
    {
        for (var milliseconds = 0; milliseconds <= 200; milliseconds += 10)
        {
            var normal = At(milliseconds);
            var scaled = Shutter.At(TimeSpan.FromMilliseconds(milliseconds / speed), Shutter.DurationAt(speed));

            Assert.Equal(normal.Blade.InnerRadius, scaled.Blade.InnerRadius, 6);
            Assert.Equal(normal.Blade.Twist, scaled.Blade.Twist, 6);
            Assert.Equal(normal.Contents, scaled.Contents, 6);
            Assert.Equal(normal.Backdrop, scaled.Backdrop, 6);
        }
    }

    [Fact]
    public void At_WhileOpening_TheHubOnlyGrowsAndTheTwistOnlyUnwinds()
    {
        var previous = At(0).Blade;
        for (var milliseconds = 1; milliseconds <= 200; milliseconds++)
        {
            var blade = At(milliseconds).Blade;

            Assert.InRange(blade.InnerRadius, previous.InnerRadius, 120);
            Assert.InRange(blade.Twist, 9.74, previous.Twist);
            previous = blade;
        }
    }

    [Fact]
    public void At_Halfway_MostOfTheMovementIsDone() =>
        Assert.InRange(At(100).Blade.InnerRadius, 90, 119);

    [Theory]
    [InlineData(60)]
    [InlineData(120)]
    public void At_BeforeContentsFadeIn_TheyAreInvisible(double milliseconds) =>
        Assert.Equal(0, At(milliseconds).Contents);

    [Fact]
    public void At_ContentsFadingIn_ArePartlyShown() =>
        Assert.InRange(At(160).Contents, .5, .99);

    [Fact]
    public void At_BackdropFadesOverTheWholeOpening()
    {
        Assert.InRange(At(40).Backdrop, .01, .5);
        Assert.InRange(At(160).Backdrop, .5, .99);
    }

    [Fact]
    public void Resting_Corners_KeepTheBladesLook()
    {
        var resting = BladeShape.Resting;

        AssertCorner(120, -27.96, resting.InnerStart);
        AssertCorner(232, -9.685, resting.OuterStart);
        AssertCorner(232, 32.565, resting.OuterEnd);
        AssertCorner(120, 11.88, resting.InnerEnd);
    }

    static void AssertCorner(double radius, double degrees, Polar corner)
    {
        Assert.Equal(radius, corner.Radius, 6);
        Assert.Equal(degrees, corner.Degrees, 6);
    }
}
