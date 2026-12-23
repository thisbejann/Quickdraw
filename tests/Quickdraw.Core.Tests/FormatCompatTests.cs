namespace Quickdraw.Core.Tests;

/// <summary>
/// Settings and pins written by each released version, under <c>Fixtures/&lt;version&gt;/</c>, still load with their
/// values. A format change adds a new folder and never edits an old one.
/// </summary>
public sealed class FormatCompatTests : IDisposable
{
    static readonly string FixturesDir = Path.Combine(AppContext.BaseDirectory, "Fixtures");

    static readonly Dictionary<string, (AppSettings Settings, Pin[] Pins)> ExpectedByVersion = new()
    {
        ["1.0.0"] = (
            new AppSettings(Muted: true, Enabled: false),
            [
                new(@"C:\Program Files\Mozilla Firefox\firefox.exe", "Firefox"),
                new("Microsoft.WindowsCalculator_8wekyb3d8bbwe!App", "Calculator"),
                new(@"C:\Apps\Éditeur\editor.exe", "Éditeur"),
            ]),
        ["1.4.0"] = (
            new AppSettings(Muted: true, Enabled: false, Sensitivity: 1.5),
            [
                new(@"C:\Program Files\Mozilla Firefox\firefox.exe", "Firefox"),
                new("Microsoft.WindowsCalculator_8wekyb3d8bbwe!App", "Calculator"),
                new(@"C:\Apps\Éditeur\editor.exe", "Éditeur"),
            ]),
    };

    readonly string _dir = Path.Combine(Path.GetTempPath(), "quickdraw-tests-" + Guid.NewGuid().ToString("N"));

    static IEnumerable<string> FixtureFolders() =>
        Directory.GetDirectories(FixturesDir).Select(d => Path.GetFileName(d)!).OrderBy(v => v, StringComparer.Ordinal);

    public static TheoryData<string> FixtureVersions() => [.. FixtureFolders()];

    public void Dispose()
    {
        if (Directory.Exists(_dir))
            Directory.Delete(_dir, recursive: true);
    }

    [Fact]
    public void FixtureFolders_MatchExpectedVersions() =>
        Assert.Equal(ExpectedByVersion.Keys.OrderBy(v => v, StringComparer.Ordinal), FixtureFolders());

    [Theory]
    [MemberData(nameof(FixtureVersions))]
    public void Settings_FromOlderVersion_LoadAndRoundTrip(string version)
    {
        var loaded = AppSettings.Load(Path.Combine(FixturesDir, version, "settings.json"));
        Assert.Equal(ExpectedByVersion[version].Settings, loaded);

        var copy = Path.Combine(_dir, "settings.json");
        loaded.Save(copy);
        Assert.Equal(loaded, AppSettings.Load(copy));
    }

    [Theory]
    [MemberData(nameof(FixtureVersions))]
    public void Pins_FromOlderVersion_LoadAndRoundTrip(string version)
    {
        var loaded = PinFile.Load(Path.Combine(FixturesDir, version, "pins.json"));
        Assert.Equal(ExpectedByVersion[version].Pins, loaded);

        var copy = Path.Combine(_dir, "pins.json");
        PinFile.Save(copy, loaded);
        Assert.Equal(loaded, PinFile.Load(copy));
    }
}
