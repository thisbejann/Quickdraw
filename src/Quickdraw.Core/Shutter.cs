namespace Quickdraw.Core;

/// <summary>A point as its distance from the Wheel's center and its degrees clockwise from a Slot's own angle.</summary>
public readonly record struct Polar(double Radius, double Degrees);

/// <summary>A blade's outline, by its four corners. Only the Hub's size and the twist change as the Wheel opens.</summary>
/// <param name="InnerRadius">The radius of the Hub, the open middle the blades leave.</param>
/// <param name="Twist">How far each side of a blade turns, in opposite directions at its inner and outer end.</param>
public readonly record struct BladeShape(double InnerRadius, double Twist)
{
    public const double SlotAngle = 360.0 / WheelSession.SlotCount;
    public const double OuterRadius = 232;
    public const double SideRadius = 195;
    public const double RestingInnerRadius = 120;
    public const double RestingTwist = 9.74;

    /// <summary>Turns the blade so the icon sits in its middle while keeping the Slot's true compass angle.</summary>
    const double Turn = 1.70;

    const double InnerHalfAngle = SlotAngle / 2 - 2.58;
    const double OuterHalfAngle = SlotAngle / 2 - 1.375;

    public static readonly BladeShape Resting = new(RestingInnerRadius, RestingTwist);

    // In drawing order: a side arc, the outer arc, the other side arc, then the inner arc back to the start.
    public Polar InnerStart => new(InnerRadius, Turn - InnerHalfAngle - Twist);

    public Polar OuterStart => new(OuterRadius, Turn - OuterHalfAngle + Twist);

    public Polar OuterEnd => new(OuterRadius, Turn + OuterHalfAngle + Twist);

    public Polar InnerEnd => new(InnerRadius, Turn + InnerHalfAngle - Twist);
}

/// <summary>How the Wheel looks at one moment of opening like a camera shutter.</summary>
/// <param name="Blade">The shape all the blades share.</param>
/// <param name="Contents">The opacity of the icons, Hub text, Page labels and Strip.</param>
/// <param name="Backdrop">The opacity of the dimmed Backdrop.</param>
public readonly record struct Shutter(BladeShape Blade, double Contents, double Backdrop)
{
    public static readonly TimeSpan Duration = TimeSpan.FromMilliseconds(200);

    static readonly TimeSpan ContentsStart = TimeSpan.FromMilliseconds(120);
    static readonly BladeShape Closed = new(7, 1.15 * 180 / Math.PI);
    static readonly CubicBezier Curve = new(.3, .4, .2, 1);

    /// <summary>The look <paramref name="sinceOpened"/> after the Wheel became visible.</summary>
    public static Shutter At(TimeSpan sinceOpened)
    {
        var progress = sinceOpened.DividedBy(Duration);
        var left = 1 - Curve.Ease(progress);
        double Between(double closed, double resting) => resting + (closed - resting) * left;
        var blade = new BladeShape(
            Between(Closed.InnerRadius, BladeShape.RestingInnerRadius),
            Between(Closed.Twist, BladeShape.RestingTwist));
        var contents = CubicBezier.EaseOut.Ease((sinceOpened - ContentsStart).DividedBy(Duration - ContentsStart));
        return new Shutter(blade, contents, CubicBezier.EaseOut.Ease(progress));
    }
}
