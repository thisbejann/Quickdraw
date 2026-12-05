namespace Quickdraw.Core.Tests;

/// <summary>
/// Settings and pins written by each released version, under <c>Fixtures/&lt;version&gt;/</c>, still load with their
/// values. A format change adds a new folder and never edits an old one.
/// </summary>
public sealed class FormatCompatTests : IDisposable
{
    static readonly string FixturesDir = Path.Combine(AppContext.BaseDirectory, "Fixtures");

    static readonly Dictionary<string, (AppSettings Settings, Pin[] Pins)> Expected = new()
    {
        ["1.0.0"] = (
            new AppSettings(Muted: true, Enabled: false),
            [
                new(@"C:\Program Files\Mozilla Firefox\firefox.exe", "Firefox"),
                new("Microsoft.WindowsCalculator_8wekyb3d8bbwe!App", "Calculator"),
                new(@"C:\Apps\Éditeur\editor.exe", "Éditeur"),
            ]),
    };

    readonly string _dir = Path.Combine(Path.GetTempPath(), "quickdraw-tests-" + Guid.NewGuid().ToString("N"));

    public static TheoryData<string> Versions() => [.. Expected.Keys];

    public void Dispose()
    {
        if (Directory.Exists(_dir))
            Directory.Delete(_dir, recursive: true);
    }

    [Fact]
    public void EveryFixtureFolder_HasExpectedValues()
    {
        var folders = Directory.GetDirectories(FixturesDir).Select(Path.GetFileName).OrderBy(v => v, StringComparer.Ordinal);

        Assert.Equal(Expected.Keys.OrderBy(v => v, StringComparer.Ordinal), folders);
    }

    [Theory]
    [MemberData(nameof(Versions))]
    public void Settings_FromOlderVersion_LoadAndRoundTrip(string version)
    {
        var loaded = AppSettings.Load(Path.Combine(FixturesDir, version, "settings.json"));
        Assert.Equal(Expected[version].Settings, loaded);

        var copy = Path.Combine(_dir, "settings.json");
        loaded.Save(copy);
        Assert.Equal(loaded, AppSettings.Load(copy));
    }

    [Theory]
    [MemberData(nameof(Versions))]
    public void Pins_FromOlderVersion_LoadAndRoundTrip(string version)
    {
        var loaded = PinFile.Load(Path.Combine(FixturesDir, version, "pins.json"));
        Assert.Equal(Expected[version].Pins, loaded);

        var copy = Path.Combine(_dir, "pins.json");
        PinFile.Save(copy, loaded);
        Assert.Equal(loaded, PinFile.Load(copy));
    }
}
