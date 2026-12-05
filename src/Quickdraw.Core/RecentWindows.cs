namespace Quickdraw.Core;

/// <summary>Remembers the order in which Windows were last active, which z-order loses when a Window is minimized.</summary>
public sealed class RecentWindows
{
    readonly List<WindowHandle> _newestFirst = [];

    /// <summary>Records the first of these that Alt+Tab could list, so a dialog counts as its owner. Does nothing if there is none.</summary>
    /// <param name="windowThenOwners">The active window, its owner, that window's owner, and so on.</param>
    public void Activated(IEnumerable<(WindowHandle Handle, WindowTraits Traits)> windowThenOwners)
    {
        foreach (var (handle, traits) in windowThenOwners)
        {
            // Not IsListed: a new window can be active a moment before it is shown.
            if (!traits.HasListableStyle())
                continue;

            _newestFirst.Remove(handle);
            _newestFirst.Insert(0, handle);
            return;
        }
    }

    /// <summary>Forgets a closed window, so a new window that reuses its handle starts unrecorded.</summary>
    public void Closed(WindowHandle window) => _newestFirst.Remove(window);

    /// <summary>The same windows, most recently used first: recorded ones, then the rest in z-order.</summary>
    public IReadOnlyList<WindowInfo> Order(IReadOnlyList<WindowInfo> zOrder)
    {
        var ranks = _newestFirst.Select((handle, rank) => (handle, rank)).ToDictionary(x => x.handle, x => x.rank);
        return [.. zOrder.OrderBy(w => ranks.GetValueOrDefault(w.Handle, int.MaxValue))];
    }
}
