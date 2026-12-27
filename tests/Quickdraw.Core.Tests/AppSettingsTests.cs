namespace Quickdraw.Core.Tests;

public sealed class AppSettingsTests : IDisposable
{
    readonly string _dir = Path.Combine(Path.GetTempPath(), "quickdraw-tests-" + Guid.NewGuid().ToString("N"));

    string FilePath => Path.Combine(_dir, "nested", "settings.json");

    public void Dispose()
    {
        if (Directory.Exists(_dir))
            Directory.Delete(_dir, recursive: true);
    }

    [Fact]
    public void Save_ThenLoad_RoundTrips()
    {
        var settings = new AppSettings(Muted: true, Enabled: false, Sensitivity: 1.3, AnimationSpeed: 0.7);

        settings.Save(FilePath);

        Assert.Equal(settings, AppSettings.Load(FilePath));
    }

    [Fact]
    public void Save_OverExistingFile_Replaces()
    {
        new AppSettings(Muted: true).Save(FilePath);
        new AppSettings(Muted: false).Save(FilePath);

        Assert.False(AppSettings.Load(FilePath).Muted);
        Assert.False(File.Exists(FilePath + ".tmp"));
    }

    [Fact]
    public void Load_MissingFile_GivesDefaults()
    {
        Assert.Equal(new AppSettings(), AppSettings.Load(FilePath));
    }

    [Fact]
    public void Load_FileFromBeforeEnabled_IsEnabled()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        File.WriteAllText(FilePath, "{\"Muted\":true}");

        Assert.Equal(new AppSettings(Muted: true, Enabled: true), AppSettings.Load(FilePath));
    }

    [Fact]
    public void Load_FileFromBeforeSensitivity_IsAtDefault()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        File.WriteAllText(FilePath, "{\"Muted\":true,\"Enabled\":false}");

        Assert.Equal(new AppSettings(Muted: true, Enabled: false, Sensitivity: 1.0), AppSettings.Load(FilePath));
    }

    [Theory]
    [InlineData("-1", 0.5)]
    [InlineData("0.49", 0.5)]
    [InlineData("0.5", 0.5)]
    [InlineData("2", 2.0)]
    [InlineData("50", 2.0)]
    public void Load_Sensitivity_IsKeptInRange(string saved, double loaded)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        File.WriteAllText(FilePath, $"{{\"Muted\":true,\"Sensitivity\":{saved}}}");

        Assert.Equal(new AppSettings(Muted: true, Sensitivity: loaded), AppSettings.Load(FilePath));
    }

    [Theory]
    [InlineData("0", 0.5)]
    [InlineData("0.5", 0.5)]
    [InlineData("2", 2.0)]
    [InlineData("50", 2.0)]
    public void Load_AnimationSpeed_IsKeptInRange(string saved, double loaded)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        File.WriteAllText(FilePath, $"{{\"Muted\":true,\"AnimationSpeed\":{saved}}}");

        Assert.Equal(new AppSettings(Muted: true, AnimationSpeed: loaded), AppSettings.Load(FilePath));
    }

    [Theory]
    [InlineData("{ not json")]
    [InlineData("")]
    [InlineData("null")]
    [InlineData("{\"Muted\": \"yes\"}")]
    public void Load_CorruptFile_GivesDefaults(string content)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        File.WriteAllText(FilePath, content);

        Assert.Equal(new AppSettings(), AppSettings.Load(FilePath));
    }
}
