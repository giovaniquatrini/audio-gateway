using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;

namespace AudioGateway;

public sealed record DeviceRow(DeviceInfo Device)
{
    // Windows names devices "Kind (Product)"; the product is what tells them apart.
    private readonly int open = Device.Name.EndsWith(')') ? Device.Name.IndexOf(" (", StringComparison.Ordinal) : -1;

    public string FullName => Device.Name;
    public string Title => open > 0 ? Device.Name[(open + 2)..^1] : Device.Name;
    public string Kind => open > 0 ? Device.Name[..open] : "";
}

public partial class DevicePanel : UserControl
{
    private bool updating;
    private double level;

    public DevicePanel() => InitializeComponent();

    public event Action<DeviceInfo>? Picked;

    public void SetHeader(string title, string glyph)
    {
        Title.Text = title;
        Glyph.Text = glyph;
        AutomationProperties.SetName(List, title);
    }

    public void Update(IReadOnlyList<DeviceInfo> devices, string? activeId, string? problem, string hotkey)
    {
        updating = true;
        var rows = devices.Select(d => new DeviceRow(d)).ToList();
        if (List.ItemsSource is not List<DeviceRow> old || !old.SequenceEqual(rows)) List.ItemsSource = rows;
        List.SelectedItem = rows.FirstOrDefault(r => r.Device.Id == activeId);
        updating = false;

        HotkeyText.Text = hotkey;
        Problem.Text = problem;
        Problem.Visibility = problem is null ? Visibility.Collapsed : Visibility.Visible;
    }

    public void SetPeak(float peak)
    {
        // -60 dB to 0 dB, rising at once and falling smoothly.
        var target = peak <= 0 ? 0 : Math.Clamp(1 + 20 * Math.Log10(peak) / 60, 0, 1);
        level = Math.Max(target, level * 0.85);
        Level.Clip = new RectangleGeometry(new Rect(0, 0, Meter.ActualWidth * level, Meter.ActualHeight));
    }

    private void OnSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!updating && List.SelectedItem is DeviceRow row) Picked?.Invoke(row.Device);
    }
}
