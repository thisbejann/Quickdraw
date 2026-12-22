namespace Quickdraw.Core.Tests;

/// <summary>Pointer movements for tests.</summary>
static class Pointer
{
    public static WheelEvent Move(double x, double y) => new WheelEvent.PointerMoved(new PointerOffset(x, y));

    /// <summary>A movement that takes the pointer from the Hub to this far out, this many degrees clockwise from the top.</summary>
    public static WheelEvent Toward(double degreesFromTop, double distance = 60)
    {
        var to = At(degreesFromTop, distance);
        return Move(to.X, to.Y);
    }

    /// <summary>A movement between two places, each given as degrees clockwise from the top and distance from the Hub.</summary>
    public static WheelEvent Between((double Degrees, double Distance) from, (double Degrees, double Distance) to)
    {
        var a = At(from.Degrees, from.Distance);
        var b = At(to.Degrees, to.Distance);
        return Move(b.X - a.X, b.Y - a.Y);
    }

    static PointerOffset At(double degreesFromTop, double distance)
    {
        var radians = (degreesFromTop - 90) * Math.PI / 180;
        return new(distance * Math.Cos(radians), distance * Math.Sin(radians));
    }
}
