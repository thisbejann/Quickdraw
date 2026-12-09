using System.Diagnostics;
using System.Runtime;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using System.Windows.Threading;
using Quickdraw.Core;
using SharpGen.Runtime;
using Brush = System.Windows.Media.Brush;
using Brushes = System.Windows.Media.Brushes;
using Color = System.Windows.Media.Color;
using FontFamily = System.Windows.Media.FontFamily;
using Image = System.Windows.Controls.Image;
using Point = System.Windows.Point;
using Rectangle = System.Windows.Shapes.Rectangle;
using Size = System.Windows.Size;

namespace Quickdraw.App;

/// <summary>The Wheel's window: created once, then shown over a Backdrop of the cursor's monitor on every Alt+Tab.</summary>
sealed partial class WheelView : Window
{
    const double Center = 300;
    const double Rim = 232;
    const double HubRadius = 98;
    const double IconRadius = 168;
    const double IconSize = 40;
    const double SelectedIconScale = 1.14;
    const double CantLaunchOpacity = .35;
    const double PinMarkSize = 9;
    const double ClosedScale = .92;
    const double SlotAngle = 360.0 / WheelSession.SlotCount;

    static readonly TimeSpan OpenDuration = TimeSpan.FromMilliseconds(120);
    static readonly TimeSpan FadeDuration = TimeSpan.FromMilliseconds(110);
    static readonly TimeSpan SleepDelay = TimeSpan.FromSeconds(2);
    static readonly CubicBezier OpenCurve = new(.2, .9, .25, 1.15);
    static readonly CubicBezier EaseOut = new(0, 0, .58, 1);

    static readonly Brush Faint = Solid(0xFF, 0x6C, 0x76, 0x86);
    static readonly Brush Muted = Frozen(new SolidColorBrush(Color.FromRgb(0xAA, 0xB3, 0xC2)));
    static readonly Brush PinBlue = Solid(0xFF, 0x6A, 0xA5, 0xFF);
    static readonly Brush PinEdge = Solid(0xFF, 0x10, 0x12, 0x17);

    readonly Backdrop _backdrop = new();
    readonly Stopwatch _clock = Stopwatch.StartNew();
    readonly RotateTransform _wedgeTurn = new(0, Center, Center);
    readonly Path _wedge;
    readonly Canvas _slotLayer = new();
    readonly TextBlock _name = HubText(19, FontWeights.Bold, Brushes.White);
    readonly TextBlock _detail = HubText(11, FontWeights.Normal, Muted);
    readonly TextBlock _counter = HubText(11, FontWeights.SemiBold, Muted);
    readonly StackPanel _tabs = new() { Orientation = Orientation.Horizontal };
    readonly List<ScaleTransform> _iconScales = [];
    readonly DispatcherTimer _sleepTimer = new() { Interval = SleepDelay };
    readonly FrameLog _openFrames = new();
    readonly FrameLog _sweepFrames = new();
    readonly MouseHook _mouseHook;

    /// <summary>Changed every frame so WPF and the GPU keep presenting while the Wheel is open; idle, the first frames of a sweep come a vsync late.</summary>
    readonly Rectangle _keepAlive = new() { Width = 1, Height = 1, Fill = Brushes.Black, Opacity = .01 };

    IReadOnlyList<WheelPage>? _renderedPages;
    int _renderedPage;
    int _selection = -1;
    int _deselected = -1;
    Sweep _sweep;
    TimeSpan _openedAt;
    OpenSteps _openSteps;
    bool _cloaked;
    bool _asleep;
    bool _firstFrameRendered;

    NativePoint _hub;

    /// <summary>The pointer the Wheel reports. The real cursor stays on the Hub, and only its movement counts.</summary>
    PointerOffset _pointer;

    /// <summary>How far the pointer can go from the Hub: to the edges of the Wheel's monitor.</summary>
    PointerReach _reach;

    /// <summary>Mouse movement in physical pixels since the last frame.</summary>
    int _movedX, _movedY;
    NativePoint _pointerBeforeOpen;
    double _scale = 1;

