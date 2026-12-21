namespace Quickdraw.App;

/// <summary>A setting the user can switch on or off, from the tray menu and the Settings window alike. Its state is read again each time either is shown.</summary>
sealed record SettingToggle(string Text, Func<bool> IsOn, Action<bool> Set);
