using System.Runtime.InteropServices;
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
    private readonly bool isFloat;
    private AudioEndpointVolume? sourceVolume;
    private float peak;
    private int disposed;

    public AudioRoute(MMDevice source, MMDevice sink, bool muted = false)
    {
        SourceId = source.ID;
        SinkId = sink.ID;

        var capture = new WasapiRecorderBuilder().WithDevice(source).WithSharedMode().WithEventSync();
        // Loopback capture has no IAudioClient3 low-latency path in Windows.
        capture = source.DataFlow == DataFlow.Render
            ? capture.WithLoopbackCapture().WithBufferLength(20)
            : capture.WithLowLatency();
        recorder = capture.Build();
        // Windows mixes shared-mode audio as 32-bit float.
        isFloat = recorder.WaveFormat.BitsPerSample == 32;

        try
        {
            player = new WasapiPlayerBuilder().WithDevice(sink).WithSharedMode().WithEventSync()
                .WithLatency(20).WithLowLatency().Build();
            Buffer = new JitterBuffer(recorder.WaveFormat, TargetMs, MaxMs) { Muted = muted };
            if (source.DataFlow == DataFlow.Render) FollowVolume(source);
            player.Init(Buffer);
            recorder.DataAvailable += (data, _, _, _) =>
            {
                Buffer.Write(data);
                if (isFloat) TrackPeak(MemoryMarshal.Cast<byte, float>(data));
            };
            recorder.RecordingStopped += (_, e) => OnStopped(e.Exception);
            player.PlaybackStopped += (_, e) => OnStopped(e.Exception);
            player.Play();
            recorder.StartRecording();
        }
        catch
        {
            disposed = 1;
            StopFollowingVolume();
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

    /// <summary>Highest sample since the last call, from 0 to 1.</summary>
    public float TakePeak()
    {
        var value = Interlocked.Exchange(ref peak, 0);
        return Buffer.Muted ? 0 : value * Buffer.Gain;
    }

    /// <summary>
    /// The virtual cable passes audio on unchanged whatever its Windows volume and mute say,
    /// so the route applies them itself. The real device's own volume is left alone.
    /// </summary>
    private void FollowVolume(MMDevice source)
    {
        try
        {
            sourceVolume = source.AudioEndpointVolume;
            sourceVolume.OnVolumeNotification += OnSourceVolume;
            Buffer.Gain = sourceVolume.Mute ? 0 : sourceVolume.MasterVolumeLevelScalar;
        }
        catch (Exception)
        {
            // Without volume control the route still plays, at full volume as before.
            StopFollowingVolume();
        }
    }

    private void OnSourceVolume(AudioVolumeNotificationData data) => Buffer.Gain = data.Muted ? 0 : data.MasterVolume;

    private void StopFollowingVolume()
    {
        if (sourceVolume is null) return;
        sourceVolume.OnVolumeNotification -= OnSourceVolume;
        sourceVolume.Dispose();
        sourceVolume = null;
    }

    private void TrackPeak(ReadOnlySpan<float> samples)
    {
        var max = Volatile.Read(ref peak);
        foreach (var s in samples) max = Math.Max(max, Math.Abs(s));
        Volatile.Write(ref peak, max);
    }

    private void OnStopped(Exception? error)
    {
        if (Volatile.Read(ref disposed) == 0) Failed?.Invoke(error);
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref disposed, 1) != 0) return;
        StopFollowingVolume();
        recorder.Dispose();
        player.Dispose();
    }
}
