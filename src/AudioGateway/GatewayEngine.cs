using NAudio.CoreAudioApi;

namespace AudioGateway;

public enum DeviceKind
{
    Speaker, Volume, Headphones, Headset, Microphone, DeskMicrophone, Laptop, Display, Webcam, Phone, Bluetooth, Game, Car, Music,
}

public sealed record DeviceInfo(string Id, string Name, DeviceKind Kind);

public sealed record GatewayState(
    IReadOnlyList<DeviceInfo> Outputs,
    IReadOnlyList<DeviceInfo> Speakers,
    IReadOnlyList<DeviceInfo> Mics,
    string? VirtualSpeakerId,
    string? VirtualMicId,
    string? ActiveSpeakerId,
    string? ActiveMicId,
    string? SpeakerError,
    string? MicError);

/// <summary>Keeps both routes matching the settings and the devices currently plugged in.</summary>
public sealed class GatewayEngine(Settings settings) : IDisposable
{
    private readonly object gate = new();
    private readonly MMDeviceEnumerator devices = new();
    private volatile AudioRoute? speakerRoute;
    private volatile AudioRoute? micRoute;
    private bool micMuted;
    private bool disposed;

    /// <summary>Raised on an audio thread when a running route breaks.</summary>
    public event Action? RouteFailed;

    public GatewayState Refresh()
    {
        lock (gate)
        {
            ObjectDisposedException.ThrowIf(disposed, this);
            var outputs = List(DataFlow.Render);
            var inputs = List(DataFlow.Capture);

            var virtualSpeaker = Present(outputs, settings.VirtualSpeakerId)
                ?? outputs.FirstOrDefault(d => IsHiFiCable(d.Name))?.Id;
            var virtualMic = Present(outputs, settings.VirtualMicId)
                ?? outputs.FirstOrDefault(d => d.Name.StartsWith("CABLE Input", StringComparison.OrdinalIgnoreCase))?.Id;

            // Virtual devices must never be a real target: that would feed audio back into itself.
            var speakers = outputs.Where(d => d.Id != virtualSpeaker && d.Id != virtualMic && !IsCable(d.Name)).ToList();
            var mics = inputs.Where(d => !IsCable(d.Name)).ToList();

            // An unplugged favourite falls back to another device but stays saved, so it comes back later.
            var speaker = Present(speakers, settings.SpeakerId) ?? Fallback(speakers);
            var mic = Present(mics, settings.MicId) ?? Fallback(mics);

            speakerRoute = Apply(speakerRoute, virtualSpeaker, speaker, false, out var speakerError);
            micRoute = Apply(micRoute, mic, virtualMic, micMuted, out var micError);
            return new(outputs, speakers, mics, virtualSpeaker, virtualMic, speaker, mic, speakerError, micError);
        }
    }

    /// <summary>Stays in effect when the microphone is switched.</summary>
    public void SetMicMuted(bool muted)
    {
        lock (gate)
        {
            micMuted = muted;
            if (micRoute is { } route) route.Buffer.Muted = muted;
        }
    }

    /// <summary>Peaks since the last call, for the level meters.</summary>
    public (float Speaker, float Mic) TakePeaks() => (speakerRoute?.TakePeak() ?? 0, micRoute?.TakePeak() ?? 0);

    private AudioRoute? Apply(AudioRoute? route, string? source, string? sink, bool muted, out string? error)
    {
        error = null;
        if (route is not null && route.SourceId == source && route.SinkId == sink) return route;
        route?.Dispose();
        if (source is null || sink is null) return null;
        try
        {
            var created = new AudioRoute(devices.GetDevice(source), devices.GetDevice(sink), muted);
            created.Failed += _ => ThreadPool.QueueUserWorkItem(_ => Drop(created));
            return created;
        }
        catch (Exception e)
        {
            error = e.Message;
            return null;
        }
    }

    private void Drop(AudioRoute failed)
    {
        lock (gate)
        {
            if (speakerRoute == failed) speakerRoute = null;
            else if (micRoute == failed) micRoute = null;
            else return;
            failed.Dispose();
        }
        RouteFailed?.Invoke();
    }

    private string? Fallback(List<DeviceInfo> list) =>
        (list.FirstOrDefault(d => !settings.Excluded.Contains(d.Id)) ?? list.FirstOrDefault())?.Id;

    private static string? Present(List<DeviceInfo> list, string? id) => list.Any(d => d.Id == id) ? id : null;

    private static bool IsCable(string name) => name.Contains("VB-Audio", StringComparison.OrdinalIgnoreCase);
    private static bool IsHiFiCable(string name) => IsCable(name) && name.Contains("Hi-Fi", StringComparison.OrdinalIgnoreCase);

    private static readonly PropertyKey FormFactor = new(new Guid("1da5d803-d492-4edd-8c23-e0c0ffee7f0e"), 0);

    private DeviceKind KindOf(MMDevice device)
    {
        if (settings.Icons.TryGetValue(device.FriendlyName, out var chosen)) return chosen;
        // Values of the Windows EndpointFormFactor enumeration.
        var factor = device.Properties.Contains(FormFactor) ? Convert.ToInt32(device.Properties[FormFactor].Value) : -1;
        return factor switch
        {
            3 => DeviceKind.Headphones,
            5 => DeviceKind.Headset,
            9 => DeviceKind.Display,
            _ => device.DataFlow == DataFlow.Capture ? DeviceKind.Microphone : DeviceKind.Speaker,
        };
    }

    private List<DeviceInfo> List(DataFlow flow) =>
        devices.EnumerateAudioEndPoints(flow, DeviceState.Active)
            .Select(d => new DeviceInfo(d.ID, d.FriendlyName, KindOf(d))).OrderBy(d => d.Name).ToList();

    public void Dispose()
    {
        lock (gate)
        {
            if (disposed) return;
            disposed = true;
            speakerRoute?.Dispose();
            micRoute?.Dispose();
            devices.Dispose();
        }
    }
}
