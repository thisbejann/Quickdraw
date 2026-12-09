using System.Runtime.InteropServices;
using System.Windows.Threading;

namespace Quickdraw.App;

/// <summary>Low-level keyboard hook that claims Alt+Tab, Esc, the arrows and Q/E while the Wheel is up, and the Alt release that ends them.</summary>
sealed class KeyHook : IDisposable
{
    readonly Dispatcher _dispatcher;
    readonly Action<bool> _onTab;
    readonly Action _onEscape;
    /// <summary>True for ↑, false for ↓.</summary>
    readonly Action<bool> _onCycleWindow;
    /// <summary>True for Q or ←, false for E or →.</summary>
    readonly Action<bool> _onStepPage;
    readonly Action<int> _onAltReleased;
    readonly HookProc _proc;
    nint _hook;
    bool _swallowedDuringAlt;
    bool _wheelActive;
    /// <summary>The Wheel fell back to Windows for this Alt+Tab, so Tab goes there until Alt is released.</summary>
    bool _windowsHasTab;
    bool _tabDownSwallowed;
    bool _escDownSwallowed;
    readonly HashSet<int> _wheelKeysDownSwallowed = [];

    /// <summary>While false, Alt+Tab goes to Windows. A Wheel that is already up still gets its keys.</summary>
    public bool Enabled { get; set; } = true;

    KeyHook(
        Action<bool> onTab, Action onEscape, Action<bool> onCycleWindow, Action<bool> onStepPage, Action<int> onAltReleased)
    {
        _dispatcher = Dispatcher.CurrentDispatcher;
        _onTab = onTab;
        _onEscape = onEscape;
        _onCycleWindow = onCycleWindow;
        _onStepPage = onStepPage;
        _onAltReleased = onAltReleased;
        _proc = Callback;
    }

    public static KeyHook? TryInstall(
        Action<bool> onTab, Action onEscape, Action<bool> onCycleWindow, Action<bool> onStepPage, Action<int> onAltReleased)
    {
        var hook = new KeyHook(onTab, onEscape, onCycleWindow, onStepPage, onAltReleased);
        hook._hook = NativeMethods.SetWindowsHookEx(
            NativeMethods.WhKeyboardLl, hook._proc, NativeMethods.GetModuleHandle(null), 0);
        if (hook._hook != 0)
            return hook;

        hook.Dispose();
        return null;
    }

    /// <summary>Gives the Wheel's keys back to the focused App when the Wheel closes before Alt is released.</summary>
    public void OnWheelClosed() => _wheelActive = false;

    /// <summary>Lets Tab through to Windows' own Alt+Tab until Alt is released.</summary>
    public void OnFellBackToWindows() => _windowsHasTab = true;

    public void Dispose()
    {
        if (_hook == 0)
            return;

        NativeMethods.UnhookWindowsHookEx(_hook);
        _hook = 0;
    }

    nint Callback(int code, nint wParam, nint lParam)
    {
        try
        {
            if (code == NativeMethods.HcAction && Classify(Marshal.PtrToStructure<KeyboardHookData>(lParam)))
                return 1;
        }
        catch (Exception)
        {
        }

        return NativeMethods.CallNextHookEx(_hook, code, wParam, lParam);
    }

    bool Classify(KeyboardHookData key)
    {
        if (key.ExtraInfo == InputInjector.Marker)
            return false;

        var isUp = (key.Flags & NativeMethods.LlkhfUp) != 0;
        var altDown = (key.Flags & NativeMethods.LlkhfAltDown) != 0;

        switch ((int)key.VkCode)
        {
            case NativeMethods.VkTab when !isUp && altDown && (Enabled || _wheelActive) && !_windowsHasTab && !IsHeld(NativeMethods.VkControl):
                _swallowedDuringAlt = true;
                _wheelActive = true;
                _tabDownSwallowed = true;
                var backward = IsHeld(NativeMethods.VkShift);
                Post(() => _onTab(backward));
                return true;

            case NativeMethods.VkTab when isUp && _tabDownSwallowed:
                _tabDownSwallowed = false;
                return true;

            case NativeMethods.VkEscape when !isUp && _wheelActive:
                _wheelActive = false;
                _escDownSwallowed = true;
                Post(_onEscape);
                return true;

            case NativeMethods.VkEscape when isUp && _escDownSwallowed:
                _escDownSwallowed = false;
                return true;

            case NativeMethods.VkUp or NativeMethods.VkDown when !isUp && _wheelActive:
                _wheelKeysDownSwallowed.Add((int)key.VkCode);
                var newer = key.VkCode == NativeMethods.VkUp;
                Post(() => _onCycleWindow(newer));
                return true;

            case NativeMethods.VkQ or NativeMethods.VkLeft or NativeMethods.VkE or NativeMethods.VkRight
                when !isUp && _wheelActive:
                var previous = key.VkCode is NativeMethods.VkQ or NativeMethods.VkLeft;

                // A held key repeats, which would race through the Pages.
                if (_wheelKeysDownSwallowed.Add((int)key.VkCode))
                    Post(() => _onStepPage(previous));
                return true;

            case var vkCode when isUp && _wheelKeysDownSwallowed.Remove(vkCode):
                return true;

            case NativeMethods.VkLMenu or NativeMethods.VkRMenu or NativeMethods.VkMenu
                when isUp && _swallowedDuringAlt:
                _swallowedDuringAlt = false;
                _windowsHasTab = false;
                _wheelActive = false;
                var vk = (int)key.VkCode;
                Post(() => _onAltReleased(vk));
                return true;

            default:
                return false;
        }
    }

    static bool IsHeld(int vk) => (NativeMethods.GetAsyncKeyState(vk) & 0x8000) != 0;

    void Post(Action action) => _dispatcher.BeginInvoke(DispatcherPriority.Send, action);
}
