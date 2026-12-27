using System.Diagnostics;
using System.Runtime;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using Quickdraw.Core;
using Brush = System.Windows.Media.Brush;
using Brushes = System.Windows.Media.Brushes;
using Color = System.Windows.Media.Color;
using Image = System.Windows.Controls.Image;
using Point = System.Windows.Point;
using Rectangle = System.Windows.Shapes.Rectangle;

namespace Quickdraw.App;

/// <summary>The Wheel's window: created once, then shown over a Backdrop of the cursor's monitor on every Alt+Tab.</summary>
sealed partial class WheelView : Window
{
    const double Center = 300;
    const double IconRadius = 176;
    const double IconSize = 43;
    const double SelectedIconScale = 1.1;
    const double CantLaunchOpacity = .35;
    const double PinMarkSize = 9;

    static readonly TimeSpan SleepDelay = TimeSpan.FromSeconds(2);

    static readonly Brush Faint = Solid(0xFF, 0x9A, 0x9F, 0xA6);
    static readonly Brush Muted = Solid(0xFF, 0xC3, 0xC7, 0xCD);
    static readonly Brush OtherPageTab = Solid(0xFF, 0x8A, 0x8F, 0x96);
    static readonly Brush RestingBlade = Solid(0x54, 0xDE, 0xE4, 0xE8);
    static readonly Brush EmptyBlade = Solid(0x24, 0xDE, 0xE4, 0xE8);
    static readonly Brush NearBlack = Solid(0xFF, 0x15, 0x16, 0x16);
    static readonly Brush SelectionEdge = Solid(0xFF, 0xBC, 0xBD, 0xBE);
    static readonly Brush PinMark = Solid(0xFF, 0xDE, 0xE1, 0xE4);

    readonly Backdrop _backdrop = new();
    readonly Stopwatch _clock = Stopwatch.StartNew();
    readonly Blade[] _blades = [.. Enumerable.Range(0, WheelSession.SlotCount).Select(slot => new Blade(slot * BladeShape.SlotAngle))];
    readonly Canvas _slotLayer = new();

    /// <summary>Everything on the blades and in the Hub, which fades in as one once the shutter is nearly open.</summary>
    readonly Canvas _contents = new();
    readonly StackPanel _tabs = new() { Orientation = Orientation.Horizontal };
    readonly DispatcherTimer _sleepTimer = new() { Interval = SleepDelay };
    readonly FrameLog _openFrames = new();
    readonly FrameLog _fadeFrames = new();
    readonly MouseHook _mouseHook;
    readonly Func<bool> _darkenScreen;

    /// <summary>Changed every frame so WPF and the GPU keep presenting while the Wheel is open; idle, the first frames of a fade come a vsync late.</summary>
    readonly Rectangle _keepAlive = new() { Width = 1, Height = 1, Fill = Brushes.Black, Opacity = .01 };

    IReadOnlyList<WheelPage>? _renderedPages;
    int _renderedPage;
    int _selection = -1;

    /// <summary>When the Wheel was uncloaked, which is when its opening starts.</summary>
    TimeSpan _openedAt;

    /// <summary>Windows' animation effects setting, as of the last open.</summary>
    bool _animate;

    BladeShape _drawnShape;
    OpenSteps _openSteps;
    bool _cloaked;
    bool _asleep;
    bool _firstFrameRendered;

    NativePoint _hub;

    /// <summary>Mouse movement in physical pixels since the last frame.</summary>
    int _movedX, _movedY;
    NativePoint _pointerBeforeOpen;
    double _scale = 1;

    /// <summary>True while the Wheel opens once, cloaked, at startup, so the first real open is not slowed by first-time work.</summary>
    bool _warmingUp;

    /// <summary>Raised every frame while shown.</summary>
    public event Action<PointerOffset>? PointerMoved;

    public event Action? Clicked;

    public event Action? RightClicked;

