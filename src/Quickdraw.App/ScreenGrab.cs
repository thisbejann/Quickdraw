using System.Windows.Threading;
using SharpGen.Runtime;
using Vortice.Direct3D;
using Vortice.Direct3D11;
using Vortice.DXGI;

namespace Quickdraw.App;

/// <summary>A captured monitor image in CPU memory, 32-bit BGRA rows. Valid until the next grab.</summary>
readonly record struct Pixels(nint Data, int Width, int Height, int Pitch);

/// <summary>Reads monitors' current images through DXGI Desktop Duplication, one duplication per monitor, kept open between grabs.</summary>
sealed class ScreenGrab
{
    readonly Dictionary<nint, Duplication> _duplications = [];
    Duplication? _mapped;
    bool _reopenPending;

    /// <summary>Opens a duplication for every monitor. Slow (tens of milliseconds each), so it runs before the first open, not during one.</summary>
    public void OpenAll()
    {
        _reopenPending = false;
        using var factory = DXGI.CreateDXGIFactory1<IDXGIFactory1>();
        for (var a = 0; factory.EnumAdapters1(a, out var adapter).Success; a++)
        {
            using (adapter)
            {
                for (var o = 0; adapter.EnumOutputs(o, out var output).Success; o++)
                {
                    using (output)
                    {
                        var monitor = output.Description.Monitor;
                        if (!_duplications.ContainsKey(monitor) && Duplication.TryOpen(adapter, output) is { } duplication)
                            _duplications[monitor] = duplication;
                    }
                }
            }
        }
    }

    /// <summary>Grabs <paramref name="monitor"/>, or returns null when it has no open duplication (not opened yet, lost to a mode change or the secure desktop, rotated). A lost one is reopened later, off the open path.</summary>
    public Pixels? Grab(nint monitor)
    {
        _mapped?.Unmap();
        _mapped = null;
        if (!_duplications.TryGetValue(monitor, out var duplication))
        {
            ReopenLater();
            return null;
        }

        var pixels = duplication.Grab(0);
        if (pixels is null)
        {
            duplication.Dispose();
            _duplications.Remove(monitor);
            ReopenLater();
            return null;
        }

        _mapped = duplication;
        return pixels;
    }

    public void Release()
    {
        foreach (var duplication in _duplications.Values)
            duplication.Dispose();
        _duplications.Clear();
        _mapped = null;
    }

    void ReopenLater()
    {
        if (_reopenPending)
            return;

        _reopenPending = true;
        Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, OpenAll);
    }

    /// <summary>One monitor's duplication and the CPU-readable copy of its last frame.</summary>
    sealed class Duplication : IDisposable
    {
        const int FirstFrameTimeoutMs = 100;

        readonly ID3D11Device _device;
        readonly ID3D11DeviceContext _context;
        readonly IDXGIOutputDuplication _duplication;
        ID3D11Texture2D? _staging;
        bool _mapped;

        Duplication(ID3D11Device device, ID3D11DeviceContext context, IDXGIOutputDuplication duplication) =>
            (_device, _context, _duplication) = (device, context, duplication);

        public static Duplication? TryOpen(IDXGIAdapter1 adapter, IDXGIOutput output)
        {
            if (output.Description.Rotation is not (ModeRotation.Identity or ModeRotation.Unspecified))
                return null;

            ID3D11Device? device = null;
            ID3D11DeviceContext? context = null;
            try
            {
                D3D11.D3D11CreateDevice(
                    adapter, DriverType.Unknown, DeviceCreationFlags.BgraSupport, [FeatureLevel.Level_11_0], out device, out context)
                    .CheckError();
                using var output1 = output.QueryInterface<IDXGIOutput1>();
                var duplication = new Duplication(device!, context!, output1.DuplicateOutput(device));
                if (duplication.Grab(FirstFrameTimeoutMs) is null)
                {
                    duplication.Dispose();
                    return null;
                }

                duplication.Unmap();
                return duplication;
            }
            catch (SharpGenException)
            {
                context?.Dispose();
                device?.Dispose();
                return null;
            }
        }

        /// <summary>The latest frame. When nothing changed since the last grab, Windows has no new frame and the last copy is still current.</summary>
        public Pixels? Grab(int timeoutMs)
        {
            try
            {
                var result = _duplication.AcquireNextFrame(timeoutMs, out _, out var resource);
                if (result.Success)
                {
                    using (resource)
                    using (var frame = resource.QueryInterface<ID3D11Texture2D>())
                    {
                        _staging ??= _device.CreateTexture2D(frame.Description with
                        {
                            Usage = ResourceUsage.Staging,
                            BindFlags = BindFlags.None,
                            CPUAccessFlags = CpuAccessFlags.Read,
                            MiscFlags = ResourceOptionFlags.None,
                        });
                        _context.CopyResource(_staging, frame);
                    }

                    _duplication.ReleaseFrame();
                }
                else if (result != Vortice.DXGI.ResultCode.WaitTimeout || _staging is null)
                {
                    return null;
                }

                var map = _context.Map(_staging, 0, MapMode.Read);
                _mapped = true;
                var size = _staging.Description;
                return new Pixels(map.DataPointer, (int)size.Width, (int)size.Height, (int)map.RowPitch);
            }
            catch (SharpGenException)
            {
                return null;
            }
        }

        public void Unmap()
        {
            if (_mapped)
                _context.Unmap(_staging!, 0);
            _mapped = false;
        }

        public void Dispose()
        {
            Unmap();
            _staging?.Dispose();
            _duplication.Dispose();
            _context.Dispose();
            _device.Dispose();
        }
    }
}