    /// <summary>True while the Wheel opens once, cloaked, at startup, so the first real open is not slowed by first-time work.</summary>
    bool _warmingUp;

    /// <summary>Raised every frame while shown.</summary>
    public event Action<PointerOffset, PointerReach>? PointerMoved;

    public event Action? Clicked;

    public event Action? RightClicked;

    /// <summary>The mouse wheel turned: true when it turned up, toward the selected App's newer Windows.</summary>
    public event Action<bool>? Scrolled;

    public WheelView()
    {
        _mouseHook = new MouseHook(
            up => Dispatcher.BeginInvoke(DispatcherPriority.Send, () => Scrolled?.Invoke(up)),
            (dx, dy) => (_movedX, _movedY) = (_movedX + dx, _movedY + dy));
        _sleepTimer.Tick += (_, _) => Sleep();
        InitializeComponent();
        Wheel.SetValue(TextElement.FontFamilyProperty, new FontFamily("Segoe UI"));

        Wheel.Children.Add(new Ellipse
        {
            Width = Rim * 2,
            Height = Rim * 2,
            Margin = new Thickness(Center - Rim),
            Fill = Solid(0xE6, 0x10, 0x12, 0x17),
            Stroke = Solid(0x24, 0xFF, 0xFF, 0xFF),
            Effect = new DropShadowEffect { Direction = 270, ShadowDepth = 18, BlurRadius = 44, Opacity = .55 },
            CacheMode = new BitmapCache(),
        });

        for (var i = 0; i < WheelSession.SlotCount; i++)
        {
            var angle = i * SlotAngle + SlotAngle / 2;
            var from = At(HubRadius + 6, angle);
            var to = At(Rim - 4, angle);
            Wheel.Children.Add(new Line
            {
                X1 = from.X,
                Y1 = from.Y,
                X2 = to.X,
                Y2 = to.Y,
                Stroke = Solid(0x12, 0xFF, 0xFF, 0xFF),
            });
        }

        _wedge = new Path
        {
            Data = Sector(HubRadius + 8, Rim + 12, -SlotAngle / 2 + .6, SlotAngle / 2 - .6),
            Fill = Frozen(new LinearGradientBrush(
                [
                    new GradientStop(Color.FromArgb(0x8C, 0x2F, 0x62, 0xA8), 0),
                    new GradientStop(Color.FromArgb(0xF2, 0x6A, 0xA5, 0xFF), 1),
                ],
                new Point(0, 1),
                new Point(0, 0))),
            Stroke = Solid(0xB3, 0x9C, 0xC4, 0xFF),
            RenderTransform = _wedgeTurn,
            Visibility = Visibility.Collapsed,
        };
        Wheel.Children.Add(_wedge);
        Wheel.Children.Add(_slotLayer);
        Wheel.Children.Add(_stripLayer);

        Wheel.Children.Add(new Ellipse
        {
            Width = HubRadius * 2,
            Height = HubRadius * 2,
            Margin = new Thickness(Center - HubRadius),
            Fill = Frozen(new RadialGradientBrush(Color.FromRgb(0x2A, 0x2F, 0x39), Color.FromRgb(0x12, 0x15, 0x1A))),
            Stroke = Solid(0x1A, 0xFF, 0xFF, 0xFF),
        });
        _detail.Margin = new Thickness(0, 6, 0, 0);
        _counter.Margin = new Thickness(0, 4, 0, 0);
        Wheel.Children.Add(_keepAlive);
        Wheel.Children.Add(new Grid
        {
            Width = HubRadius * 2,
            Height = HubRadius * 2,
            Margin = new Thickness(Center - HubRadius),
            Children =
            {
                new StackPanel
                {
                    VerticalAlignment = VerticalAlignment.Center,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Children = { _name, _detail, _counter },
                },
                new Viewbox
                {
                    MaxWidth = 148,
                    StretchDirection = StretchDirection.DownOnly,
                    VerticalAlignment = VerticalAlignment.Bottom,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Margin = new Thickness(0, 0, 0, 34),
                    Child = _tabs,
                },
            },
        });

        IsVisibleChanged += (_, _) =>
        {
            if (!IsVisible)
                OnHidden();
        };
    }

