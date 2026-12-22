using System.Windows.Controls;

namespace AudioGateway;

public sealed record DeviceRow(DeviceInfo Device)
{
    // Windows names devices "Kind (Product)"; the product is what tells them apart.
    private readonly int open = Device.Name.EndsWith(')') ? Device.Name.IndexOf(" (", StringComparison.Ordinal) : -1;

    public string FullName => Device.Name;
    public string Title => open > 0 ? Device.Name[(open + 2)..^1] : Device.Name;
    public string Kind => open > 0 ? Device.Name[..open] : "";

    /// <summary>Character in the Segoe MDL2 Assets font.</summary>
    public string Glyph => Device.Kind switch
    {
        DeviceKind.Headphones => "\uE7F6",
        DeviceKind.Headset => "\uE95B",
        DeviceKind.Display => "\uE7F4",
        DeviceKind.Microphone => "\uE720",
        _ => "\uE7F5",
    };
}

/// <summary>List of devices where choosing a row switches to it.</summary>
public sealed class DeviceList : ListBox
{
    private bool updating;

    public event Action<DeviceInfo>? Picked;

    public void Update(IReadOnlyList<DeviceInfo> devices, string? activeId)
    {
        updating = true;
        var rows = devices.Select(d => new DeviceRow(d)).ToList();
        if (ItemsSource is not List<DeviceRow> old || !old.SequenceEqual(rows)) ItemsSource = rows;
        SelectedItem = rows.FirstOrDefault(r => r.Device.Id == activeId);
        updating = false;
    }

    protected override void OnSelectionChanged(SelectionChangedEventArgs e)
    {
        base.OnSelectionChanged(e);
        if (!updating && SelectedItem is DeviceRow row) Picked?.Invoke(row.Device);
    }
}
