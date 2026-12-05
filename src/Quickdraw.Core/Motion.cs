namespace Quickdraw.Core;

/// <summary>A CSS-style cubic-bezier timing curve from (0,0) to (1,1).</summary>
public readonly record struct CubicBezier(double X1, double Y1, double X2, double Y2)
{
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

/// <summary>The Selection wedge turning from one angle to a Slot's angle, clockwise from the top, the short way round.</summary>
public readonly record struct Sweep(double From, double To, TimeSpan Start)
{
    public static readonly TimeSpan Duration = TimeSpan.FromMilliseconds(90);

    static readonly CubicBezier Curve = new(.2, .8, .2, 1);

    public static Sweep Toward(double from, int slot, int slotCount, TimeSpan now)
    {
        var delta = (slot * 360.0 / slotCount - from) % 360;
        if (delta > 180)
            delta -= 360;
        else if (delta < -180)
            delta += 360;
        return new Sweep(from, from + delta, now);
    }

    public double At(TimeSpan now) => From + (To - From) * Curve.Ease((now - Start).DividedBy(Duration));
}
