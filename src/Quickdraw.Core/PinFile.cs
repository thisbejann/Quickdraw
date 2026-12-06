namespace Quickdraw.Core;

/// <summary>The Pins saved across restarts, in Slot order.</summary>
public static class PinFile
{
    /// <summary>
    /// Reads at most <see cref="WheelSession.MaxPins"/> Pins, one per App. A file that is missing, unreadable or not a
    /// list of Pins loads as no Pins.
    /// </summary>
    public static IReadOnlyList<Pin> Load(string path)
    {
        var pins = JsonFile.Read<List<Pin?>>(path);
        if (pins is null || pins.Any(p => p is null || string.IsNullOrWhiteSpace(p.AppId) || p.Name is null))
            return [];

        var kept = new List<Pin>();
        foreach (var pin in pins.OfType<Pin>())
        {
            if (!kept.Exists(k => AppPath.SameApp(k.AppId, pin.AppId)))
                kept.Add(pin);
        }

        return [.. kept.Take(WheelSession.MaxPins)];
    }

    public static void Save(string path, IReadOnlyList<Pin> pins) => JsonFile.Write(path, pins);
}
