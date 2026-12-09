using System.Runtime.InteropServices;

namespace Quickdraw.App;

/// <summary>Sends keyboard input tagged with a marker, so <see cref="KeyHook"/> ignores it.</summary>
static class InputInjector
{
    public const nuint Marker = 0x47544154;

    /// <summary>Sends an unassigned key, so the next Alt release doesn't open the focused app's menu bar.</summary>
    public static void SuppressAltMenu() => Send(Down(NativeMethods.VkUnassigned), Up(NativeMethods.VkUnassigned));

    public static void AltUp(int vk) => Send(Up(vk));

    public static void Tab() => Send(Down(NativeMethods.VkTab), Up(NativeMethods.VkTab));

    /// <summary>Sends Esc to the focused Shell overlay. Alt is lifted around it, since Alt+Esc leaves the overlay open.</summary>
    public static void CloseShellOverlay()
    {
        var alt = (NativeMethods.GetAsyncKeyState(NativeMethods.VkRMenu) & 0x8000) != 0
            ? NativeMethods.VkRMenu
            : NativeMethods.VkLMenu;
        Send(
            Down(NativeMethods.VkUnassigned),
            Up(NativeMethods.VkUnassigned),
            Up(alt),
            Down(NativeMethods.VkEscape),
            Up(NativeMethods.VkEscape),
            Down(alt));
    }

    static NativeInput Down(int vk) => Key(vk, 0);

    static NativeInput Up(int vk) => Key(vk, NativeMethods.KeyEventFKeyUp);

    static NativeInput Key(int vk, uint flags) => new()
    {
        Type = NativeMethods.InputKeyboard,
        Union = new InputUnion
        {
            Keyboard = new KeyboardInput { Vk = (ushort)vk, Flags = flags, ExtraInfo = Marker },
        },
    };

    static void Send(params NativeInput[] inputs) =>
        _ = NativeMethods.SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<NativeInput>());
}
