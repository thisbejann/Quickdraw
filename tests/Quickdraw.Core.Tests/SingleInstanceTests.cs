namespace Quickdraw.Core.Tests;

public class SingleInstanceTests
{
    static string UniqueName() => $"Quickdraw.Tests.{Guid.NewGuid():N}";

    [Fact]
    public void TryAcquire_WhileHeld_ReturnsNull()
    {
        var name = UniqueName();
        using var first = SingleInstance.TryAcquire(name);

        using var second = SingleInstance.TryAcquire(name);

        Assert.NotNull(first);
        Assert.Null(second);
    }

    [Fact]
    public void TryAcquire_AfterRelease_Succeeds()
    {
        var name = UniqueName();
        var first = SingleInstance.TryAcquire(name);
        Assert.NotNull(first);
        first.Dispose();

        using var again = SingleInstance.TryAcquire(name);

        Assert.NotNull(again);
    }

    [Fact]
    public void IsHeld_WhileHeld_IsTrue()
    {
        var name = UniqueName();
        using var holder = SingleInstance.TryAcquire(name);

        Assert.True(SingleInstance.IsHeld(name));
    }

    [Fact]
    public void IsHeld_NeverHeld_IsFalse_AndDoesNotClaim()
    {
        var name = UniqueName();

        Assert.False(SingleInstance.IsHeld(name));
        using var holder = SingleInstance.TryAcquire(name);
        Assert.NotNull(holder);
    }
}
