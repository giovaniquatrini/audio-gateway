using NAudio.CoreAudioApi;
using NAudio.Wave;

namespace AudioGateway;

/// <summary>Continuously copies audio from one endpoint to another.</summary>
public sealed class AudioRoute : IDisposable
{
    private const int TargetMs = 15;
    private const int MaxMs = 50;

    private readonly WasapiRecorder recorder;
    private readonly WasapiPlayer player;
    private int disposed;

    public AudioRoute(MMDevice source, MMDevice sink)
    {
        SourceId = source.ID;
        SinkId = sink.ID;

        var capture = new WasapiRecorderBuilder().WithDevice(source).WithSharedMode().WithEventSync();
        // Loopback capture has no IAudioClient3 low-latency path in Windows.
        capture = source.DataFlow == DataFlow.Render
            ? capture.WithLoopbackCapture().WithBufferLength(20)
            : capture.WithLowLatency();
        recorder = capture.Build();

        try
        {
            player = new WasapiPlayerBuilder().WithDevice(sink).WithSharedMode().WithEventSync()
                .WithLatency(20).WithLowLatency().Build();
            Buffer = new JitterBuffer(recorder.WaveFormat, TargetMs, MaxMs);
            player.Init(Buffer);
            recorder.DataAvailable += (data, _, _, _) => Buffer.Write(data);
            recorder.RecordingStopped += (_, e) => OnStopped(e.Exception);
            player.PlaybackStopped += (_, e) => OnStopped(e.Exception);
            player.Play();
            recorder.StartRecording();
        }
        catch
        {
            disposed = 1;
            player?.Dispose();
            recorder.Dispose();
            throw;
        }
    }

    public string SourceId { get; }
    public string SinkId { get; }
    public JitterBuffer Buffer { get; }
    public string Description =>
        $"{recorder.WaveFormat} | low latency: capture {recorder.LowLatencyActive}, playback {player.LowLatencyActive}";

    /// <summary>Raised when a device fails or disappears while the route is running.</summary>
    public event Action<Exception?>? Failed;

    private void OnStopped(Exception? error)
    {
        if (Volatile.Read(ref disposed) == 0) Failed?.Invoke(error);
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref disposed, 1) != 0) return;
        recorder.Dispose();
        player.Dispose();
    }
}
