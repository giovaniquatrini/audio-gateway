using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;

namespace AudioGateway;

public partial class DevicePanel : UserControl
{
    private double level;

    public DevicePanel() => InitializeComponent();

    public event Action<DeviceInfo>? Picked
    {
        add => List.Picked += value;
        remove => List.Picked -= value;
    }

    public event Action<bool>? MuteChanged;

    public void SetMuted(bool muted)
    {
        Mute.Visibility = Visibility.Visible;
        Mute.IsChecked = muted;
    }

    private void OnMuteChanged(object sender, RoutedEventArgs e) => MuteChanged?.Invoke(Mute.IsChecked == true);

    public void SetHeader(string title, string glyph)
    {
        Title.Text = title;
        Glyph.Text = glyph;
        AutomationProperties.SetName(List, title);
    }

    public void Update(IReadOnlyList<DeviceInfo> devices, string? activeId, string? problem, string hotkey)
    {
        List.Update(devices, activeId);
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
}
