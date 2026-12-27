namespace Quickdraw.Core;

/// <summary>Preferences remembered across restarts.</summary>
/// <param name="Muted">The Wheel makes no sounds.</param>
/// <param name="Enabled">Quickdraw takes over Alt+Tab.</param>
/// <param name="Sensitivity">What each mouse movement is multiplied by before it moves the Wheel's pointer.</param>
/// <param name="AnimationSpeed">How fast the Wheel opens, where 2 is twice as fast as normal.</param>
public sealed record AppSettings(
    bool Muted = false,
    bool Enabled = true,
    double Sensitivity = AppSettings.DefaultSensitivity,
    double AnimationSpeed = AppSettings.DefaultAnimationSpeed)
{
    public const double MinSensitivity = 0.5;
    public const double MaxSensitivity = 2.0;
    public const double DefaultSensitivity = 1.0;

    public const double MinAnimationSpeed = 0.5;
    public const double MaxAnimationSpeed = 2.0;
    public const double DefaultAnimationSpeed = 1.0;

    /// <summary>
    /// Reads the settings, or the defaults when the file is missing, unreadable or corrupt.
    /// A Sensitivity or Animation speed outside its range is moved to the nearest end.
    /// </summary>
    public static AppSettings Load(string path)
    {
        var saved = JsonFile.Read<AppSettings>(path) ?? new AppSettings();
        return saved with
        {
            Sensitivity = Compat.Clamp(saved.Sensitivity, MinSensitivity, MaxSensitivity),
            AnimationSpeed = Compat.Clamp(saved.AnimationSpeed, MinAnimationSpeed, MaxAnimationSpeed),
        };
    }

    public void Save(string path) => JsonFile.Write(path, this);
}
