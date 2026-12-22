using NAudio.Wave;

namespace AudioGateway.Tests;

public class JitterBufferTests
{
    private static readonly WaveFormat Format = new(48000, 16, 2);
    private static byte[] Audio(int ms, byte value = 7) => Enumerable.Repeat(value, 48 * ms * 4).ToArray();

    [Fact]
    public void Plays_silence_until_the_target_backlog_is_reached()
    {
        var buffer = new JitterBuffer(Format, targetMs: 15, maxMs: 50);
        var output = Audio(10, 1);

        buffer.Write(Audio(10));
        buffer.Read(output);
        Assert.All(output, b => Assert.Equal(0, b));

        buffer.Write(Audio(10));
        buffer.Read(output);
        Assert.All(output, b => Assert.Equal(7, b));
    }

    [Fact]
    public void Drops_old_audio_when_latency_grows()
    {
        var buffer = new JitterBuffer(Format, targetMs: 15, maxMs: 50);
        buffer.Write(Audio(200));
        buffer.Read(Audio(10));

        Assert.Equal(1, buffer.Trims);
        Assert.Equal(15, buffer.BufferedMs, precision: 1);
    }

    [Fact]
    public void Keeps_the_order_when_the_ring_wraps()
    {
        var buffer = new JitterBuffer(Format, targetMs: 0, maxMs: 1000);
        var random = new Random(1);
        int written = 0, read = 0;
        for (var i = 0; i < 5000; i++)
        {
            var data = new byte[random.Next(1, 200) * 4];
            for (var k = 0; k < data.Length; k++) data[k] = (byte)(written++ % 251);
            buffer.Write(data);
            buffer.Read(data);
            Assert.All(data, b => Assert.Equal((byte)(read++ % 251), b));
        }
    }

    [Fact]
    public void Muted_audio_is_consumed_and_not_heard_later()
    {
        var buffer = new JitterBuffer(Format, targetMs: 0, maxMs: 1000) { Muted = true };
        var output = Audio(10);

        buffer.Write(Audio(10, 5));
        buffer.Read(output);
        Assert.All(output, b => Assert.Equal(0, b));

        buffer.Muted = false;
        buffer.Write(Audio(10, 9));
        buffer.Read(output);
        Assert.All(output, b => Assert.Equal(9, b));
    }
}
