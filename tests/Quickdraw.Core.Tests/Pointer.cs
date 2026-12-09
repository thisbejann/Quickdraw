namespace Quickdraw.Core.Tests;

/// <summary>Pointer movements for tests, on a 1920×1080 monitor at 100% scaling with the Hub in the middle.</summary>
static class Pointer
{
    public static readonly PointerReach ScreenReach = new(960, 540, 960, 540);

    /// <summary>The pointer at this offset from the Hub.</summary>
    public static WheelEvent At(double x, double y, PointerReach? reach = null) =>
        new WheelEvent.PointerMoved(new PointerOffset(x, y), reach ?? ScreenReach);

    /// <summary>The pointer this far from the Hub, this many degrees clockwise from the top.</summary>
    public static WheelEvent Toward(double degreesFromTop, double distance = 60)
    {
        var radians = (degreesFromTop - 90) * Math.PI / 180;
        return At(distance * Math.Cos(radians), distance * Math.Sin(radians));
    }
}
