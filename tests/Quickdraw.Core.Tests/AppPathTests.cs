namespace Quickdraw.Core.Tests;

public class AppPathTests
{
    [Theory]
    [InlineData("app-1.0.9034")]
    [InlineData("1.2.3")]
    [InlineData("1.2")]
    [InlineData("APP-10.0")]
    public void IsVersionFolder_AppDashOrBareVersion_True(string name) => Assert.True(AppPath.IsVersionFolder(name));

    [Theory]
    [InlineData("1")]
    [InlineData("app-1")]
    [InlineData("v1.2")]
    [InlineData("app-1.2-beta")]
    [InlineData("1.2.")]
    [InlineData(".1.2")]
    [InlineData("1..2")]
    [InlineData("app1.2")]
    [InlineData("Discord")]
    [InlineData("")]
    [InlineData("1.٣")]
    public void IsVersionFolder_AnythingElse_False(string name) => Assert.False(AppPath.IsVersionFolder(name));

    [Theory]
    [InlineData(@"C:\D\app-1.0.9034\Discord.exe", @"C:\D\app-1.0.9035\Discord.exe")]
    [InlineData(@"C:\D\app-1.0.9034\Discord.exe", @"c:\d\APP-1.0.9035\discord.EXE")]
    [InlineData(@"C:\D\1.2\bin\x.exe", @"C:\D\1.3.0\bin\x.exe")]
    [InlineData(@"C:\D\app-1.2\x.exe", @"C:\D\1.3\x.exe")]
    [InlineData(@"C:\Apps\x.exe", @"c:\apps\X.EXE")]
    [InlineData("Microsoft.Calc!App", "microsoft.calc!app")]
    public void SameApp_DifferOnlyInVersionFolder_True(string a, string b) => Assert.True(AppPath.SameApp(a, b));

    [Theory]
    [InlineData(@"C:\D\app-1.0\Discord.exe", @"C:\E\app-1.0\Discord.exe")]
    [InlineData(@"C:\D\app-1.0\Discord.exe", @"C:\D\app-1.1\Update.exe")]
    [InlineData(@"C:\D\app-1.0\bin\x.exe", @"C:\D\app-1.1\lib\x.exe")]
    [InlineData(@"C:\D\app-1.0\x.exe", @"C:\D\app-1.1\sub\x.exe")]
    [InlineData(@"C:\D\old\x.exe", @"C:\D\app-1.1\x.exe")]
    [InlineData(@"C:\1.0\app-1.0\x.exe", @"C:\2.0\app-2.0\x.exe")]
    [InlineData(@"C:\D\1.0.exe", @"C:\D\2.0.exe")]
    public void SameApp_AnyOtherDifference_False(string a, string b) => Assert.False(AppPath.SameApp(a, b));

    [Theory]
    [InlineData("1.0.10", "1.0.9")]
    [InlineData("app-2.0", "1.9.9")]
    [InlineData("1.0.1", "1.0")]
    [InlineData("1.10", "1.009")]
    [InlineData("1.99999999999999999999", "1.99999999999999999998")]
    public void CompareVersions_ComparesPartsAsNumbers(string newer, string older)
    {
        Assert.True(AppPath.CompareVersions(newer, older) > 0);
        Assert.True(AppPath.CompareVersions(older, newer) < 0);
    }

    [Fact]
    public void CompareVersions_LeadingZeros_Equal() => Assert.Equal(0, AppPath.CompareVersions("1.02", "app-1.2"));

    /// <summary>A fake disk: the files that exist, and the folders that hold them.</summary>
    static string? ExeToStart(string appId, params string[] files)
    {
        IEnumerable<string> FoldersIn(string dir) =>
            files.Where(f => f.StartsWith(dir, StringComparison.OrdinalIgnoreCase))
                .Select(f => f.Substring(dir.Length).Split('\\'))
                .Where(rest => rest.Length > 1)
                .Select(rest => rest[0])
                .Distinct();

        return AppPath.ExeToStart(appId, FoldersIn, f => files.Contains(f, StringComparer.OrdinalIgnoreCase));
    }

    [Fact]
    public void ExeToStart_NewerFolderNextToOld_PicksNewer() =>
        Assert.Equal(
            @"C:\D\app-1.0.10\Discord.exe",
            ExeToStart(@"C:\D\app-1.0.9\Discord.exe", @"C:\D\app-1.0.9\Discord.exe", @"C:\D\app-1.0.10\Discord.exe"));

    [Fact]
    public void ExeToStart_OldFolderDeleted_PicksNewer() =>
        Assert.Equal(@"C:\D\app-1.1\bin\x.exe", ExeToStart(@"C:\D\app-1.0\bin\x.exe", @"C:\D\app-1.1\bin\x.exe"));

    [Fact]
    public void ExeToStart_NewestFolderWithoutTheExe_PicksNewestThatHasIt() =>
        Assert.Equal(
            @"C:\D\1.1\x.exe",
            ExeToStart(@"C:\D\1.0\x.exe", @"C:\D\1.0\x.exe", @"C:\D\1.1\x.exe", @"C:\D\1.2\other.exe", @"C:\D\packages\x.exe"));

    [Fact]
    public void ExeToStart_NoVersionFolderHoldsTheExe_Null() =>
        Assert.Null(ExeToStart(@"C:\D\app-1.0\x.exe", @"C:\D\Update.exe", @"C:\D\packages\x.exe"));

    [Fact]
    public void ExeToStart_VersionFolderAtDriveRoot_ListsTheRoot() =>
        Assert.Equal(@"C:\1.1\x.exe", ExeToStart(@"C:\1.0\x.exe", @"C:\1.1\x.exe"));

    [Fact]
    public void ExeToStart_UncShare_PicksNewer() =>
        Assert.Equal(@"\\srv\share\app-1.1\x.exe", ExeToStart(@"\\srv\share\app-1.0\x.exe", @"\\srv\share\app-1.1\x.exe"));

    [Fact]
    public void ExeToStart_NoVersionFolderInPath_Unchanged() =>
        Assert.Equal(@"C:\Apps\x.exe", ExeToStart(@"C:\Apps\x.exe"));

    [Fact]
    public void ExeToStart_StoreApp_Unchanged() =>
        Assert.Equal("Microsoft.Calc!App", ExeToStart("Microsoft.Calc!App"));
}