    /// <summary>The mouse wheel turned: true when it turned up, toward the selected App's newer Windows.</summary>
    public event Action<bool>? Scrolled;

    /// <param name="darkenScreen">Whether the dimmed Backdrop covers the whole screen. Read on every open.</param>
    public WheelView(Func<bool> darkenScreen)
    {
        _darkenScreen = darkenScreen;
        _mouseHook = new MouseHook(
            up => Dispatcher.BeginInvoke(DispatcherPriority.Send, () => Scrolled?.Invoke(up)),
            (dx, dy) => (_movedX, _movedY) = (_movedX + dx, _movedY + dy));
        _sleepTimer.Tick += (_, _) => Sleep();
        InitializeComponent();
        _plates.Children.Add(_stripPlate);
        LayoutUpdated += (_, _) => AlignPlates();
        Wheel.SetValue(TextElement.FontFamilyProperty, TextFont);
        Wheel.SetValue(TextElement.FontWeightProperty, FontWeights.Medium);

        foreach (var blade in _blades)
        {
            Wheel.Children.Add(blade.Resting);
            Wheel.Children.Add(blade.Selected);
        }

        Wheel.Children.Add(_keepAlive);
        Wheel.Children.Add(_contents);

        _contents.Children.Add(_slotLayer);
        _contents.Children.Add(_stripLayer);
        _contents.Children.Add(_name);
        _contents.Children.Add(_nameSecond);
        _contents.Children.Add(_hubLine);
        _contents.Children.Add(new Grid
        {
            Width = BladeShape.RestingInnerRadius * 2,
            Height = BladeShape.RestingInnerRadius * 2,
            Margin = new Thickness(Center - BladeShape.RestingInnerRadius),
            Children =
            {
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

        _backdrop.WarmNow();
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

    /// <summary>Opens the GPU capture again after <see cref="Sleep"/>. It takes about 40 ms, so it starts before the Wheel is due to show, in the background so that no key waits for it.</summary>
    public void Wake()
    {
        // Starts the wait over, for an Alt+Tab that never shows the Wheel.
        _sleepTimer.Stop();
        _sleepTimer.Start();
        if (!_asleep)
            return;

        _asleep = false;
        _backdrop.BeginWarm();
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
        var nothingSelected = _selection < 0;
        _selection = state.Selection;
        for (var i = 0; i < _blades.Length; i++)
            _blades[i].Fade = nothingSelected ? Fade.Settled(i == _selection) : _blades[i].Fade.Toward(i == _selection, now);
        if (!nothingSelected)
            _fadeFrames.Start("fade", now + Fade.Duration);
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
        if (!CursorMonitor.TryGet(out var cursor, out var monitor, out var info))
            return;

        var bounds = info.Monitor;
        Wake();
        _backdrop.Capture(monitor, bounds);
        PlainBackdrop.Source = _backdrop.Plain;
        DimmedBackdrop.Source = _backdrop.Dimmed;
        DimmedBackdrop.Clip = _darkenScreen() ? null : _plates;

        _openSteps = new OpenSteps(dueAt, dispatchedAt, builtAt, Stopwatch.GetTimestamp(), bounds);
        _animate = NativeMethods.AnimationEffectsOn();
        _firstFrameRendered = false;
        SetCloaked(hwnd, true);
        Animate(_clock.Elapsed);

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
        (_movedX, _movedY) = (0, 0);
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

    void OnRendering(object? sender, EventArgs e)
    {
        var now = _clock.Elapsed;
        Animate(now);
        if (_cloaked && _firstFrameRendered && _warmingUp)
        {
            _warmingUp = false;
            Hide();
            return;
        }

        if (_cloaked && _firstFrameRendered)
        {
            SetCloaked(new WindowInteropHelper(this).Handle, false);
            _openedAt = now;
            _openFrames.Start("open", now + Shutter.Duration);
            // Opened cloaked, the Wheel was never hit-tested, so the cursor still has the shape the App below set.
            _mouseHook.Nudge(_hub);
            PerfLog.Write(_openSteps.Summary(Stopwatch.GetTimestamp()));
        }

        if (!_firstFrameRendered)
            _openSteps.FirstRenderAt = Stopwatch.GetTimestamp();
        _firstFrameRendered = true;

        // After the uncloak, so the open's frame times include the last closed frame.
        var renderingTime = ((RenderingEventArgs)e).RenderingTime;
        if (_openFrames.Add(renderingTime, now) is { } openFrames)
            PerfLog.Write(openFrames);
        if (_fadeFrames.Add(renderingTime, now) is { } fadeFrames)
            PerfLog.Write(fadeFrames);

        ShowThumbnailsWhenOpen(now);
        if (_warmingUp || (_movedX, _movedY) == (0, 0))
            return;

        var movement = new PointerOffset(_movedX / _scale, _movedY / _scale);
        (_movedX, _movedY) = (0, 0);
        PointerMoved?.Invoke(movement);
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

    /// <summary>
    /// How far into its opening the Wheel is. Cloaked, it hasn't started. With animation effects off it is already open,
    /// and so is the warm-up, which nobody sees and which has to draw everything once.
    /// </summary>
    TimeSpan SinceOpened(TimeSpan now) =>
        _warmingUp || !_animate ? Shutter.Duration
        : _cloaked ? TimeSpan.Zero
        : now - _openedAt;

    void Animate(TimeSpan now)
    {
        var shutter = Shutter.At(SinceOpened(now));
        ShapeBlades(shutter.Blade);
        _contents.Opacity = shutter.Contents;
        DimmedBackdrop.Opacity = shutter.Backdrop;
        foreach (var blade in _blades)
            blade.Draw(now);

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
        _fadeFrames.Stop();
        _sleepTimer.Stop();
        _sleepTimer.Start();
        _selection = -1;
        foreach (var blade in _blades)
            blade.Fade = Fade.Settled(false);
        ClearStrip();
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
        for (var i = 0; i < _blades.Length; i++)
        {
            var blade = _blades[i];
            blade.Resting.Fill = i < slots.Count ? RestingBlade : EmptyBlade;
            if (i >= slots.Count)
                continue;

            // Every Slot on the Pinned Page is a Pin, so only the Apps Pages mark them.
            var icon = AppIcon(slots[i], slots[i].IsPinned && page.Kind == PageKind.Apps);
            icon.RenderTransform = blade.IconScale;
            icon.RenderTransformOrigin = new Point(.5, .5);
            var center = At(IconRadius, i * BladeShape.SlotAngle);
            Canvas.SetLeft(icon, center.X - IconSize / 2);
            Canvas.SetTop(icon, center.Y - IconSize / 2);
            _slotLayer.Children.Add(icon);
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
            Foreground = current ? Muted : OtherPageTab,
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
                Fill = PinMark,
                Stroke = NearBlack,
                StrokeThickness = 1.5,
            };
            Canvas.SetLeft(mark, IconSize - PinMarkSize * .7);
            Canvas.SetTop(mark, -PinMarkSize * .3);
            icon.Children.Add(mark);
        }

        return icon;
    }

    /// <summary>The point at <paramref name="radius"/> from the Wheel's center, <paramref name="degrees"/> clockwise from the top.</summary>
    static Point At(double radius, double degrees)
    {
        var a = (degrees - 90) * Math.PI / 180;
        return new Point(Center + radius * Math.Cos(a), Center + radius * Math.Sin(a));
    }

    static SolidColorBrush Solid(byte a, byte r, byte g, byte b) => Frozen(new SolidColorBrush(Color.FromArgb(a, r, g, b)));

    static T Frozen<T>(T freezable)
        where T : Freezable
    {
        freezable.Freeze();
        return freezable;
    }
}
