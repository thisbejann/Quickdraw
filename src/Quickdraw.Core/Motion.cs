namespace Quickdraw.Core;

/// <summary>A CSS-style cubic-bezier timing curve from (0,0) to (1,1).</summary>
public readonly record struct CubicBezier(double X1, double Y1, double X2, double Y2)
{
    public static readonly CubicBezier EaseOut = new(0, 0, .58, 1);

    /// <summary>The eased progress for linear progress <paramref name="t"/> in [0, 1].</summary>
    public double Ease(double t)
    {
        t = Compat.Clamp(t, 0, 1);
        var u = t;
        for (var i = 0; i < 8; i++)
        {
            var error = Bezier(u, X1, X2) - t;
            var slope = Slope(u, X1, X2);
            if (Math.Abs(error) < 1e-7 || Math.Abs(slope) < 1e-7)
                break;
            u = Compat.Clamp(u - error / slope, 0, 1);
        }

        return Bezier(u, Y1, Y2);
    }

    static double Bezier(double u, double p1, double p2) =>
        3 * (1 - u) * (1 - u) * u * p1 + 3 * (1 - u) * u * u * p2 + u * u * u;

    static double Slope(double u, double p1, double p2) =>
        3 * (1 - u) * (1 - u) * p1 + 6 * (1 - u) * u * (p2 - p1) + 3 * u * u * (1 - p2);
}

/// <summary>A Slot's blade fading between its resting look (0) and its selected look (1).</summary>
public readonly record struct Fade(double From, bool IsSelected, TimeSpan Start)
{
    public static readonly TimeSpan Duration = TimeSpan.FromMilliseconds(100);

    /// <summary>A blade that already has its look, with nothing left to fade.</summary>
    public static Fade Settled(bool isSelected) => new(isSelected ? 1 : 0, isSelected, TimeSpan.Zero);

    /// <summary>Fades on from the current look, so a blade passed over in a fast sweep never jumps. A blade already heading there keeps its fade.</summary>
    public Fade Toward(bool isSelected, TimeSpan now) =>
        isSelected == IsSelected ? this : new Fade(At(now), isSelected, now);

    public double At(TimeSpan now) =>
        From + ((IsSelected ? 1 : 0) - From) * CubicBezier.EaseOut.Ease((now - Start).DividedBy(Duration));
}
