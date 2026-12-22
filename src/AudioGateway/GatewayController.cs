using System.Windows.Threading;
using NAudio.CoreAudioApi;

namespace AudioGateway;

public enum HotkeyAction { NextSpeaker, NextMic, MuteMic }

/// <summary>Everything the window and the tray icon share. Lives on the UI thread.</summary>
public sealed class GatewayController : IDisposable
{
    private readonly string settingsPath = Settings.DefaultPath;
    private readonly GatewayEngine engine;
    private readonly HotkeyWindow hotkeys = new();
    private readonly DispatcherTimer debounce = new() { Interval = TimeSpan.FromMilliseconds(400) };
    private readonly MMDeviceEnumerator watcherDevices = new();
    private readonly MMDeviceNotificationClient watcher;
    private bool busy;
    private bool pending;
    private string? notice;

    public GatewayController()
    {
        Settings = Settings.Load(settingsPath);
        engine = new GatewayEngine(Settings);
        var ui = Dispatcher.CurrentDispatcher;
        debounce.Tick += (_, _) => { debounce.Stop(); _ = RefreshAsync(); };
        engine.RouteFailed += () => ui.BeginInvoke(QueueRefresh);
        watcher = watcherDevices.CreateNotificationClient(true);
        watcher.DeviceStateChanged += (_, _) => QueueRefresh();
        watcher.DeviceAdded += (_, _) => QueueRefresh();
        watcher.DeviceRemoved += (_, _) => QueueRefresh();
    }

    public Settings Settings { get; }
    public GatewayState? State { get; private set; }

    public bool MicMuted { get; private set; }

    public event Action? Changed;
    public event Action<string>? Message;

    public void Start()
    {
        ResumeHotkeys();
        _ = RefreshAsync();
    }

    public (float Speaker, float Mic) TakePeaks() => engine.TakePeaks();

    public void Select(bool speaker, DeviceInfo device, bool announce = false)
    {
        if (speaker) Settings.SpeakerId = device.Id; else Settings.MicId = device.Id;
        Save();
        _ = RefreshAsync(announce ? $"{(speaker ? Strings.Speaker : Strings.Microphone)}: {device.Name}" : null);
    }

    public void SetVirtual(bool speaker, DeviceInfo device)
    {
        if (speaker) Settings.VirtualSpeakerId = device.Id; else Settings.VirtualMicId = device.Id;
        Save();
        _ = RefreshAsync();
    }

    public void SetInRotation(string id, bool included)
    {
        // Replaced, not changed in place: the engine may be reading it on another thread.
        var excluded = Settings.Excluded.ToHashSet();
        if (included) excluded.Remove(id); else excluded.Add(id);
        Settings.Excluded = excluded;
        Save();
    }

    public void SetIcon(DeviceInfo device, DeviceKind kind)
    {
        Settings.Icons = new(Settings.Icons) { [device.Name] = kind };
        Save();
        _ = RefreshAsync();
    }

    public void SetMicMuted(bool muted)
    {
        if (muted == MicMuted) return;
        MicMuted = muted;
        // Waits if a device switch is running, so it must not hold up the UI thread.
        _ = Task.Run(() => engine.SetMicMuted(MicMuted));
        Changed?.Invoke();
    }

    public void SetHotkey(HotkeyAction action, Hotkey hotkey)
    {
        switch (action)
        {
            case HotkeyAction.NextSpeaker: Settings.SpeakerHotkey = hotkey; break;
            case HotkeyAction.NextMic: Settings.MicHotkey = hotkey; break;
            case HotkeyAction.MuteMic: Settings.MuteHotkey = hotkey; break;
        }
        Save();
    }

    public void SuspendHotkeys() => hotkeys.Clear();

    public void ResumeHotkeys()
    {
        hotkeys.Clear();
        var ok = hotkeys.Register(Settings.SpeakerHotkey, () => Next(speaker: true));
        ok &= hotkeys.Register(Settings.MicHotkey, () => Next(speaker: false));
        ok &= hotkeys.Register(Settings.MuteHotkey, () =>
        {
            SetMicMuted(!MicMuted);
            Message?.Invoke(MicMuted ? Strings.MicMuted : Strings.MicOn);
        });
        if (!ok) Message?.Invoke(Strings.HotkeyInUse);
    }

    private void Next(bool speaker)
    {
        if (State is null) return;
        var list = (speaker ? State.Speakers : State.Mics).Where(d => !Settings.Excluded.Contains(d.Id)).ToList();
        if (list.Count == 0) return;
        var saved = speaker ? Settings.SpeakerId : Settings.MicId;
        var active = speaker ? State.ActiveSpeakerId : State.ActiveMicId;
        // While a switch is still running, the saved choice is ahead of the active one.
        var current = list.Any(d => d.Id == saved) ? saved : active;
        Select(speaker, list[(list.FindIndex(d => d.Id == current) + 1) % list.Count], announce: true);
    }

    private void QueueRefresh()
    {
        debounce.Stop();
        debounce.Start();
    }

    /// <summary>Audio work runs off the UI thread; overlapping requests collapse into one more pass.</summary>
    private async Task RefreshAsync(string? message = null)
    {
        notice = message ?? notice;
        if (busy) { pending = true; return; }
        busy = true;
        try
        {
            do
            {
                pending = false;
                State = await Task.Run(engine.Refresh);
            } while (pending);
            Changed?.Invoke();
            if ((State.SpeakerError ?? State.MicError) is { } error) Message?.Invoke(Strings.DeviceFailed + error);
            else if (notice is not null) Message?.Invoke(notice);
            notice = null;
        }
        catch (Exception e)
        {
            Message?.Invoke(e.Message);
        }
        finally
        {
            busy = false;
        }
    }

    private void Save() => Settings.Save(settingsPath);

    public void Dispose()
    {
        debounce.Stop();
        watcher.Dispose();
        watcherDevices.Dispose();
        hotkeys.Dispose();
        engine.Dispose();
    }
}
