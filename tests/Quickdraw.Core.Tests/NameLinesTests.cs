namespace Quickdraw.Core.Tests;

public class NameLinesTests
{
    static IReadOnlyList<string> Split(string name, int width) => NameLines.Split(name, line => line.Length <= width);

    [Theory]
    [InlineData("Terminal", 13)]
    [InlineData("Visual Studio Code", 18)]
    public void Split_NameThatFits_IsOneLine(string name, int width) => Assert.Equal([name], Split(name, width));

    [Theory]
    [InlineData(13, "Visual Studio", "Code")]
    [InlineData(11, "Visual", "Studio Code")]
    public void Split_LongName_PutsAsManyWordsAsFitOnTheFirstLine(int width, string first, string second) =>
        Assert.Equal([first, second], Split("Visual Studio Code", width));

    [Fact]
    public void Split_NameTooLongForTwoLines_KeepsTheRestOnTheSecond() =>
        Assert.Equal(["Microsoft", "SQL Server Management Studio"], Split("Microsoft SQL Server Management Studio", 9));

    [Fact]
    public void Split_FirstWordTooLong_StillWrapsAfterIt() =>
        Assert.Equal(["Supercalifragilistic", "Editor"], Split("Supercalifragilistic Editor", 9));

    [Fact]
    public void Split_OneLongWord_IsOneLine() => Assert.Equal(["WindowsTerminal"], Split("WindowsTerminal", 9));
}
