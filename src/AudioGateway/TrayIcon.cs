using System.Windows.Forms;

namespace AudioGateway;

public sealed class TrayIcon : IDisposable
{
    private readonly GatewayController controller;
    private readonly NotifyIcon icon;
    private readonly Action open;
    private readonly Action exit;

    public TrayIcon(GatewayController controller, Action toggleFlyout, Action open, Action exit)
    {
        this.controller = controller;
        this.open = open;
        this.exit = exit;
        icon = new NotifyIcon
        {
            Icon = System.Drawing.Icon.ExtractAssociatedIcon(Environment.ProcessPath!),
            Text = "Audio Gateway",
            ContextMenuStrip = new ContextMenuStrip(),
            Visible = true,
        };
        icon.MouseClick += (_, e) => { if (e.Button == MouseButtons.Left) toggleFlyout(); };
        icon.MouseDoubleClick += (_, e) => { if (e.Button == MouseButtons.Left) open(); };
        icon.ContextMenuStrip.Opening += (_, e) => { BuildMenu(); e.Cancel = false; };
        controller.Message += text => icon.ShowBalloonTip(2000, "Audio Gateway", text, ToolTipIcon.None);
        controller.Changed += UpdateText;
    }

    private void UpdateText()
    {
        if (controller.State is not { } s) return;
        var text = $"{NameOf(s.Speakers, s.ActiveSpeakerId)} | {NameOf(s.Mics, s.ActiveMicId)}";
        icon.Text = text.Length <= 127 ? text : text[..127];
    }

    private void BuildMenu()
    {
        var items = icon.ContextMenuStrip!.Items;
        items.Clear();
        items.Add(Item(Strings.Open, false, open));
        items.Add(new ToolStripSeparator());
        if (controller.State is { } s)
        {
            AddDevices(items, Strings.Speaker, s.Speakers, s.ActiveSpeakerId, speaker: true);
            AddDevices(items, Strings.Microphone, s.Mics, s.ActiveMicId, speaker: false);
        }
        items.Add(Item(Strings.Exit, false, exit));
    }

    private void AddDevices(ToolStripItemCollection items, string title, IReadOnlyList<DeviceInfo> list, string? active, bool speaker)
    {
        items.Add(new ToolStripMenuItem(title) { Enabled = false });
        foreach (var d in list) items.Add(Item(d.Name, d.Id == active, () => controller.Select(speaker, d)));
        items.Add(new ToolStripSeparator());
    }

    private static ToolStripMenuItem Item(string text, bool check, Action click)
    {
        var item = new ToolStripMenuItem(text) { Checked = check };
        item.Click += (_, _) => click();
        return item;
    }

    private static string NameOf(IReadOnlyList<DeviceInfo> list, string? id) => list.FirstOrDefault(d => d.Id == id)?.Name ?? "-";

    public void Dispose()
    {
        icon.Visible = false;
        icon.Dispose();
    }
}
