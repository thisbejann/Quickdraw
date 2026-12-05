using System.Diagnostics;

namespace Quickdraw.Core;

/// <summary>Stand-ins for .NET functions that .NET Framework 4.8 lacks.</summary>
public static class Compat
{
    public static double Clamp(double value, double min, double max) => value < min ? min : value > max ? max : value;

    public static TimeSpan GetElapsedTime(long from) => GetElapsedTime(from, Stopwatch.GetTimestamp());

    public static TimeSpan GetElapsedTime(long from, long to) =>
        TimeSpan.FromTicks((long)((to - from) * ((double)TimeSpan.TicksPerSecond / Stopwatch.Frequency)));

    public static double DividedBy(this TimeSpan time, TimeSpan by) => (double)time.Ticks / by.Ticks;

    internal static TValue? GetValueOrDefault<TKey, TValue>(this Dictionary<TKey, TValue> values, TKey key)
        where TKey : notnull =>
        values.TryGetValue(key, out var value) ? value : default;

    internal static TValue GetValueOrDefault<TKey, TValue>(this Dictionary<TKey, TValue> values, TKey key, TValue fallback)
        where TKey : notnull =>
        values.TryGetValue(key, out var value) ? value : fallback;
}
