using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Quickdraw.App;

/// <summary>Captures a monitor for the Backdrop: the plain capture, and a small gray, blurred and dimmed copy.</summary>
sealed class Backdrop
{
    const int Shrink = 8;
    const int BlurPasses = 3;

    /// <summary>Dark enough that a white desktop still leaves the blades, icons and white text readable.</summary>
    const float Brightness = .25f;

    readonly ScreenGrab _grab = new();
    WriteableBitmap? _plain;
    WriteableBitmap? _dimmed;
    float[] _gray = [];
    float[] _scratch = [];
    uint[] _small = [];

    public ImageSource? Plain => _plain;

    public ImageSource? Dimmed => _dimmed;

    /// <summary>Starts opening the GPU capture of every monitor in the background. Until it is open, <see cref="Capture"/> uses GDI.</summary>
    public void BeginWarm() => _grab.BeginOpen();

    /// <summary>Opens the GPU capture of every monitor before returning, which takes tens of milliseconds.</summary>
    public void WarmNow() => _grab.OpenNow();

    public void Capture(nint monitor, NativeRect bounds)
    {
        if (_grab.Grab(monitor) is { } pixels)
        {
            Load(pixels);
            return;
        }

        using var gdi = new GdiGrab(bounds);
        Load(gdi.Pixels);
    }

    /// <summary>Lets go of the GPU duplication and the images. Showing a Backdrop again opens them anew.</summary>
    public void Release()
    {
        _grab.Release();
        _plain = _dimmed = null;
        (_gray, _scratch, _small) = ([], [], []);
    }

    unsafe void Load(Pixels pixels)
    {
        var (width, height) = (pixels.Width, pixels.Height);
        var smallWidth = Math.Max(1, width / Shrink);
        var smallHeight = Math.Max(1, height / Shrink);
        _plain = Reuse(_plain, width, height);
        _dimmed = Reuse(_dimmed, smallWidth, smallHeight);
        if (_gray.Length != smallWidth * smallHeight)
            (_gray, _scratch, _small) = (new float[smallWidth * smallHeight], new float[smallWidth * smallHeight], new uint[smallWidth * smallHeight]);

        _plain.WritePixels(new Int32Rect(0, 0, width, height), pixels.Data, pixels.Pitch * height, pixels.Pitch);

        ShrinkToGray((byte*)pixels.Data, pixels.Pitch, smallWidth, smallHeight);
        for (var pass = 0; pass < BlurPasses; pass++)
        {
            BoxBlur(_gray, _scratch, smallWidth, smallHeight, 1, smallWidth);
            BoxBlur(_scratch, _gray, smallHeight, smallWidth, smallWidth, 1);
        }

        for (var i = 0; i < _small.Length; i++)
        {
            var v = (uint)(_gray[i] * Brightness);
            _small[i] = v | (v << 8) | (v << 16);
        }

        _dimmed.WritePixels(new Int32Rect(0, 0, smallWidth, smallHeight), _small, smallWidth * 4, 0);
    }

    /// <summary>Averages each <see cref="Shrink"/>-square block of the capture into one gray value.</summary>
    unsafe void ShrinkToGray(byte* data, int pitch, int smallWidth, int smallHeight)
    {
        Array.Clear(_gray, 0, _gray.Length);
        for (var y = 0; y < smallHeight * Shrink; y++)
        {
            var row = (uint*)(data + (long)y * pitch);
            var target = y / Shrink * smallWidth;
            for (var x = 0; x < smallWidth * Shrink; x++)
            {
                var p = row[x];
                _gray[target + x / Shrink] += .0722f * (p & 0xFF) + .7152f * ((p >> 8) & 0xFF) + .2126f * ((p >> 16) & 0xFF);
            }
        }

        const float BlockArea = Shrink * Shrink;
        for (var i = 0; i < _gray.Length; i++)
            _gray[i] /= BlockArea;
    }

    static WriteableBitmap Reuse(WriteableBitmap? bitmap, int width, int height) =>
        bitmap is not null && bitmap.PixelWidth == width && bitmap.PixelHeight == height
            ? bitmap
            : new WriteableBitmap(width, height, 96, 96, PixelFormats.Bgr32, null);

    /// <summary>A radius-1 box blur along one axis: <paramref name="step"/> walks a line, <paramref name="lineStep"/> moves to the next.</summary>
    static void BoxBlur(float[] from, float[] to, int length, int lines, int step, int lineStep)
    {
        for (var line = 0; line < lines; line++)
        {
            var start = line * lineStep;
            for (var i = 0; i < length; i++)
            {
                var before = from[start + Math.Max(i - 1, 0) * step];
                var after = from[start + Math.Min(i + 1, length - 1) * step];
                to[start + i * step] = (before + from[start + i * step] + after) / 3;
            }
        }
    }

    /// <summary>The slower GDI capture, for when Desktop Duplication is unavailable or not open yet.</summary>
    sealed class GdiGrab : IDisposable
    {
        readonly nint _screen;
        readonly nint _dc;
        readonly nint _bitmap;
        readonly nint _old;

        public GdiGrab(NativeRect bounds)
        {
            var width = bounds.Right - bounds.Left;
            var height = bounds.Bottom - bounds.Top;
            var header = new BitmapInfoHeader
            {
                Size = System.Runtime.InteropServices.Marshal.SizeOf<BitmapInfoHeader>(),
                Width = width,
                Height = -height,
                Planes = 1,
                BitCount = 32,
            };
            _screen = NativeMethods.GetDC(0);
            _dc = NativeMethods.CreateCompatibleDC(_screen);
            _bitmap = NativeMethods.CreateDIBSection(_screen, header, 0, out var bits, 0, 0);
            _old = NativeMethods.SelectObject(_dc, _bitmap);
            if (bits == 0 || !NativeMethods.BitBlt(_dc, 0, 0, width, height, _screen, bounds.Left, bounds.Top, NativeMethods.SrcCopy))
            {
                Dispose();
                throw new InvalidOperationException("GDI could not capture the monitor.");
            }

            Pixels = new Pixels(bits, width, height, width * 4);
        }

        public Pixels Pixels { get; }

        public void Dispose()
        {
            NativeMethods.SelectObject(_dc, _old);
            NativeMethods.DeleteObject(_bitmap);
            NativeMethods.DeleteDC(_dc);
            _ = NativeMethods.ReleaseDC(0, _screen);
        }
    }
}