    public void CreateHandle() => new WindowInteropHelper(this).EnsureHandle();

    /// <summary>Opens once, cloaked, then hides, so first-time work (GPU capture setup, JIT, first layout) is done before the first real open.</summary>
    public void WarmUp()
    {
        if (IsVisible)
            return;

        _backdrop.Warm();
        _warmingUp = true;
        try
        {
            var now = Stopwatch.GetTimestamp();
            ShowOnCursorMonitor(now, now);
        }
        catch (Exception)
        {
            _warmingUp = false;
            throw;
        }
    }

    /// <summary>Opens the GPU capture again after <see cref="Sleep"/>. It takes about 40 ms, so it runs before the Wheel is due to show.</summary>
    public void Wake()
    {
        // Starts the wait over, for an Alt+Tab that never shows the Wheel.
        _sleepTimer.Stop();
        _sleepTimer.Start();
        if (!_asleep)
            return;

        _asleep = false;
        try
        {
            _backdrop.Warm();
        }
        catch (SharpGenException)
        {
            // The Backdrop falls back to the slower GDI capture.
        }
    }

    /// <summary>Gives the memory back to Windows while the Wheel is closed.</summary>
    void Sleep()
    {
        _sleepTimer.Stop();
        if (IsVisible || _asleep)
            return;

        _asleep = true;
        PlainBackdrop.Source = DimmedBackdrop.Source = null;
        _backdrop.Release();

        // WPF lets go of the images only in its next pass.
        Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, TrimMemory);
    }

    void TrimMemory()
    {
        if (!_asleep)
            return;

        GCSettings.LargeObjectHeapCompactionMode = GCLargeObjectHeapCompactionMode.CompactOnce;
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        NativeMethods.SetProcessWorkingSetSize(NativeMethods.CurrentProcess, -1, -1);
    }

    public void Render(WheelState state)
    {
        if (!state.IsShown)
            return;

        if (!ReferenceEquals(_renderedPages, state.Pages) || _renderedPage != state.PageIndex)
        {
            Rebuild(state.Pages[state.PageIndex]);
            RebuildTabs(state.Pages, state.PageIndex);
            _renderedPages = state.Pages;
            _renderedPage = state.PageIndex;
        }

        ShowHubText(state);
        RenderStrip(state);
        if (state.Selection == _selection)
            return;

        var now = _clock.Elapsed;
        if (state.Selection >= 0 && _selection < 0)
        {
            _sweep = new Sweep(state.Selection * SlotAngle, state.Selection * SlotAngle, now);
        }
        else if (state.Selection >= 0)
        {
            _sweep = Sweep.Toward(_sweep.At(now), state.Selection, WheelSession.SlotCount, now);
            _sweepFrames.Start("sweep", now + Sweep.Duration);
        }

        _deselected = _selection;
        _selection = state.Selection;
        _wedge.Visibility = _selection >= 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    void ShowHubText(WheelState state)
    {
        _name.Text = state.HubName;
        _detail.Text = state.HubDetail;
        _detail.Visibility = _detail.Text.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
        _counter.Text = state.WindowCounter;
        _counter.Visibility = _counter.Text.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
    }

    /// <summary>Captures the Backdrop and shows the Wheel on the monitor under the cursor.</summary>
    /// <param name="dueAt">The <see cref="Stopwatch"/> timestamp at which the Wheel was due to show.</param>
    /// <param name="dispatchedAt">The <see cref="Stopwatch"/> timestamp of the event that asked the Wheel to show.</param>
    public void ShowOnCursorMonitor(long dueAt, long dispatchedAt)
    {
        var builtAt = Stopwatch.GetTimestamp();
        if (IsVisible && !_warmingUp)
            return;

        _warmingUp &= !IsVisible;

        var hwnd = new WindowInteropHelper(this).Handle;
        NativeMethods.GetCursorPos(out var cursor);
        var monitor = NativeMethods.MonitorFromPoint(cursor, NativeMethods.MonitorDefaultToNearest);
        var info = new MonitorInfo { Size = System.Runtime.InteropServices.Marshal.SizeOf<MonitorInfo>() };
        if (!NativeMethods.GetMonitorInfo(monitor, ref info))
            return;

        var bounds = info.Monitor;
        Wake();
        _backdrop.Capture(monitor, bounds);
        PlainBackdrop.Source = _backdrop.Plain;
        DimmedBackdrop.Source = _backdrop.Dimmed;

        _openSteps = new OpenSteps(dueAt, dispatchedAt, builtAt, Stopwatch.GetTimestamp(), bounds);
        _openedAt = _clock.Elapsed;
        _firstFrameRendered = false;
        if (!_warmingUp)
            _openFrames.Start("open", _openedAt + OpenDuration);
        Animate(_openedAt);
        SetCloaked(hwnd, true);

        var (x, y, cx, cy) = (bounds.Left, bounds.Top, bounds.Right - bounds.Left, bounds.Bottom - bounds.Top);
        NativeMethods.SetWindowPos(hwnd, NativeMethods.HwndTopmost, x, y, cx, cy, NativeMethods.SwpNoActivate);
        Show();
        NativeMethods.SetWindowPos(
            hwnd, NativeMethods.HwndTopmost, x, y, cx, cy, NativeMethods.SwpNoActivate | NativeMethods.SwpShowWindow);

        CompositionTarget.Rendering -= OnRendering;
        CompositionTarget.Rendering += OnRendering;
        if (_warmingUp)
            return;

        _scale = NativeMethods.GetDpiForMonitor(monitor, NativeMethods.MdtEffectiveDpi, out var dpi, out _) == 0
            ? dpi / 96.0
            : 1.0;
        _pointerBeforeOpen = cursor;
        _hub = new NativePoint { X = x + cx / 2, Y = y + cy / 2 };
        NativeMethods.SetCursorPos(_hub.X, _hub.Y);
        _reach = new PointerReach(
            (_hub.X - bounds.Left) / _scale,
            (_hub.Y - bounds.Top) / _scale,
            (bounds.Right - _hub.X) / _scale,
            (bounds.Bottom - _hub.Y) / _scale);
        (_pointer, _movedX, _movedY) = (default, 0, 0);
        _mouseHook.Start();
    }

    /// <summary>Hides the Wheel and puts the pointer back where it was before the Wheel opened.</summary>
    public void Dismiss()
    {
        if (!IsVisible)
            return;

        Hide();
        NativeMethods.SetCursorPos(_pointerBeforeOpen.X, _pointerBeforeOpen.Y);

        // Windows applies the move a moment later and drops it if an elevated App takes the foreground first.
        Thread.Sleep(15);
    }

    public void MovePointer(PointerOffset offset) => _pointer = offset;

    void OnRendering(object? sender, EventArgs e)
    {
        var now = _clock.Elapsed;
        Animate(now);
        var renderingTime = ((RenderingEventArgs)e).RenderingTime;
        if (_openFrames.Add(renderingTime, now) is { } openFrames)
            PerfLog.Write(openFrames);
        if (_sweepFrames.Add(renderingTime, now) is { } sweepFrames)
            PerfLog.Write(sweepFrames);

        if (_cloaked && _firstFrameRendered && _warmingUp)
        {
            _warmingUp = false;
            Hide();
            return;
        }

        if (_cloaked && _firstFrameRendered)
        {
            SetCloaked(new WindowInteropHelper(this).Handle, false);
            // Opened cloaked, the Wheel was never hit-tested, so the cursor still has the shape the App below set.
            _mouseHook.Nudge(_hub);
            PerfLog.Write(_openSteps.Summary(Stopwatch.GetTimestamp()));
        }

        if (!_firstFrameRendered)
            _openSteps.FirstRenderAt = Stopwatch.GetTimestamp();
        _firstFrameRendered = true;
        if (_warmingUp || (_movedX, _movedY) == (0, 0))
            return;

        _pointer = new PointerOffset(_pointer.X + _movedX / _scale, _pointer.Y + _movedY / _scale);
        (_movedX, _movedY) = (0, 0);
        PointerMoved?.Invoke(_pointer, _reach);
    }

    void OnMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        e.Handled = true;
        Clicked?.Invoke();
    }

    void OnMouseRightButtonUp(object sender, MouseButtonEventArgs e)
    {
        e.Handled = true;
        RightClicked?.Invoke();
    }

    void Animate(TimeSpan now)
    {
        var open = now - _openedAt;
        var scale = ClosedScale + (1 - ClosedScale) * OpenCurve.Ease(open.DividedBy(OpenDuration));
        WheelScale.ScaleX = WheelScale.ScaleY = scale;
        Wheel.Opacity = EaseOut.Ease(open.DividedBy(FadeDuration));
        DimmedBackdrop.Opacity = EaseOut.Ease(open.DividedBy(OpenDuration));
        _wedgeTurn.Angle = _sweep.At(now);
        var grow = (SelectedIconScale - 1) * Compat.Clamp((now - _sweep.Start).DividedBy(Sweep.Duration), 0, 1);
        for (var i = 0; i < _iconScales.Count; i++)
        {
            _iconScales[i].ScaleX = _iconScales[i].ScaleY =
                i == _selection ? 1 + grow : i == _deselected ? SelectedIconScale - grow : 1;
        }

        _keepAlive.Opacity = _keepAlive.Opacity > .015 ? .01 : .02;
    }

    protected override void OnClosed(EventArgs e)
    {
        _backdrop.Release();
        base.OnClosed(e);
    }

    void OnHidden()
    {
        _mouseHook.Stop();
        CompositionTarget.Rendering -= OnRendering;
        _openFrames.Stop();
        _sweepFrames.Stop();
        _sleepTimer.Stop();
        _sleepTimer.Start();
        _selection = _deselected = -1;
        _renderedStrip = null;
        _stripIcon = null;
        _stripLayer.Children.Clear();
        _wedge.Visibility = Visibility.Collapsed;
    }

    void SetCloaked(nint hwnd, bool cloaked)
    {
        _ = NativeMethods.DwmSetWindowAttribute(hwnd, NativeMethods.DwmaCloak, cloaked ? 1 : 0, sizeof(int));
        _cloaked = cloaked;
    }

    void OnSourceInitialized(object? sender, EventArgs e)
    {
        var hwnd = new WindowInteropHelper(this).Handle;
        var style = NativeMethods.GetWindowLongPtr(hwnd, NativeMethods.GwlExStyle);
        NativeMethods.SetWindowLongPtr(
            hwnd, NativeMethods.GwlExStyle, style | NativeMethods.WsExNoActivate | NativeMethods.WsExToolWindow);
    }

    void Rebuild(WheelPage page)
    {
        var slots = page.Slots;
        _slotLayer.Children.Clear();
        _iconScales.Clear();
        for (var i = 0; i < WheelSession.SlotCount; i++)
        {
            var center = At(IconRadius, i * SlotAngle);
            // Every Slot on the Pinned Page is a Pin, so only the Apps Pages mark them.
            var icon = i < slots.Count
                ? AppIcon(slots[i], slots[i].IsPinned && page.Kind == PageKind.Apps)
                : EmptyIcon();
            var scale = new ScaleTransform();
            _iconScales.Add(scale);
            icon.RenderTransform = scale;
            icon.RenderTransformOrigin = new Point(.5, .5);
            Canvas.SetLeft(icon, center.X - IconSize / 2);
            Canvas.SetTop(icon, center.Y - 8 - IconSize / 2);
            _slotLayer.Children.Add(icon);

            var label = new TextBlock
            {
                Width = 60,
                FontSize = 10,
                TextAlignment = TextAlignment.Center,
                Foreground = Muted,
                Inlines =
                {
                    new Run($"{i + 1}") { FontWeight = FontWeights.Bold, Foreground = Brushes.White },
                    new Run($"/{WheelSession.SlotCount}"),
                },
            };
            Canvas.SetLeft(label, center.X - 30);
            Canvas.SetTop(label, center.Y + 16);
            _slotLayer.Children.Add(label);
        }
    }

    void RebuildTabs(IReadOnlyList<WheelPage> pages, int current)
    {
        _tabs.Children.Clear();
        for (var i = 0; i < pages.Count; i++)
            _tabs.Children.Add(PageTab(pages[i].Label, i == current));
    }

    static TextBlock PageTab(string label, bool current) =>
        new()
        {
            Text = label.ToUpperInvariant(),
            FontSize = 9.5,
            FontWeight = FontWeights.SemiBold,
            Foreground = current ? Brushes.White : Faint,
            Background = Brushes.Transparent,
            Padding = new Thickness(6, 4, 6, 4),
        };

    static FrameworkElement AppIcon(AppSlot slot, bool pinMark)
    {
        var icon = new Canvas { Width = IconSize, Height = IconSize };
        var image = new Image
        {
            Width = IconSize,
            Height = IconSize,
            Opacity = slot.CantLaunch ? CantLaunchOpacity : 1,
        };
        AppIcons.Show(slot, image);
        icon.Children.Add(image);
        if (pinMark)
        {
            var mark = new Ellipse
            {
                Width = PinMarkSize,
                Height = PinMarkSize,
                Fill = PinBlue,
                Stroke = PinEdge,
                StrokeThickness = 1.5,
            };
            Canvas.SetLeft(mark, IconSize - PinMarkSize * .7);
            Canvas.SetTop(mark, -PinMarkSize * .3);
            icon.Children.Add(mark);
        }

        return icon;
    }

    static Rectangle EmptyIcon() => new()
    {
        Width = IconSize,
        Height = IconSize,
        RadiusX = IconSize * .26,
        RadiusY = IconSize * .26,
        Stroke = Solid(0x26, 0xFF, 0xFF, 0xFF),
    };

    /// <summary>A line of hub text, narrow enough to stay inside the hub circle near its middle.</summary>
    static TextBlock HubText(double size, FontWeight weight, Brush foreground) => new()
    {
        Width = 156,
        FontSize = size,
        FontWeight = weight,
        Foreground = foreground,
        TextAlignment = TextAlignment.Center,
        TextTrimming = TextTrimming.CharacterEllipsis,
    };

    /// <summary>The point at <paramref name="radius"/> from the Wheel's center, <paramref name="degrees"/> clockwise from the top.</summary>
    static Point At(double radius, double degrees)
    {
        var a = (degrees - 90) * Math.PI / 180;
        return new Point(Center + radius * Math.Cos(a), Center + radius * Math.Sin(a));
    }

    /// <summary>A ring sector between two radii, from one angle clockwise to another.</summary>
    static Geometry Sector(double inner, double outer, double from, double to)
    {
        var large = to - from > 180;
        var figure = new PathFigure { StartPoint = At(outer, from), IsClosed = true };
        figure.Segments.Add(new ArcSegment(At(outer, to), new Size(outer, outer), 0, large, SweepDirection.Clockwise, true));
        figure.Segments.Add(new LineSegment(At(inner, to), true));
        figure.Segments.Add(
            new ArcSegment(At(inner, from), new Size(inner, inner), 0, large, SweepDirection.Counterclockwise, true));
        var geometry = new PathGeometry([figure]);
        geometry.Freeze();
        return geometry;
    }

    static SolidColorBrush Solid(byte a, byte r, byte g, byte b) => Frozen(new SolidColorBrush(Color.FromArgb(a, r, g, b)));

    static T Frozen<T>(T freezable)
        where T : Freezable
    {
        freezable.Freeze();
        return freezable;
    }
}
