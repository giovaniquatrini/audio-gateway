using System.Runtime.InteropServices;
using NAudio.Wave;

namespace AudioGateway.Tests;

public class GainTests
{
    private static readonly WaveFormat Float = WaveFormat.CreateIeeeFloatWaveFormat(48000, 2);
    private const int FramesPerMs = 48;

    private static byte[] Tone(int ms, float value) =>
        MemoryMarshal.AsBytes(Enumerable.Repeat(value, FramesPerMs * ms * 2).ToArray().AsSpan()).ToArray();

    private static float[] Play(JitterBuffer buffer, int ms, float value)
    {
        buffer.Write(Tone(ms, value));
        var output = new byte[FramesPerMs * ms * 8];
        buffer.Read(output);
        return MemoryMarshal.Cast<byte, float>(output).ToArray();
    }

    [Fact]
    public void Full_volume_leaves_the_audio_unchanged()
    {
        var buffer = new JitterBuffer(Float, targetMs: 0, maxMs: 1000);
        Assert.All(Play(buffer, 10, 0.8f), s => Assert.Equal(0.8f, s));
    }

    [Fact]
    public void Muted_volume_plays_silence()
    {
        var buffer = new JitterBuffer(Float, targetMs: 0, maxMs: 1000) { Gain = 0 };
        Assert.All(Play(buffer, 10, 0.8f), s => Assert.Equal(0f, s));
    }

    [Fact]
    public void Half_volume_halves_the_samples()
    {
        var buffer = new JitterBuffer(Float, targetMs: 0, maxMs: 1000) { Gain = 0.5f };
        Assert.All(Play(buffer, 10, 0.8f), s => Assert.Equal(0.4f, s, 0.0001f));
    }

    [Fact]
    public void Half_volume_also_works_on_16_bit_audio()
    {
        var buffer = new JitterBuffer(new WaveFormat(48000, 16, 2), targetMs: 0, maxMs: 1000) { Gain = 0.5f };
        var input = MemoryMarshal.AsBytes(Enumerable.Repeat((short)20000, 480 * 2).ToArray().AsSpan()).ToArray();
        buffer.Write(input);
        var output = new byte[input.Length];
        buffer.Read(output);
        Assert.All(MemoryMarshal.Cast<byte, short>(output).ToArray(), s => Assert.Equal(10000, s));
    }

    [Theory]
    [InlineData(1f, 0f)]
    [InlineData(1f, 0.5f)]
    [InlineData(0f, 1f)]
    public void A_change_while_playing_ramps_without_a_click(float from, float to)
    {
        var buffer = new JitterBuffer(Float, targetMs: 0, maxMs: 1000) { Gain = from };
        var before = Play(buffer, 10, 0.8f);
        buffer.Gain = to;
        var after = Play(buffer, 20, 0.8f);

        // The ramp spreads the change over RampMs, so no two frames jump by much.
        var samples = before.Concat(after).ToArray();
        for (var i = 2; i < samples.Length; i++)
            Assert.True(Math.Abs(samples[i] - samples[i - 2]) < 0.002f, $"jump at sample {i}");

        // Once the ramp is over, the new volume holds exactly.
        var settled = after[(FramesPerMs * (JitterBuffer.RampMs + 1) * 2)..];
        Assert.All(settled, s => Assert.Equal(0.8f * to, s, 0.0001f));
    }

    [Fact]
    public void Volume_out_of_range_is_clamped()
    {
        var buffer = new JitterBuffer(Float, targetMs: 0, maxMs: 1000) { Gain = 3 };
        Assert.Equal(1, buffer.Gain);
        buffer.Gain = -1;
        Assert.Equal(0, buffer.Gain);
    }
}
