using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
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
        Mics.MuteChanged += controller.SetMicMuted;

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
        var speakerKeys = settings.SpeakerHotkey.ToString();
        var micKeys = settings.MicHotkey.ToString();
        updating = true;
        StartupSwitch.IsChecked = Startup.Enabled;
        updating = false;
        if (!SpeakerHotkey.IsKeyboardFocused) SpeakerHotkey.Text = speakerKeys;
        if (!MicHotkey.IsKeyboardFocused) MicHotkey.Text = micKeys;
        if (!MuteHotkey.IsKeyboardFocused) MuteHotkey.Text = settings.MuteHotkey.ToString();
        Mics.SetMuted(controller.MicMuted);
        if (controller.State is not { } s) return;

        var speakerProblem = Problem(s.VirtualSpeakerId, s.ActiveSpeakerId, s.SpeakerError, Strings.SpeakerCableMissing);
        var micProblem = Problem(s.VirtualMicId, s.ActiveMicId, s.MicError, Strings.MicCableMissing);
        Speakers.Update(s.Speakers, s.ActiveSpeakerId, speakerProblem, speakerKeys);
        Mics.Update(s.Mics, s.ActiveMicId, micProblem, micKeys);

        var ok = speakerProblem is null && micProblem is null;
        StatusDot.Fill = (Brush)FindResource(ok && !controller.MicMuted ? "Brand" : "Danger");
        StatusText.Text = !ok ? Strings.Attention : controller.MicMuted ? Strings.MicMuted : Strings.Working;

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
            };
            AutomationProperties.SetName(item, d.Name);
            item.Checked += (_, _) => controller.SetInRotation(d.Id, true);
            item.Unchecked += (_, _) => controller.SetInRotation(d.Id, false);
            var row = new DockPanel { Margin = new Thickness(0, 8, 0, 0) };
            var icon = IconPicker(d);
            DockPanel.SetDock(icon, Dock.Left);
            row.Children.Add(icon);
            row.Children.Add(item);
            Rotation.Children.Add(row);
        }
    }

    private Grid IconPicker(DeviceInfo device)
    {
        var button = new ToggleButton { Style = (Style)FindResource("IconButton"), Content = new DeviceIcon { Kind = device.Kind }, ToolTip = Strings.ChangeIcon };
        AutomationProperties.SetName(button, $"{Strings.ChangeIcon}: {device.Name}");

        var choices = new WrapPanel { Width = 7 * 42 };
        foreach (var kind in Enum.GetValues<DeviceKind>())
        {
            var choice = new Button
            {
                Style = (Style)FindResource("IconButton"),
                Content = new DeviceIcon { Kind = kind },
                ToolTip = Strings.KindName(kind),
                Margin = new Thickness(3),
                Tag = kind == device.Kind ? "selected" : null,
            };
            AutomationProperties.SetName(choice, Strings.KindName(kind));
            choice.Click += (_, _) => { button.IsChecked = false; controller.SetIcon(device, kind); };
            choices.Children.Add(choice);
        }

        var popup = new Popup
        {
            PlacementTarget = button,
            VerticalOffset = 4,
            StaysOpen = false,
            AllowsTransparency = true,
            Child = new Border
            {
                Padding = new Thickness(6),
                CornerRadius = new CornerRadius(9),
                BorderThickness = new Thickness(1),
                Background = (Brush)FindResource("Surface"),
                BorderBrush = (Brush)FindResource("Border"),
                Child = choices,
            },
        };
        popup.SetBinding(Popup.IsOpenProperty, new Binding(nameof(ToggleButton.IsChecked)) { Source = button, Mode = BindingMode.TwoWay });
        // While open, the popup handles the click that closes it; without this the button would open it again.
        button.SetBinding(IsHitTestVisibleProperty, new Binding(nameof(Popup.IsOpen)) { Source = popup, Converter = new InverseBoolean() });

        return new Grid { Margin = new Thickness(0, 0, 12, 0), Children = { button, popup } };
    }

    private sealed class InverseBoolean : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture) => !(bool)value;
        public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture) => !(bool)value;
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
        // A letter alone would be taken away from every other app; function and media keys are fine.
        var modifiers = Keyboard.Modifiers;
        if (modifiers is ModifierKeys.None or ModifierKeys.Shift && key is not ((>= Key.F1 and <= Key.F24) or (>= Key.BrowserBack and <= Key.LaunchApplication2))) return;

        var action = sender == SpeakerHotkey ? HotkeyAction.NextSpeaker : sender == MicHotkey ? HotkeyAction.NextMic : HotkeyAction.MuteMic;
        controller.SetHotkey(action, new Hotkey((uint)modifiers, (System.Windows.Forms.Keys)KeyInterop.VirtualKeyFromKey(key)));
        Keyboard.ClearFocus();
    }
}
