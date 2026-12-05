namespace Quickdraw.Core;

/// <summary>Holds a per-session named mutex so only one copy of the app runs.</summary>
public sealed class SingleInstance : IDisposable
{
    readonly Mutex _mutex;

    SingleInstance(Mutex mutex) => _mutex = mutex;

    /// <summary>Claims <paramref name="name"/> for this process, or returns null when another holder already has it.</summary>
    public static SingleInstance? TryAcquire(string name)
    {
        var mutex = new Mutex(false, name, out var createdNew);
        if (createdNew) return new SingleInstance(mutex);
        mutex.Dispose();
        return null;
    }

    /// <summary>True when some process holds <paramref name="name"/>, without claiming it.</summary>
    public static bool IsHeld(string name)
    {
        if (!Mutex.TryOpenExisting(name, out var mutex)) return false;
        mutex.Dispose();
        return true;
    }

    public void Dispose() => _mutex.Dispose();
}
