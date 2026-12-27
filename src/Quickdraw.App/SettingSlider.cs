namespace Quickdraw.App;

/// <summary>A setting that multiplies something, shown as a percentage slider in the Settings window.</summary>
sealed record SettingSlider(double Min, double Max, double Default, Func<double> Get, Action<double> Set);
