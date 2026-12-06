using System.IO;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Quickdraw.Core;
using Image = System.Windows.Controls.Image;

namespace Quickdraw.App;

/// <summary>Finds an icon for an App's Slot.</summary>
static class AppIcons
{
    const int ShellIconPixels = 96;

    static readonly Guid ImageFactoryId = new("BCC18B79-BA16-442F-80C4-8A59C30C463B");
    static readonly Dictionary<string, Task<ImageSource?>> ShellIcons = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Shows the App's icon in <paramref name="image"/>, a moment later when it has to come from the shell.</summary>
    public static async void Show(AppSlot slot, Image image)
    {
        try
        {
            var icon = slot.Windows.Count > 0 ? FromWindow(slot.Windows[0].Handle.Value) : 0;
            image.Source = icon != 0
                ? Convert(icon)
                : await FromShell(slot.AppId) ?? Convert(NativeMethods.LoadIcon(0, NativeMethods.IdiApplication));
        }
        catch (Exception)
        {
            image.Source = null;
        }
    }

    static nint FromWindow(nint window)
    {
        NativeMethods.SendMessageTimeout(
            window, NativeMethods.WmGetIcon, NativeMethods.IconBig, 0, NativeMethods.SmtoAbortIfHung, 100, out var icon);
        return icon != 0 ? icon : NativeMethods.GetClassLongPtr(window, NativeMethods.GclpHIcon);
    }

    /// <summary>The icon the shell shows for an executable path or an AUMID, or null when it has none.</summary>
    static Task<ImageSource?> FromShell(string appId)
    {
        if (!ShellIcons.TryGetValue(appId, out var icon))
            ShellIcons[appId] = icon = StartLoad(appId);
        return icon;
    }

    static Task<ImageSource?> StartLoad(string appId)
    {
        // An unreachable drive can take seconds to answer, and the caller is the key hook's thread. The shell wants STA.
        var loaded = new TaskCompletionSource<ImageSource?>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                loaded.SetResult(LoadFromShell(appId));
            }
            catch (Exception)
            {
                loaded.SetResult(null);
            }
        })
        { IsBackground = true };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        return loaded.Task;
    }

    static unsafe BitmapSource? LoadFromShell(string appId)
    {
        // A Pin's icon comes from the executable that choosing it would start.
        var name = Path.IsPathRooted(appId) ? AppLauncher.ExeToStart(appId) : @"shell:AppsFolder\" + appId;
        if (name is null)
            return null;

        var iid = ImageFactoryId;
        if (NativeMethods.SHCreateItemFromParsingName(name, 0, iid, out var factory) != 0 || factory == 0)
            return null;

        nint bitmap = 0;
        try
        {
            var vtable = *(nint**)factory;
            var getImage = (delegate* unmanaged[Stdcall]<nint, NativeSize, int, nint*, int>)vtable[3];
            var size = new NativeSize { Width = ShellIconPixels, Height = ShellIconPixels };
            if (getImage(factory, size, NativeMethods.SiigbfIconOnly, &bitmap) != 0 || bitmap == 0)
                return null;

            return FromBitmap(bitmap);
        }
        finally
        {
            if (bitmap != 0)
                NativeMethods.DeleteObject(bitmap);
            var release = (delegate* unmanaged[Stdcall]<nint, uint>)(*(nint**)factory)[2];
            release(factory);
        }
    }

    /// <summary>Copies a 32-bit bitmap with its premultiplied alpha, which WPF's own HBITMAP conversion drops.</summary>
    static unsafe BitmapSource? FromBitmap(nint bitmap)
    {
        BitmapObject description;
        if (NativeMethods.GetObject(bitmap, sizeof(BitmapObject), &description) == 0)
            return null;

        var (width, height) = (description.Width, Math.Abs(description.Height));
        var stride = width * 4;
        var pixels = new byte[stride * height];

        // A negative height asks for the rows top-down.
        var header = new BitmapInfoHeader
        {
            Size = sizeof(BitmapInfoHeader),
            Width = width,
            Height = -height,
            Planes = 1,
            BitCount = 32,
        };
        var dc = NativeMethods.GetDC(0);
        try
        {
            fixed (byte* target = pixels)
            {
                if (NativeMethods.GetDIBits(dc, bitmap, 0, (uint)height, target, &header, 0) == 0)
                    return null;
            }
        }
        finally
        {
            _ = NativeMethods.ReleaseDC(0, dc);
        }

        var source = BitmapSource.Create(width, height, 96, 96, PixelFormats.Pbgra32, null, pixels, stride);
        source.Freeze();
        return source;
    }

    static BitmapSource Convert(nint icon)
    {
        var source = Imaging.CreateBitmapSourceFromHIcon(icon, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
        source.Freeze();
        return source;
    }
}
