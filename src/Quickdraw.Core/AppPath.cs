using System.Text.RegularExpressions;

namespace Quickdraw.Core;

/// <summary>
/// Matches an App's executable path across updates that install each version in a new Version Folder
/// (<c>...\Discord\app-1.0.9034\Discord.exe</c>). Looking at the disk is the caller's job.
/// </summary>
public static class AppPath
{
    static readonly Regex VersionFolder = new(@"^(app-)?[0-9]+(\.[0-9]+)+$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    static readonly char[] Separators = ['\\', '/'];

    /// <summary>A folder named <c>app-</c> plus a version, or just a version, with at least two dotted number parts.</summary>
    public static bool IsVersionFolder(string name) => VersionFolder.IsMatch(name);

    /// <summary>Whether two App IDs are the same App: equal ignoring case, or paths that differ only in one Version Folder.</summary>
    public static bool SameApp(string a, string b)
    {
        if (string.Equals(a, b, StringComparison.OrdinalIgnoreCase))
            return true;

        var (left, right) = (a.Split(Separators), b.Split(Separators));
        if (left.Length != right.Length)
            return false;

        var differ = Enumerable.Range(0, left.Length)
            .Where(i => !string.Equals(left[i], right[i], StringComparison.OrdinalIgnoreCase))
            .ToList();

        // The executable's own name is never a Version Folder, so the last segment must match.
        return differ.Count == 1
            && differ[0] < left.Length - 1
            && IsVersionFolder(left[differ[0]])
            && IsVersionFolder(right[differ[0]]);
    }

    /// <summary>Orders two Version Folder names by their number parts, so <c>1.0.10</c> is newer than <c>1.0.9</c>.</summary>
    public static int CompareVersions(string a, string b)
    {
        var (left, right) = (Parts(a), Parts(b));
        for (var i = 0; i < Math.Min(left.Length, right.Length); i++)
        {
            // Without leading zeros, a longer number is a bigger one, and equal lengths compare digit by digit.
            var order = left[i].Length != right[i].Length
                ? left[i].Length.CompareTo(right[i].Length)
                : string.CompareOrdinal(left[i], right[i]);
            if (order != 0)
                return order;
        }

        return left.Length.CompareTo(right.Length);
    }

    /// <summary>
    /// The executable to start for a Pin: for a path in a Version Folder, the same executable in the highest Version
    /// Folder that holds it, or null when none does. Any other App ID is returned as it is. <paramref name="foldersIn"/>
    /// names the folders directly inside a folder given with a trailing backslash, and <paramref name="exists"/> says
    /// whether a file exists.
    /// </summary>
    public static string? ExeToStart(string appId, Func<string, IEnumerable<string>> foldersIn, Func<string, bool> exists)
    {
        var segments = appId.Split(Separators);
        // The folder nearest the executable, and never the drive or the executable itself.
        var version = segments.Length - 2;
        while (version > 0 && !IsVersionFolder(segments[version]))
            version--;
        if (version <= 0)
            return appId;

        var parent = string.Join(@"\", segments.Take(version));
        var below = string.Join(@"\", segments.Skip(version + 1));
        // The trailing backslash matters for a bare drive: "C:" names that drive's current folder, not its root.
        return foldersIn(parent + @"\")
            .Where(IsVersionFolder)
            .OrderByDescending(f => f, Comparer<string>.Create(CompareVersions))
            .Select(f => $@"{parent}\{f}\{below}")
            .FirstOrDefault(exists);
    }

    static string[] Parts(string version) =>
        [.. version.Substring(version.IndexOf('-') + 1).Split('.').Select(p => p.TrimStart('0'))];
}
