namespace Quickdraw.Core;

/// <summary>Where the app keeps its settings, Pins and logs.</summary>
public static class DataFolder
{
    /// <summary>
    /// Moves <paramref name="former"/> to <paramref name="current"/> when only the former exists,
    /// so an upgrade from GTAltTab keeps its settings and Pins. Returns the folder to use.
    /// </summary>
    /// <remarks>
    /// If the move fails, this returns <paramref name="former"/>, so the app doesn't create
    /// <paramref name="current"/> and the next start tries the move again.
    /// </remarks>
    public static string Adopt(string former, string current)
    {
        if (Directory.Exists(current) || !Directory.Exists(former))
            return current;

        try
        {
            Directory.Move(former, current);
            return current;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return former;
        }
    }
}
