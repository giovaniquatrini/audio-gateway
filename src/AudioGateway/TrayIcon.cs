using System.Drawing;
using System.Windows.Forms;

namespace AudioGateway;

public sealed class TrayIcon : IDisposable
{
    private readonly GatewayController controller;
    private readonly NotifyIcon icon;
    private readonly Icon normal = Icon.ExtractAssociatedIcon(Environment.ProcessPath!)!;
    private readonly Icon muted;
    private readonly Action open;
    private readonly Action exit;

    public TrayIcon(GatewayController controller, Action toggleFlyout, Action open, Action exit)
    {
        this.controller = controller;
        this.open = open;
        this.exit = exit;
        muted = AddMutedBadge(normal);
        icon = new NotifyIcon
        {
            Icon = normal,
            Text = "Audio Gateway",
            ContextMenuStrip = new ContextMenuStrip(),
            Visible = true,
        };
        icon.MouseClick += (_, e) => { if (e.Button == MouseButtons.Left) toggleFlyout(); };
        icon.MouseDoubleClick += (_, e) => { if (e.Button == MouseButtons.Left) open(); };
        icon.ContextMenuStrip.Opening += (_, e) => { BuildMenu(); e.Cancel = false; };
        controller.Message += text => icon.ShowBalloonTip(2000, "Audio Gateway", text, ToolTipIcon.None);
        controller.Changed += Update;
    }

    private static Icon AddMutedBadge(Icon source)
    {
        using var bitmap = source.ToBitmap();
        using (var g = Graphics.FromImage(bitmap))
        using (var red = new SolidBrush(Color.FromArgb(255, 107, 107)))
        {
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            var size = bitmap.Width * 0.6f;
            g.FillEllipse(red, bitmap.Width - size, bitmap.Height - size, size - 1, size - 1);
        }
        // Lives as long as the app; Windows frees the handle on exit.
        return Icon.FromHandle(bitmap.GetHicon());
    }

    private void Update()
    {
        icon.Icon = controller.MicMuted ? muted : normal;
        if (controller.State is not { } s) return;
        var mic = controller.MicMuted ? Strings.MicMuted : NameOf(s.Mics, s.ActiveMicId);
        var text = $"{NameOf(s.Speakers, s.ActiveSpeakerId)} | {mic}";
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
