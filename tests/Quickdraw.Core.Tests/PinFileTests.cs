namespace Quickdraw.Core.Tests;

public sealed class PinFileTests : IDisposable
{
    readonly string _dir = Path.Combine(Path.GetTempPath(), "quickdraw-tests-" + Guid.NewGuid().ToString("N"));

    string FilePath => Path.Combine(_dir, "nested", "pins.json");

    public void Dispose()
    {
        if (Directory.Exists(_dir))
            Directory.Delete(_dir, recursive: true);
    }

    void Write(string content)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        File.WriteAllText(FilePath, content);
    }

    static string Entry(string appId) => $$"""{"AppId":"{{appId}}","Name":"{{appId}}"}""";

    [Fact]
    public void Save_ThenLoad_RoundTripsInOrder()
    {
        Pin[] pins = [new(@"C:\Apps\Édge.exe", "Edge"), new("Microsoft.Calc!App", "Calculator")];

        PinFile.Save(FilePath, pins);

        Assert.Equal(pins, PinFile.Load(FilePath));
    }

    [Fact]
    public void Save_NoPinsOverExistingFile_Replaces()
    {
        PinFile.Save(FilePath, [new Pin("a", "A")]);
        PinFile.Save(FilePath, []);

        Assert.Empty(PinFile.Load(FilePath));
        Assert.False(File.Exists(FilePath + ".tmp"));
    }

    [Fact]
    public void Load_MissingFile_GivesNoPins() => Assert.Empty(PinFile.Load(FilePath));

    [Theory]
    [InlineData("")]
    [InlineData("{ not json")]
    [InlineData("null")]
    [InlineData("{}")]
    [InlineData("[1]")]
    [InlineData("[null]")]
    [InlineData("""[{}]""")]
    [InlineData("""[{"AppId":"a"}]""")]
    [InlineData("""[{"Name":"A"}]""")]
    [InlineData("""[{"AppId":"  ","Name":"A"}]""")]
    [InlineData("""[{"AppId":"a","Name":"A"},{"AppId":null,"Name":"B"}]""")]
    [InlineData("""[{"AppId":5,"Name":"A"}]""")]
    public void Load_NotAPinList_GivesNoPins(string content)
    {
        Write(content);

        Assert.Empty(PinFile.Load(FilePath));
    }

    [Fact]
    public void Load_SameAppTwice_KeepsTheFirst()
    {
        Write($"[{Entry("a")},{Entry("b")},{Entry("A")}]");

        Assert.Equal(["a", "b"], PinFile.Load(FilePath).Select(p => p.AppId));
    }

    [Fact]
    public void Load_TwoVersionsOfOneApp_KeepsTheFirst()
    {
        PinFile.Save(FilePath, [new(@"C:\D\app-1.0\D.exe", "D"), new(@"C:\D\app-1.1\D.exe", "D")]);

        Assert.Equal([@"C:\D\app-1.0\D.exe"], PinFile.Load(FilePath).Select(p => p.AppId));
    }

    [Fact]
    public void Load_MoreThanEight_KeepsTheFirstEight()
    {
        var ids = Enumerable.Range(0, 10).Select(i => $"app{i}").ToList();
        Write($"[{string.Join(",", ids.Select(Entry))}]");

        Assert.Equal(ids.Take(WheelSession.MaxPins), PinFile.Load(FilePath).Select(p => p.AppId));
    }
}
