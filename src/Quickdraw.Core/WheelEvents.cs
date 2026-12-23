namespace Quickdraw.Core;

/// <summary>A pointer position relative to the Hub, or a movement of it, in device-independent pixels with y pointing down.</summary>
public readonly record struct PointerOffset(double X, double Y)
{
    public double Length => Math.Sqrt(X * X + Y * Y);

    public PointerOffset Add(PointerOffset movement) => new(X + movement.X, Y + movement.Y);

    public PointerOffset Times(double factor) => new(X * factor, Y * factor);

    /// <summary>The offset in the same direction, at most <paramref name="radius"/> from the Hub.</summary>
    public PointerOffset Within(double radius) =>
        Length <= radius ? this : new(X * radius / Length, Y * radius / Length);
}

/// <summary>Input that drives the Wheel.</summary>
public abstract record WheelEvent
{
    /// <summary>Alt+Tab or Shift+Alt+Tab, and each further step while the Wheel is open.</summary>
    public sealed record Tab(bool Backward) : WheelEvent;

    /// <summary>The mouse wheel or an arrow key: the next older Window of the selected App, or the newer one when Backward.</summary>
    public sealed record CycleWindow(bool Backward) : WheelEvent;

    /// <summary>Q/E or ←/→: the next Page, or the one before it when Backward.</summary>
    public sealed record StepPage(bool Backward) : WheelEvent;

    public sealed record Escape : WheelEvent;

    public sealed record AltUp : WheelEvent;

    /// <summary>The mouse moved this far since the last one. The real cursor stays hidden on the Hub, and only its movement counts.</summary>
    public sealed record PointerMoved(PointerOffset Movement) : WheelEvent;

    public sealed record Click : WheelEvent;

    /// <summary>Pins the selected App or, on the Pinned Page, unpins it.</summary>
    public sealed record RightClick : WheelEvent;

    /// <summary>A <see cref="WheelEffect.Launch"/> did not start its App.</summary>
    public sealed record LaunchFailed(Pin Pin) : WheelEvent;

    /// <summary>The clock: how long Alt+Tab has been held since the press that began this session.</summary>
    public sealed record Tick(TimeSpan Held) : WheelEvent;
}

/// <summary>A short sound that gives the Wheel feedback.</summary>
public enum Sound
{
    /// <summary>The Selection changed.</summary>
    Tick,

    /// <summary>A Switch happened.</summary>
    Switch,

    /// <summary>Something went wrong.</summary>
    Error,
}

/// <summary>Work the host must do after an event.</summary>
public abstract record WheelEffect
{
    public sealed record Show : WheelEffect;

    public sealed record Hide : WheelEffect;

    public sealed record SwitchTo(WindowHandle Window, bool Restore) : WheelEffect;

    /// <summary>Start the Pin's App without waiting for it, and send <see cref="WheelEvent.LaunchFailed"/> if it won't start.</summary>
    public sealed record Launch(Pin Pin) : WheelEffect;

    /// <summary>Save the Pins.</summary>
    public sealed record PinsChanged(IReadOnlyList<Pin> Pins) : WheelEffect;

    /// <summary>Play this sound without waiting for it.</summary>
    public sealed record PlaySound(Sound Sound) : WheelEffect;

    /// <summary>Close the focused Shell overlay, which the Wheel can't draw above.</summary>
    public sealed record CloseShellOverlay : WheelEffect;

    /// <summary>Give this Alt+Tab to Windows, and every Tab until Alt is released.</summary>
    public sealed record FallBackToWindows : WheelEffect;
}
