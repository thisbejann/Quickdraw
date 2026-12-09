namespace Quickdraw.Core.Tests;

/// <summary>Alt+Tab pressed while a Shell overlay, such as Start, has focus.</summary>
public class ShellOverlayTests
{
    const string Start = @"C:\Windows\SystemApps\Microsoft.Windows.Search_cw5n1h2txyewy\SearchHost.exe";

    static int _next;

    /// <summary>The process that owns the foreground window, as the host reports it.</summary>
    string? _foreground;

    static WindowInfo Win(string appId) =>
        new(new WindowHandle(++_next), $"w{_next}", appId, appId, WindowTraits.Visible, false, false);

    WheelSession Session(params WindowInfo[] windows) => new(() => windows, _ => true, foregroundProcess: () => _foreground);

    static WheelEvent Fwd => new WheelEvent.Tab(false);

    static IReadOnlyList<WheelEffect> ReachShowDelay(WheelSession s) => s.Handle(new WheelEvent.Tick(WheelSession.ShowDelay));

    [Theory]
    [InlineData(@"C:\Windows\SystemApps\Microsoft.Windows.StartMenuExperienceHost_cw5n1h2txyewy\StartMenuExperienceHost.exe")]
    [InlineData(Start)]
    [InlineData(@"C:\Windows\SystemApps\ShellExperienceHost_cw5n1h2txyewy\ShellExperienceHost.exe")]
    [InlineData(@"C:\Windows\SystemApps\MicrosoftWindows.Client.Core_cw5n1h2txyewy\ShellHost.exe")]
    [InlineData(@"C:\Windows\SystemApps\Microsoft.Windows.Search_cw5n1h2txyewy\SearchApp.exe")]
    [InlineData(@"C:\Windows\SystemApps\Microsoft.Windows.Cortana_cw5n1h2txyewy\SearchUI.exe")]
    [InlineData("searchhost")]
    [InlineData("SEARCHHOST.EXE")]
    public void Handle_TabOverShellOverlay_ClosesIt(string process)
    {
        _foreground = process;
        var s = Session(Win("a"), Win("b"));

        var effects = s.Handle(Fwd);

        Assert.Equal([new WheelEffect.CloseShellOverlay()], effects);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(@"C:\Program Files\App\app.exe")]
    [InlineData(@"C:\Program Files\WindowsApps\MicrosoftWindows.Client.WebExperience_cw5n1h2txyewy\Dashboard\WidgetBoard.exe")]
    [InlineData(@"C:\Tools\NotSearchHost.exe")]
    public void Handle_TabOverOtherWindow_ClosesNothing(string? process)
    {
        _foreground = process;
        var s = Session(Win("a"), Win("b"));

        var effects = s.Handle(Fwd);

        Assert.Empty(effects);
    }

    [Fact]
    public void Handle_ShowDelayAfterOverlayClosed_ShowsWheel()
    {
        _foreground = Start;
        var s = Session(Win("a"), Win("b"));
        s.Handle(Fwd);
        _foreground = @"C:\Program Files\App\a.exe";

        var effects = ReachShowDelay(s);

        Assert.Equal([new WheelEffect.Show()], effects);
        Assert.True(s.State.IsShown);
    }

    [Fact]
    public void Handle_ShowDelayWhileOverlayStillFocused_FallsBackToWindows()
    {
        _foreground = Start;
        var s = Session(Win("a"), Win("b"));
        s.Handle(Fwd);

        var effects = ReachShowDelay(s);

        Assert.Equal([new WheelEffect.FallBackToWindows()], effects);
        Assert.False(s.State.IsShown);
        Assert.False(s.IsWaitingToShow);
    }

    [Fact]
    public void Handle_AltUpAfterFallingBack_SwitchesNothing()
    {
        _foreground = Start;
        var s = Session(Win("a"), Win("b"));
        s.Handle(Fwd);
        ReachShowDelay(s);

        var effects = s.Handle(new WheelEvent.AltUp());

        Assert.Empty(effects);
    }

    [Fact]
    public void Handle_QuickTapOverOverlay_SwitchesToAppBeforeTheOneUnderIt()
    {
        var b = Win("b");
        _foreground = Start;
        var s = Session(Win("a"), b);
        s.Handle(Fwd);
        _foreground = null;

        var effects = s.Handle(new WheelEvent.AltUp());

        Assert.Contains(new WheelEffect.SwitchTo(b.Handle, false), effects);
    }

    [Fact]
    public void Handle_BackwardTabOverOverlay_SelectsLastSlot()
    {
        _foreground = Start;
        var s = Session(Win("a"), Win("b"), Win("c"));
        s.Handle(new WheelEvent.Tab(true));
        _foreground = null;

        ReachShowDelay(s);

        Assert.Equal(2, s.State.Selection);
    }

    [Fact]
    public void Handle_EscapeAfterClosingOverlay_SwitchesNothing()
    {
        _foreground = Start;
        var s = Session(Win("a"), Win("b"));
        s.Handle(Fwd);

        var effects = s.Handle(new WheelEvent.Escape());

        Assert.Empty(effects);
    }

    [Fact]
    public void Handle_LaterTabs_NeverCloseOverlayAgain()
    {
        _foreground = Start;
        var s = Session(Win("a"), Win("b"), Win("c"));
        s.Handle(Fwd);

        var waiting = s.Handle(Fwd);
        _foreground = null;
        ReachShowDelay(s);
        _foreground = Start;
        var open = s.Handle(Fwd);

        Assert.DoesNotContain(new WheelEffect.CloseShellOverlay(), waiting);
        Assert.DoesNotContain(new WheelEffect.CloseShellOverlay(), open);
    }
}
