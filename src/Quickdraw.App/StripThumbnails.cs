using System.Diagnostics;
using Quickdraw.Core;

namespace Quickdraw.App;

/// <summary>The live DWM thumbnails the Strip draws onto the Wheel's window, one per Window it shows.</summary>
sealed class StripThumbnails
{
    readonly Dictionary<WindowHandle, nint> _thumbnails = [];

    /// <summary>
    /// Shows a thumbnail of each Window inside its area, in physical pixels of <paramref name="destination"/>, keeping its aspect ratio.
    /// Thumbnails of Windows not in <paramref name="areas"/> are removed.
    /// </summary>
    /// <returns>The Windows that now show a thumbnail.</returns>
    public HashSet<WindowHandle> Sync(nint destination, IReadOnlyDictionary<WindowHandle, NativeRect> areas)
    {
        var started = Stopwatch.GetTimestamp();
        var (kept, registered) = (0, 0);
        foreach (var window in _thumbnails.Keys.Where(w => !areas.ContainsKey(w)).ToList())
            Remove(window);

        var shown = new HashSet<WindowHandle>();
        foreach (var pair in areas)
        {
            var window = pair.Key;
            if (_thumbnails.TryGetValue(window, out var thumbnail))
            {
                kept++;
            }
            else if (NativeMethods.DwmRegisterThumbnail(destination, window.Value, out thumbnail) == 0)
            {
                _thumbnails[window] = thumbnail;
                registered++;
            }
            else
            {
                continue;
            }

            if (Fit(thumbnail, pair.Value))
                shown.Add(window);
            else
                Remove(window);
        }

        if (areas.Count > 0)
        {
            var milliseconds = Compat.GetElapsedTime(started, Stopwatch.GetTimestamp()).TotalMilliseconds;
            PerfLog.Write(FormattableString.Invariant(
                $"strip thumbnails {milliseconds:F1} ms: {registered} registered, {kept} kept, {shown.Count} shown"));
        }

        return shown;
    }

    /// <summary>Removes every thumbnail, so none outlives the open Wheel.</summary>
    public void Clear()
    {
        foreach (var thumbnail in _thumbnails.Values)
            _ = NativeMethods.DwmUnregisterThumbnail(thumbnail);
        _thumbnails.Clear();
    }

    void Remove(WindowHandle window)
    {
        _ = NativeMethods.DwmUnregisterThumbnail(_thumbnails[window]);
        _thumbnails.Remove(window);
    }

    /// <summary>Places the thumbnail centred in <paramref name="area"/> at the source Window's aspect ratio. False when the Window has no size.</summary>
    static bool Fit(nint thumbnail, NativeRect area)
    {
        if (NativeMethods.DwmQueryThumbnailSourceSize(thumbnail, out var source) != 0 || source.Width <= 0 || source.Height <= 0)
            return false;

        var (width, height) = (area.Right - area.Left, area.Bottom - area.Top);
        var scale = Math.Min((double)width / source.Width, (double)height / source.Height);
        var (fitWidth, fitHeight) = ((int)Math.Round(source.Width * scale), (int)Math.Round(source.Height * scale));
        var left = area.Left + (width - fitWidth) / 2;
        var top = area.Top + (height - fitHeight) / 2;
        var properties = new ThumbnailProperties
        {
            Flags = ThumbnailProperties.SetDestination | ThumbnailProperties.SetOpacity | ThumbnailProperties.SetVisible,
            Destination = new NativeRect { Left = left, Top = top, Right = left + fitWidth, Bottom = top + fitHeight },
            Opacity = 255,
            Visible = 1,
        };
        return NativeMethods.DwmUpdateThumbnailProperties(thumbnail, properties) == 0;
    }
}
