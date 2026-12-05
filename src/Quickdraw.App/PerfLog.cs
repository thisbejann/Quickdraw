using System.Globalization;
using System.IO;

namespace Quickdraw.App;

/// <summary>Timing lines for checking the Wheel's speed, written only when QUICKDRAW_PERF=1.</summary>
static class PerfLog
{
    static readonly string? Path = Environment.GetEnvironmentVariable("QUICKDRAW_PERF") == "1"
        ? System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Quickdraw", "perf.log")
        : null;

    public static void Write(string line)
    {
        if (Path is null)
            return;

        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(Path)!);
        File.AppendAllText(Path, FormattableString.Invariant($"{DateTime.Now:HH:mm:ss.fff} {line}{Environment.NewLine}"));
    }
}

/// <summary>Collects the times of rendered frames during one animation, to show whether any vsync was missed.</summary>
sealed class FrameLog
{
    readonly List<TimeSpan> _times = [];
    string? _animation;
    TimeSpan _end;

    public void Start(string animation, TimeSpan end)
    {
        _times.Clear();
        (_animation, _end) = (animation, end);
    }

    /// <summary>Records a frame, and returns a summary once the animation has ended.</summary>
    public string? Add(TimeSpan renderingTime, TimeSpan now)
    {
        if (_animation is null)
            return null;

        if (_times.Count == 0 || _times[^1] != renderingTime)
            _times.Add(renderingTime);
        if (now < _end)
            return null;

        var gaps = _times.Zip(_times.Skip(1), (a, b) => (b - a).TotalMilliseconds).ToList();
        var summary = FormattableString.Invariant(
            $"{_animation}: {_times.Count} frames, max gap {(gaps.Count > 0 ? gaps.Max() : 0):F1} ms, gaps [{string.Join(" ", gaps.Select(g => g.ToString("F1", CultureInfo.InvariantCulture)))}]");
        Stop();
        return summary;
    }

    public void Stop() => _animation = null;
}
