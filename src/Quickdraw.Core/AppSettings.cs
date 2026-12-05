namespace Quickdraw.Core;

/// <summary>Preferences remembered across restarts.</summary>
public sealed record AppSettings(bool Muted = false, bool Enabled = true)
{
    /// <summary>Reads the settings, or the defaults when the file is missing, unreadable or corrupt.</summary>
    public static AppSettings Load(string path) => JsonFile.Read<AppSettings>(path) ?? new AppSettings();

    public void Save(string path) => JsonFile.Write(path, this);
}
