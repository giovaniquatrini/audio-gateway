using System.Globalization;
using NAudio.CoreAudioApi;

namespace AudioGateway;

public sealed class TrayApp : ApplicationContext
{
    private static readonly bool Pt = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "pt";
    private static string T(string en, string pt) => Pt ? pt : en;

    private readonly string settingsPath = Settings.DefaultPath;
    private readonly Settings settings;
    private readonly GatewayEngine engine;
    private readonly HotkeyWindow hotkeys = new();
    private readonly NotifyIcon icon;
    private readonly System.Windows.Forms.Timer debounce = new() { Interval = 400 };
    private readonly MMDeviceEnumerator watcherDevices = new();
    private readonly MMDeviceNotificationClient watcher;
    private readonly SynchronizationContext ui;
    private GatewayState? state;
    private bool busy;
    private bool pending;

    public TrayApp()
    {
        ui = SynchronizationContext.Current ?? throw new InvalidOperationException("No UI context");
        settings = Settings.Load(settingsPath);
        engine = new GatewayEngine(settings);
        icon = new NotifyIcon
        {
            Icon = SystemIcons.Application,
            Text = "Audio Gateway",
            ContextMenuStrip = new ContextMenuStrip(),
            Visible = true,
        };
        icon.ContextMenuStrip.Opening += (_, e) => { BuildMenu(); e.Cancel = false; };

        debounce.Tick += (_, _) => { debounce.Stop(); _ = RefreshAsync(); };
        engine.RouteFailed += () => ui.Post(_ => QueueRefresh(), null);
        watcher = watcherDevices.CreateNotificationClient(true);
        watcher.DeviceStateChanged += (_, _) => QueueRefresh();
        watcher.DeviceAdded += (_, _) => QueueRefresh();
        watcher.DeviceRemoved += (_, _) => QueueRefresh();

        var ok = hotkeys.Register(settings.SpeakerHotkey, () => Next(speaker: true));
        ok &= hotkeys.Register(settings.MicHotkey, () => Next(speaker: false));
        if (!ok) Notify(T("A hotkey is already in use by another app.", "Um dos atalhos já está em uso por outro programa."));

        _ = RefreshAsync();
    }

    private void QueueRefresh()
    {
        debounce.Stop();
        debounce.Start();
    }

    /// <summary>Audio work runs off the UI thread; overlapping requests collapse into one more pass.</summary>
    private async Task RefreshAsync(Action? done = null)
    {
        if (busy) { pending = true; return; }
        busy = true;
        try
        {
            do
            {
                pending = false;
                state = await Task.Run(engine.Refresh);
            } while (pending);
            icon.Text = Shorten($"{NameOf(state.Speakers, state.ActiveSpeakerId)} | {NameOf(state.Mics, state.ActiveMicId)}");
            if ((state.SpeakerError ?? state.MicError) is { } error) Notify(error);
            else done?.Invoke();
        }
        catch (Exception e)
        {
            Notify(e.Message);
        }
        finally
        {
            busy = false;
        }
    }

    private void Next(bool speaker)
    {
        if (state is null) return;
        var all = speaker ? state.Speakers : state.Mics;
        var list = all.Where(d => !settings.Excluded.Contains(d.Id)).ToList();
        if (list.Count == 0) return;
        var current = speaker ? settings.SpeakerId ?? state.ActiveSpeakerId : settings.MicId ?? state.ActiveMicId;
        Select(speaker, list[(list.FindIndex(d => d.Id == current) + 1) % list.Count]);
    }

    private void Select(bool speaker, DeviceInfo device)
    {
        if (speaker) settings.SpeakerId = device.Id; else settings.MicId = device.Id;
        SaveAndRefresh(() => Notify((speaker ? T("Speaker: ", "Alto-falante: ") : T("Microphone: ", "Microfone: ")) + device.Name));
    }

    private void SaveAndRefresh(Action? done = null)
    {
        settings.Save(settingsPath);
        _ = RefreshAsync(done);
    }

    private void BuildMenu()
    {
        var items = icon.ContextMenuStrip!.Items;
        items.Clear();
        if (state is { } s)
        {
            AddDevices(items, T("Speakers", "Alto-falantes"), s.Speakers, s.ActiveSpeakerId, d => Select(true, d));
            AddDevices(items, T("Microphones", "Microfones"), s.Mics, s.ActiveMicId, d => Select(false, d));

            var skip = new ToolStripMenuItem(T("Used by the hotkeys", "Usados pelos atalhos"));
            foreach (var d in s.Speakers.Concat(s.Mics))
                skip.DropDownItems.Add(Item(d.Name, !settings.Excluded.Contains(d.Id), () =>
                {
                    if (!settings.Excluded.Remove(d.Id)) settings.Excluded.Add(d.Id);
                    settings.Save(settingsPath);
                }));
            items.Add(skip);

            items.Add(Picker(T("Virtual speaker", "Alto-falante virtual"), s.Outputs, s.VirtualSpeakerId, s.VirtualMicId, d => settings.VirtualSpeakerId = d.Id));
            items.Add(Picker(T("Virtual microphone cable", "Cabo do microfone virtual"), s.Outputs, s.VirtualMicId, s.VirtualSpeakerId, d => settings.VirtualMicId = d.Id));
            items.Add(new ToolStripSeparator());
        }
        items.Add(Item(T("Exit", "Sair"), false, ExitThread));
    }

    private static void AddDevices(ToolStripItemCollection items, string title, IReadOnlyList<DeviceInfo> list, string? active, Action<DeviceInfo> pick)
    {
        items.Add(new ToolStripMenuItem(title) { Enabled = false });
        foreach (var d in list) items.Add(Item(d.Name, d.Id == active, () => pick(d)));
        items.Add(new ToolStripSeparator());
    }

    private ToolStripMenuItem Picker(string title, IReadOnlyList<DeviceInfo> list, string? active, string? taken, Action<DeviceInfo> set)
    {
        var menu = new ToolStripMenuItem(active is null ? title + T(" (not set)", " (não definido)") : title);
        foreach (var d in list.Where(d => d.Id != taken))
            menu.DropDownItems.Add(Item(d.Name, d.Id == active, () => { set(d); SaveAndRefresh(); }));
        return menu;
    }

    private static ToolStripMenuItem Item(string text, bool check, Action click)
    {
        var item = new ToolStripMenuItem(text) { Checked = check };
        item.Click += (_, _) => click();
        return item;
    }

    private static string NameOf(IReadOnlyList<DeviceInfo> list, string? id) => list.FirstOrDefault(d => d.Id == id)?.Name ?? "-";
    private static string Shorten(string text) => text.Length <= 127 ? text : text[..127];
    private void Notify(string text) => icon.ShowBalloonTip(2000, "Audio Gateway", text, ToolTipIcon.None);

    protected override void ExitThreadCore()
    {
        icon.Visible = false;
        base.ExitThreadCore();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            debounce.Dispose();
            watcher.Dispose();
            watcherDevices.Dispose();
            hotkeys.Dispose();
            engine.Dispose();
            icon.Dispose();
        }
        base.Dispose(disposing);
    }
}
