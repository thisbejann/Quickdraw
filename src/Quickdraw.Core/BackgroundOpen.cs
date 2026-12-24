namespace Quickdraw.Core;

/// <summary>
/// Opens something slow on a pool thread, so the thread that asked never waits, and hands it over once.
/// It is idle, or has one open that is running or finished but not taken. All calls come from one thread.
/// </summary>
/// <param name="close">Closes a result nobody takes, on whichever thread finds that out.</param>
public sealed class BackgroundOpen<T>(Action<T> close)
    where T : class
{
    Task<T>? _opening;

    /// <summary>Ends once every cancelled result is closed. The next open waits for it, so two never overlap.</summary>
    Task _cancelled = Task.CompletedTask;

    /// <summary>Starts <paramref name="open"/>, unless an earlier one is still running or not taken yet.</summary>
    public void Start(Func<T> open) =>
        _opening ??= _cancelled.ContinueWith(
            _ => open(), CancellationToken.None, TaskContinuationOptions.None, TaskScheduler.Default);

    /// <summary>The finished result, which the caller now owns. Null while it is still opening, and when the open failed.</summary>
    public T? TryTake()
    {
        if (_opening is not { IsCompleted: true } finished)
            return null;

        _opening = null;
        return finished.Exception is null ? finished.Result : null;
    }

    /// <summary>Waits for the open to finish, then takes it.</summary>
    public T? WaitAndTake()
    {
        if (_opening is not null)
            Task.WaitAny(_opening);
        return TryTake();
    }

    /// <summary>Gives up the open: a finished result closes before this returns, a running one as soon as it finishes.</summary>
    public void Cancel()
    {
        if (_opening is null)
            return;

        _cancelled = _opening.ContinueWith(
            opened =>
            {
                if (opened.Exception is null)
                    close(opened.Result);
            },
            CancellationToken.None, TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);
        _opening = null;
    }
}
