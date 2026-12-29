using System.Runtime.InteropServices;
using NAudio.Wave;

namespace AudioGateway;

/// <summary>
/// Ring buffer between the capture thread and the playback thread. The two devices run on
/// different clocks, so the backlog slowly grows or shrinks: when it grows past the maximum,
/// old audio is dropped to bring latency back down; when it runs dry, silence is played until
/// the target backlog has built up again.
/// </summary>
public sealed class JitterBuffer : IWaveProvider
{
    private readonly object gate = new();
    private readonly byte[] ring;
    private readonly int target;
    private readonly int max;
    private int readPos;
    private int count;
    private bool filling = true;
    private volatile bool muted;
    private volatile float gain = 1;
    private float appliedGain = float.NaN;
    private readonly float rampStep;

    public JitterBuffer(WaveFormat format, int targetMs, int maxMs)
    {
        WaveFormat = format;
        target = Bytes(targetMs);
        max = Bytes(maxMs);
        ring = new byte[Bytes(1000)];
        rampStep = 1f / Math.Max(1, format.SampleRate * RampMs / 1000);
    }

    /// <summary>How long a change of <see cref="Gain"/> takes, so it does not click.</summary>
    public const int RampMs = 10;

    public WaveFormat WaveFormat { get; }
    /// <summary>Plays silence while still consuming audio, so nothing old is heard on unmute.</summary>
    public bool Muted { get => muted; set => muted = value; }

    /// <summary>
    /// Volume from 0 (silence) to 1 (unchanged). Works on 32-bit float and 16-bit audio.
    /// The first value read is used at once; later changes ramp over <see cref="RampMs"/>.
    /// </summary>
    public float Gain { get => gain; set => gain = float.IsNaN(value) ? 1 : Math.Clamp(value, 0, 1); }

    public long Underruns { get; private set; }
    public long Trims { get; private set; }

    public double BufferedMs
    {
        get { lock (gate) return count * 1000.0 / WaveFormat.AverageBytesPerSecond; }
    }

    public void Write(ReadOnlySpan<byte> data)
    {
        lock (gate)
        {
            if (data.Length > ring.Length) data = data[^ring.Length..];
            var overflow = count + data.Length - ring.Length;
            if (overflow > 0) Skip(overflow);

            var writePos = (readPos + count) % ring.Length;
            var first = Math.Min(data.Length, ring.Length - writePos);
            data[..first].CopyTo(ring.AsSpan(writePos));
            data[first..].CopyTo(ring);
            count += data.Length;
        }
    }

    public int Read(Span<byte> buffer)
    {
        lock (gate)
        {
            if (filling && count >= target) filling = false;
            if (filling)
            {
                buffer.Clear();
                return buffer.Length;
            }

            if (count > max + buffer.Length)
            {
                Skip(count - target - buffer.Length);
                Trims++;
            }

            var n = Math.Min(buffer.Length, count);
            var first = Math.Min(n, ring.Length - readPos);
            ring.AsSpan(readPos, first).CopyTo(buffer);
            ring.AsSpan(0, n - first).CopyTo(buffer[first..]);
            Skip(n);

            if (n < buffer.Length)
            {
                buffer[n..].Clear();
                filling = true;
                Underruns++;
            }
            if (muted) buffer.Clear();
            else ApplyGain(buffer);
            return buffer.Length;
        }
    }

    private void ApplyGain(Span<byte> buffer)
    {
        var target = gain;
        if (float.IsNaN(appliedGain)) appliedGain = target;
        if (appliedGain == target && target == 1) return;

        var channels = WaveFormat.Channels;
        if (WaveFormat.BitsPerSample == 32 && WaveFormat.Encoding is WaveFormatEncoding.IeeeFloat or WaveFormatEncoding.Extensible)
        {
            var samples = MemoryMarshal.Cast<byte, float>(buffer);
            for (var i = 0; i + channels <= samples.Length; i += channels)
            {
                var g = NextGain(target);
                for (var c = 0; c < channels; c++) samples[i + c] *= g;
            }
        }
        else if (WaveFormat.BitsPerSample == 16)
        {
            var samples = MemoryMarshal.Cast<byte, short>(buffer);
            for (var i = 0; i + channels <= samples.Length; i += channels)
            {
                var g = NextGain(target);
                for (var c = 0; c < channels; c++) samples[i + c] = (short)(samples[i + c] * g);
            }
        }
    }

    /// <summary>Moves the gain one frame closer to the target.</summary>
    private float NextGain(float target)
    {
        if (appliedGain < target) appliedGain = Math.Min(target, appliedGain + rampStep);
        else if (appliedGain > target) appliedGain = Math.Max(target, appliedGain - rampStep);
        return appliedGain;
    }

    private void Skip(int bytes)
    {
        readPos = (readPos + bytes) % ring.Length;
        count -= bytes;
    }

    private int Bytes(int ms) =>
        (int)((long)WaveFormat.SampleRate * ms / 1000) * WaveFormat.BlockAlign;
}
