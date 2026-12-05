namespace Quickdraw.Core.Tests;

public class MotionTests
{
    static readonly CubicBezier Overshoot = new(.2, .9, .25, 1.15);

    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 1)]
    public void Ease_Endpoints_AreFixed(double t, double expected) =>
        Assert.Equal(expected, Overshoot.Ease(t), 6);

    [Fact]
    public void Ease_Linear_IsIdentity()
    {
        var linear = new CubicBezier(1 / 3.0, 1 / 3.0, 2 / 3.0, 2 / 3.0);

        Assert.Equal(.3, linear.Ease(.3), 4);
    }

    [Fact]
    public void Ease_OvershootCurve_PassesOneBeforeTheEnd() =>
        Assert.True(Overshoot.Ease(.8) > 1);

    [Theory]
    [InlineData(0, 1, 45)]
    [InlineData(0, 7, -45)]
    [InlineData(315, 0, 360)]
    [InlineData(-45, 4, -180)]
    public void Toward_TakesTheShortWayRound(double from, int slot, double expectedTo)
    {
        var sweep = Sweep.Toward(from, slot, 8, TimeSpan.Zero);

        Assert.Equal(expectedTo, sweep.At(Sweep.Duration), 6);
    }

    [Fact]
    public void At_Midway_IsBetweenFromAndTo()
    {
        var sweep = Sweep.Toward(0, 2, 8, TimeSpan.FromSeconds(1));

        var mid = sweep.At(TimeSpan.FromSeconds(1) + Sweep.Duration / 2);

        Assert.InRange(mid, 1, 89);
    }

    [Fact]
    public void At_BeforeStart_IsFrom() =>
        Assert.Equal(0, Sweep.Toward(0, 2, 8, TimeSpan.FromSeconds(1)).At(TimeSpan.Zero));

    [Fact]
    public void Toward_SameSlot_StaysPut() =>
        Assert.Equal(90, Sweep.Toward(90, 2, 8, TimeSpan.Zero).At(TimeSpan.Zero));
}
