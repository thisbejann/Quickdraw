namespace Quickdraw.Core;

/// <summary>Where a window goes on a screen.</summary>
public static class WindowPlacement
{
    /// <summary>The top-left that centres a window of the given size on a work area, in the same pixels as the area.</summary>
    public static (int X, int Y) Center(int left, int top, int right, int bottom, int width, int height) =>
        (left + (right - left - width) / 2, top + (bottom - top - height) / 2);
}
