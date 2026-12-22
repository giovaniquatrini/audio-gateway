using System.IO;
using System.Media;

namespace AudioGateway;

/// <summary>Two short notes: falling when the microphone is muted, rising when it is back on.</summary>
public static class MuteSound
{
    private const int Rate = 48000;
    private static readonly SoundPlayer Muted = Build(660, 440);
    private static readonly SoundPlayer On = Build(440, 660);

    public static void Play(bool muted) => (muted ? Muted : On).Play();

    private static SoundPlayer Build(params double[] notes)
    {
        const int noteLength = Rate * 80 / 1000;
        const int fade = Rate * 8 / 1000;
        var bytes = notes.Length * noteLength * 2;

        var stream = new MemoryStream();
        using (var w = new BinaryWriter(stream, System.Text.Encoding.ASCII, leaveOpen: true))
        {
            // WAV header: PCM, mono, 16 bits.
            w.Write("RIFF"u8); w.Write(36 + bytes); w.Write("WAVEfmt "u8); w.Write(16);
            w.Write((short)1); w.Write((short)1); w.Write(Rate); w.Write(Rate * 2); w.Write((short)2); w.Write((short)16);
            w.Write("data"u8); w.Write(bytes);
            foreach (var hz in notes)
                for (var i = 0; i < noteLength; i++)
                {
                    // Faded at both ends so it does not click.
                    var volume = 0.25 * Math.Min(1, Math.Min(i, noteLength - i) / (double)fade);
                    w.Write((short)(short.MaxValue * volume * Math.Sin(2 * Math.PI * hz * i / Rate)));
                }
        }
        stream.Position = 0;
        var player = new SoundPlayer(stream);
        player.Load();
        return player;
    }
}
