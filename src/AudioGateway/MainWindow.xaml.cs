using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace AudioGateway;

public partial class MainWindow : Window
{
    private readonly GatewayController controller;
    private readonly DispatcherTimer meters = new(DispatcherPriority.Render) { Interval = TimeSpan.FromMilliseconds(50) };
    private bool updating;

    public MainWindow(GatewayController controller)
    {
        this.controller = controller;
        InitializeComponent();
        Speakers.SetHeader(Strings.Speaker, "\uE767");
        Mics.SetHeader(Strings.Microphone, "\uE720");
        Speakers.Picked += d => controller.Select(true, d);
        Mics.Picked += d => controller.Select(false, d);

        controller.Changed += Update;
        meters.Tick += (_, _) =>
        {
            var (speaker, mic) = controller.TakePeaks();
            Speakers.SetPeak(speaker);
            Mics.SetPeak(mic);
        };
        meters.Start();
        Closed += (_, _) =>
        {
            meters.Stop();
            controller.Changed -= Update;
            controller.ResumeHotkeys();
        };
        Update();
    }

    private void Update()
    {
        var settings = controller.Settings;
        var speakerKeys = Describe(settings.SpeakerHotkey);
        var micKeys = Describe(settings.MicHotkey);
        updating = true;
        StartupSwitch.IsChecked = Startup.Enabled;
        updating = false;
        if (!SpeakerHotkey.IsKeyboardFocused) SpeakerHotkey.Text = speakerKeys;
        if (!MicHotkey.IsKeyboardFocused) MicHotkey.Text = micKeys;
        if (controller.State is not { } s) return;

        var speakerProblem = Problem(s.VirtualSpeakerId, s.ActiveSpeakerId, s.SpeakerError, Strings.SpeakerCableMissing);
        var micProblem = Problem(s.VirtualMicId, s.ActiveMicId, s.MicError, Strings.MicCableMissing);
        Speakers.Update(s.Speakers, s.ActiveSpeakerId, speakerProblem, speakerKeys);
        Mics.Update(s.Mics, s.ActiveMicId, micProblem, micKeys);

        var ok = speakerProblem is null && micProblem is null;
        StatusDot.Fill = (Brush)FindResource(ok ? "Brand" : "Danger");
        StatusText.Text = ok ? Strings.Working : Strings.Attention;

        updating = true;
        Fill(VirtualSpeaker, s.Outputs.Where(d => d.Id != s.VirtualMicId), s.VirtualSpeakerId);
        Fill(VirtualMic, s.Outputs.Where(d => d.Id != s.VirtualSpeakerId), s.VirtualMicId);
        updating = false;

        Rotation.Children.Clear();
        foreach (var d in s.Speakers.Concat(s.Mics))
        {
            var item = new CheckBox
            {
                Style = (Style)FindResource("Switch"),
                Content = new TextBlock { Text = d.Name, FontSize = 13, TextTrimming = TextTrimming.CharacterEllipsis },
                IsChecked = !settings.Excluded.Contains(d.Id),
                Margin = new Thickness(0, 10, 0, 0),
            };
            System.Windows.Automation.AutomationProperties.SetName(item, d.Name);
            item.Checked += (_, _) => controller.SetInRotation(d.Id, true);
            item.Unchecked += (_, _) => controller.SetInRotation(d.Id, false);
            Rotation.Children.Add(item);
        }
    }

    private static string? Problem(string? cable, string? device, string? error, string cableMissing) =>
        cable is null ? cableMissing
        : device is null ? Strings.NoDevice
        : error is not null ? Strings.DeviceFailed + error
        : null;

    private static void Fill(ComboBox box, IEnumerable<DeviceInfo> devices, string? selected)
    {
        var list = devices.ToList();
        box.ItemsSource = list;
        box.SelectedItem = list.FirstOrDefault(d => d.Id == selected);
    }

    private void OnVirtualChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!updating && ((ComboBox)sender).SelectedItem is DeviceInfo device)
            controller.SetVirtual(sender == VirtualSpeaker, device);
    }

    private void OnStartupChanged(object sender, RoutedEventArgs e)
    {
        if (!updating) Startup.Enabled = StartupSwitch.IsChecked == true;
    }

    private void OnClose(object sender, RoutedEventArgs e) => Close();

    private void OnHotkeyFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        // Otherwise the current hotkeys would fire instead of being captured.
        controller.SuspendHotkeys();
        ((TextBox)sender).Text = Strings.PressKeys;
    }

    private void OnHotkeyBlur(object sender, KeyboardFocusChangedEventArgs e)
    {
        controller.ResumeHotkeys();
        Update();
    }

    private void OnHotkeyDown(object sender, KeyEventArgs e)
    {
        var key = e.Key == Key.System ? e.SystemKey : e.Key;
        if (key == Key.Tab) return;
        e.Handled = true;
        if (key == Key.Escape)
        {
            Keyboard.ClearFocus();
            return;
        }
        if (key is Key.LeftCtrl or Key.RightCtrl or Key.LeftAlt or Key.RightAlt or Key.LeftShift or Key.RightShift or Key.LWin or Key.RWin)
            return;
        // A letter alone would be taken away from every other app.
        var modifiers = Keyboard.Modifiers;
        if (modifiers is ModifierKeys.None or ModifierKeys.Shift && key is not (>= Key.F1 and <= Key.F24)) return;

        controller.SetHotkey(sender == SpeakerHotkey, new Hotkey((uint)modifiers, (System.Windows.Forms.Keys)KeyInterop.VirtualKeyFromKey(key)));
        Keyboard.ClearFocus();
    }

    private static string Describe(Hotkey hotkey)
    {
        var modifiers = (ModifierKeys)hotkey.Modifiers;
        var parts = new List<string>();
        if (modifiers.HasFlag(ModifierKeys.Control)) parts.Add("Ctrl");
        if (modifiers.HasFlag(ModifierKeys.Alt)) parts.Add("Alt");
        if (modifiers.HasFlag(ModifierKeys.Shift)) parts.Add("Shift");
        if (modifiers.HasFlag(ModifierKeys.Windows)) parts.Add("Win");
        parts.Add(hotkey.Key.ToString());
        return string.Join(" + ", parts);
    }
}
