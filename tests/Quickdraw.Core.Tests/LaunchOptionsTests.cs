namespace Quickdraw.Core.Tests;

public sealed class LaunchOptionsTests
{
    [Fact]
    public void Parse_NoArguments_IsANormalStart() =>
        Assert.Equal(new LaunchOptions(false, null), LaunchOptions.Parse([]));

    [Fact]
    public void Parse_SelfTestWithDataDir_ReadsBoth() =>
        Assert.Equal(
            new LaunchOptions(true, @"C:\temp\smoke"),
            LaunchOptions.Parse(["--self-test", "--data-dir", @"C:\temp\smoke"]));

    [Fact]
    public void Parse_UnknownArguments_AreIgnored() =>
        Assert.Equal(new LaunchOptions(true, null), LaunchOptions.Parse(["--verbose", "--self-test"]));

    [Fact]
    public void Parse_DataDirWithoutFolder_LeavesItUnset() =>
        Assert.Equal(new LaunchOptions(true, null), LaunchOptions.Parse(["--self-test", "--data-dir"]));

    [Theory]
    [InlineData(true, false, 0)]
    [InlineData(true, true, 0)]
    [InlineData(false, true, 0)]
    [InlineData(false, false, 1)]
    public void SelfTestExitCode_MissingHookFailsOnlyOffCi(bool keyHookInstalled, bool onCi, int expected) =>
        Assert.Equal(expected, LaunchOptions.SelfTestExitCode(keyHookInstalled, onCi));
}
