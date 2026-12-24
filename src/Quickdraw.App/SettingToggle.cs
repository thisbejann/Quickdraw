namespace Quickdraw.App;

/// <summary>
/// A setting the user can switch on or off, from the tray menu and the Settings window alike. Its state is read again
/// each time either is shown. <c>Help</c> is one line on what it does, for the Settings window only.
/// </summary>
sealed record SettingToggle(string Text, string Help, Func<bool> IsOn, Action<bool> Set);
