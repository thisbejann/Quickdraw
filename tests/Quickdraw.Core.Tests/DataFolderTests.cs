namespace Quickdraw.Core.Tests;

public sealed class DataFolderTests : IDisposable
{
    readonly string _root = Path.Combine(Path.GetTempPath(), "quickdraw-tests-" + Guid.NewGuid().ToString("N"));

    string Former => Path.Combine(_root, "GTAltTab");
    string Current => Path.Combine(_root, "Quickdraw");

    public void Dispose()
    {
        if (Directory.Exists(_root))
            Directory.Delete(_root, recursive: true);
    }

    static void Write(string folder, string file, string text)
    {
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, file), text);
    }

    [Fact]
    public void Adopt_OnlyFormerExists_MovesEverything()
    {
        Write(Former, "settings.json", "{\"Muted\":true}");
        Write(Former, "pins.json", "[]");
        Write(Former, "perf.log", "open 12ms");

        Assert.Equal(Current, DataFolder.Adopt(Former, Current));

        Assert.False(Directory.Exists(Former));
        Assert.Equal("{\"Muted\":true}", File.ReadAllText(Path.Combine(Current, "settings.json")));
        Assert.Equal("[]", File.ReadAllText(Path.Combine(Current, "pins.json")));
        Assert.Equal("open 12ms", File.ReadAllText(Path.Combine(Current, "perf.log")));
    }

    [Fact]
    public void Adopt_CurrentExists_LeavesBothAlone()
    {
        Write(Former, "settings.json", "old");
        Write(Current, "settings.json", "new");

        Assert.Equal(Current, DataFolder.Adopt(Former, Current));

        Assert.Equal("old", File.ReadAllText(Path.Combine(Former, "settings.json")));
        Assert.Equal("new", File.ReadAllText(Path.Combine(Current, "settings.json")));
    }

    [Fact]
    public void Adopt_NeitherExists_CreatesNothing()
    {
        Assert.Equal(Current, DataFolder.Adopt(Former, Current));

        Assert.False(Directory.Exists(Current));
    }

    [Fact]
    public void Adopt_MoveFails_KeepsUsingFormerSoTheNextStartRetries()
    {
        Write(Former, "pins.json", "[\"pinned\"]");

        string used;
        using (File.Open(Path.Combine(Former, "pins.json"), FileMode.Open, FileAccess.Read, FileShare.None))
            used = DataFolder.Adopt(Former, Current);

        Assert.Equal(Former, used);
        Assert.False(Directory.Exists(Current));
        Assert.Equal(Current, DataFolder.Adopt(Former, Current));
        Assert.Equal("[\"pinned\"]", File.ReadAllText(Path.Combine(Current, "pins.json")));
    }
}
