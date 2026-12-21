namespace Quickdraw.Core.Tests;

/// <summary>Pointer movements for tests.</summary>
static class Pointer
{
    /// <summary>The pointer at this offset from the Hub.</summary>
    public static WheelEvent At(double x, double y) => new WheelEvent.PointerMoved(new PointerOffset(x, y));

    /// <summary>The pointer this far from the Hub, this many degrees clockwise from the top.</summary>
    public static WheelEvent Toward(double degreesFromTop, double distance = 60)
    {
        var radians = (degreesFromTop - 90) * Math.PI / 180;
        return At(distance * Math.Cos(radians), distance * Math.Sin(radians));
    }
}
