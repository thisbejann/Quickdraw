using System.Diagnostics;
using System.Windows.Threading;
using Quickdraw.Core;

namespace Quickdraw.App;

/// <summary>Runs the <see cref="WheelSession"/> and applies its effects to the view and the desktop.</summary>
sealed class WheelController
{
    readonly WheelView _view;
    readonly SoundBoard _sounds;
    readonly Func<IReadOnlyList<WindowInfo>> _snapshot;
    readonly Func<double> _sensitivity;
    readonly DispatcherTimer _clock = new(DispatcherPriority.Input);
    WheelSession _session;

    /// <summary>The session's latest Pins, kept so a replacement session starts with them.</summary>
    IReadOnlyList<Pin> _pins;

    /// <summary>The <see cref="Stopwatch"/> timestamp of the Alt+Tab that began this session.</summary>
    long _tabAt;

    /// <summary>The Wheel closed, or stopped waiting to show.</summary>
    public event Action? Closed;

    public event Action<IReadOnlyList<Pin>>? PinsChanged;

    /// <summary>This Alt+Tab went to Windows, so the Tabs until Alt is released must go there too.</summary>
    public event Action? FellBackToWindows;

    public WheelController(
        SoundBoard sounds,
        Func<IReadOnlyList<WindowInfo>> snapshot,
        IReadOnlyList<Pin> pins,
        Func<double> sensitivity,
        Func<double> animationSpeed)
    {
        _view = new WheelView(animationSpeed);
        _sounds = sounds;
        _snapshot = snapshot;
        _pins = pins;
        _sensitivity = sensitivity;
        _session = NewSession();
        _view.CreateHandle();
        _view.PointerMoved += movement => TryDispatch(new WheelEvent.PointerMoved(movement));
        _view.Clicked += () => TryDispatch(new WheelEvent.Click());
        _view.RightClicked += () => TryDispatch(new WheelEvent.RightClick());
        _view.Scrolled += OnCycleWindow;
        _clock.Tick += (_, _) => OnClock();
        _view.Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, WarmUp);
    }

    public void OnTab(bool backward)
    {
        var opening = !IsUp;
        if (opening)
            _tabAt = Stopwatch.GetTimestamp();

        var handled = TryDispatch(new WheelEvent.Tab(backward));
        if (opening)
            PerfLog.Write(FormattableString.Invariant($"snapshot {Compat.GetElapsedTime(_tabAt).TotalMilliseconds:F1} ms"));

        if (!handled && opening)
            InputInjector.Tab();
        else if (opening)
        {
            RunClock();
            _view.Wake();
        }
    }

    public void OnEscape() => TryDispatch(new WheelEvent.Escape());

    public void OnCycleWindow(bool backward) => TryDispatch(new WheelEvent.CycleWindow(backward));

    public void OnStepPage(bool backward) => TryDispatch(new WheelEvent.StepPage(backward));

    public void OnAltReleased(int vk)
    {
        InputInjector.SuppressAltMenu();
        TryDispatch(new WheelEvent.AltUp());
        InputInjector.SuppressAltMenu();
        InputInjector.AltUp(vk);
    }

    public void Close()
    {
        _view.Dismiss();
        _view.Close();
    }

    /// <summary>Sends a Tick once the Show delay is due, and again until the session stops waiting.</summary>
    void RunClock()
    {
        _clock.Stop();
        if (!_session.IsWaitingToShow)
            return;

        var due = WheelSession.ShowDelay - Compat.GetElapsedTime(_tabAt);
        _clock.Interval = due > TimeSpan.Zero ? due : TimeSpan.FromMilliseconds(1);
        _clock.Start();
    }

    void OnClock()
    {
        TryDispatch(new WheelEvent.Tick(Compat.GetElapsedTime(_tabAt)));
        RunClock();
    }

    void WarmUp()
    {
        if (IsUp)
            return;

        try
        {
            var rehearsal = NewSession(() => null);
            rehearsal.Handle(new WheelEvent.Tab(false));
            rehearsal.Handle(new WheelEvent.Tick(WheelSession.ShowDelay));
            _view.Render(rehearsal.State);
            _view.WarmUp();
        }
        catch (Exception)
        {
            _view.Hide();
        }
    }

    bool IsUp => _session.State.IsShown || _session.IsWaitingToShow;

    WheelSession NewSession(Func<string?>? foregroundProcess = null) =>
        new(
            _snapshot,
            w => NativeMethods.IsWindow(w.Value),
            _pins,
            foregroundProcess ?? WindowSnapshot.ForegroundProcessPath,
            _sensitivity);

    void Launch(Pin pin) =>
        AppLauncher.Launch(
            pin,
            () => _view.Dispatcher.BeginInvoke(() => TryDispatch(new WheelEvent.LaunchFailed(pin))));

    bool TryDispatch(WheelEvent e)
    {
        var wasUp = IsUp;
        try
        {
            Dispatch(e);
            return true;
        }
        catch (Exception)
        {
            _session = NewSession();
            _view.Dismiss();
            return false;
        }
        finally
        {
            if (!_session.IsWaitingToShow)
                _clock.Stop();
            if (wasUp && !IsUp)
                Closed?.Invoke();
        }
    }

    void Dispatch(WheelEvent e)
    {
        var dispatchedAt = Stopwatch.GetTimestamp();
        foreach (var effect in _session.Handle(e))
        {
            switch (effect)
            {
                case WheelEffect.Show:
                    _view.Render(_session.State);
                    var dueAt = _tabAt + (long)(WheelSession.ShowDelay.TotalSeconds * Stopwatch.Frequency);
                    _view.ShowOnCursorMonitor(dueAt, dispatchedAt);
                    break;
                case WheelEffect.Hide:
                    _view.Dismiss();
                    break;
                case WheelEffect.SwitchTo s:
                    FocusSwitcher.SwitchTo(s.Window, s.Restore);
                    break;
                case WheelEffect.Launch l:
                    Launch(l.Pin);
                    break;
                case WheelEffect.PinsChanged c:
                    _pins = c.Pins;
                    PinsChanged?.Invoke(c.Pins);
                    break;
                case WheelEffect.PlaySound p:
                    _sounds.Play(p.Sound);
                    break;
                case WheelEffect.CloseShellOverlay:
                    InputInjector.CloseShellOverlay();
                    break;
                case WheelEffect.FallBackToWindows:
                    FellBackToWindows?.Invoke();
                    InputInjector.Tab();
                    break;
            }
        }

        _view.Render(_session.State);
    }
}
