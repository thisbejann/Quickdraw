namespace Quickdraw.Core;

/// <summary>Stub: the matching rules for an App path whose Version Folder changes on update.</summary>
public static class AppPath
{
    public static bool IsVersionFolder(string name) => throw new NotImplementedException();

    public static bool SameApp(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);

    public static int CompareVersions(string a, string b) => throw new NotImplementedException();

    public static string? LaunchPath(string appId, Func<string, IEnumerable<string>> foldersIn, Func<string, bool> exists) =>
        throw new NotImplementedException();
}
