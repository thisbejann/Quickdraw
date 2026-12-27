namespace Quickdraw.Core;

/// <summary>Where a window goes on a screen.</summary>
public static class WindowPlacement
{
    /// <summary>Centres a window of the given size on a work area, in the same pixels as the area. A window taller than the area gets the area's height.</summary>
    public static (int X, int Y, int Height) Center(int left, int top, int right, int bottom, int width, int height)
    {
        height = Math.Min(height, bottom - top);
        return (left + (right - left - width) / 2, top + (bottom - top - height) / 2, height);
    }
}
