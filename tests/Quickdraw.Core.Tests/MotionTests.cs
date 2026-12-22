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
    [InlineData(true, 0, 1)]
    [InlineData(false, 1, 0)]
    public void Toward_ChangedSelection_FadesFromOneLookToTheOther(bool selected, double before, double after)
    {
        var start = TimeSpan.FromSeconds(1);
        var fade = Fade.Settled(!selected).Toward(selected, start);

        Assert.Equal(before, fade.At(start), 6);
        Assert.InRange(fade.At(start + TimeSpan.FromMilliseconds(50)), .01, .99);
        Assert.Equal(after, fade.At(start + TimeSpan.FromMilliseconds(100)), 6);
    }

    [Fact]
    public void Toward_ReversedMidway_ContinuesFromTheCurrentLook()
    {
        var turn = TimeSpan.FromMilliseconds(30);
        var fadingIn = Fade.Settled(false).Toward(true, TimeSpan.Zero);

        var fadingOut = fadingIn.Toward(false, turn);

        Assert.Equal(fadingIn.At(turn), fadingOut.At(turn), 6);
        Assert.Equal(0, fadingOut.At(turn + Fade.Duration), 6);
    }

    [Fact]
    public void Toward_SameSelection_DoesNotStartOver()
    {
        var fade = Fade.Settled(false).Toward(true, TimeSpan.Zero);

        var again = fade.Toward(true, TimeSpan.FromMilliseconds(60));

        Assert.Equal(1, again.At(Fade.Duration), 6);
    }

    [Theory]
    [InlineData(true, 1)]
    [InlineData(false, 0)]
    public void Settled_HasItsLookFromTheStart(bool selected, double expected) =>
        Assert.Equal(expected, Fade.Settled(selected).At(TimeSpan.Zero));
}
