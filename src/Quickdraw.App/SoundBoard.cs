using System.Buffers.Binary;
using System.Runtime.InteropServices;
using Quickdraw.Core;

namespace Quickdraw.App;

/// <summary>Plays the Wheel's short sounds, synthesized once at startup so no audio files ship.</summary>
sealed class SoundBoard
{
    const int SampleRate = 44100;
    const int HeaderSize = 44;

    readonly Dictionary<Sound, GCHandle> _wavs = [];

    public SoundBoard(bool muted)
    {
        _muted = muted;
        _wavs[Sound.Tick] = Render(0.020, t => Math.Sin(2 * Math.PI * 2600 * t) * Math.Exp(-t * 220), 0.35);
        _wavs[Sound.Switch] = Render(0.150, SwitchChime, 0.4);
        _wavs[Sound.Error] = Render(0.200, ErrorBuzz, 0.3);
    }

    /// <summary>Muting also stops the sound still playing.</summary>
    public bool Muted
    {
        get => _muted;
        set
        {
            _muted = value;
            if (value)
                NativeMethods.PlaySound(0, 0, 0);
        }
    }

    bool _muted;

    /// <summary>Starts the sound without blocking. A newer sound cuts off the one still playing.</summary>
    public void Play(Sound sound)
    {
        if (Muted || !_wavs.TryGetValue(sound, out var wav))
            return;

        try
        {
            NativeMethods.PlaySound(wav.AddrOfPinnedObject(), 0, NativeMethods.SndAsync | NativeMethods.SndMemory | NativeMethods.SndNoDefault);
        }
        catch (Exception)
        {
            // Sound is feedback only; never let it break the Wheel.
        }
    }

    /// <summary>A low "clack" followed by a higher "chk", each decaying fast.</summary>
    static double SwitchChime(double t)
    {
        var clack = Math.Sin(2 * Math.PI * 520 * t) * Math.Exp(-t * 45);
        var later = t - 0.045;
        var chk = later < 0 ? 0 : Math.Sin(2 * Math.PI * 1500 * later) * Math.Exp(-later * 60);
        return clack * 0.7 + chk * 0.6;
    }

    /// <summary>A buzzy square-ish tone gliding down.</summary>
    static double ErrorBuzz(double t)
    {
        var phase = 2 * Math.PI * (220 * t - 130 * t * t);
        return Math.Tanh(2.5 * Math.Sin(phase)) * Math.Exp(-t * 6);
    }

    /// <summary>Samples <paramref name="wave"/> into a 16-bit mono WAV in pinned memory, with a short fade at both ends.</summary>
    static GCHandle Render(double seconds, Func<double, double> wave, double amplitude)
    {
        var count = (int)(seconds * SampleRate);
        var wav = new byte[HeaderSize + count * 2];
        WriteHeader(wav, count * 2);

        var fade = Math.Min(count / 4, SampleRate / 500);
        for (var i = 0; i < count; i++)
        {
            var edge = Math.Min(Math.Min(i, count - 1 - i), fade) / (double)Math.Max(fade, 1);
            var value = Compat.Clamp(wave((double)i / SampleRate) * edge * amplitude, -1, 1);
            BinaryPrimitives.WriteInt16LittleEndian(wav.AsSpan(HeaderSize + i * 2), (short)(value * short.MaxValue));
        }

        // Never freed: PlaySound reads the memory while a sound plays, and the sounds last as long as the app.
        return GCHandle.Alloc(wav, GCHandleType.Pinned);
    }

    static void WriteHeader(byte[] wav, int dataSize)
    {
        var span = wav.AsSpan();
        "RIFF"u8.CopyTo(span);
        BinaryPrimitives.WriteInt32LittleEndian(span[4..], 36 + dataSize);
        "WAVEfmt "u8.CopyTo(span[8..]);
        BinaryPrimitives.WriteInt32LittleEndian(span[16..], 16);
        BinaryPrimitives.WriteInt16LittleEndian(span[20..], 1);
        BinaryPrimitives.WriteInt16LittleEndian(span[22..], 1);
        BinaryPrimitives.WriteInt32LittleEndian(span[24..], SampleRate);
        BinaryPrimitives.WriteInt32LittleEndian(span[28..], SampleRate * 2);
        BinaryPrimitives.WriteInt16LittleEndian(span[32..], 2);
        BinaryPrimitives.WriteInt16LittleEndian(span[34..], 16);
        "data"u8.CopyTo(span[36..]);
        BinaryPrimitives.WriteInt32LittleEndian(span[40..], dataSize);
    }
}
