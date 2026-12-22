using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using Forms = System.Windows.Forms;

namespace AudioGateway;

/// <summary>Small panel next to the tray icon for switching devices quickly.</summary>
public partial class Flyout : Window
{
    private readonly GatewayController controller;
    private readonly Action openWindow;
    private readonly System.Drawing.Point anchor = Forms.Cursor.Position;
    private bool closing;

    public Flyout(GatewayController controller, Action openWindow)
    {
        this.controller = controller;
        this.openWindow = openWindow;
        InitializeComponent();
        Speakers.Picked += d => controller.Select(true, d);
        Mics.Picked += d => controller.Select(false, d);
        controller.Changed += Update;
        SizeChanged += (_, _) => Place();
        Deactivated += (_, _) => Dismiss();
        PreviewKeyDown += (_, e) => { if (e.Key == Key.Escape) Dismiss(); };
        Closing += (_, _) => closing = true;
        Closed += (_, _) => controller.Changed -= Update;
        Update();
    }

    public void Dismiss()
    {
        if (!closing) Close();
    }

    private void Update()
    {
        SpeakerKeys.Text = controller.Settings.SpeakerHotkey.ToString();
        MicKeys.Text = controller.Settings.MicHotkey.ToString();
        Mute.IsChecked = controller.MicMuted;
        if (controller.State is not { } s) return;
        Speakers.Update(Quick(s.Speakers, s.ActiveSpeakerId), s.ActiveSpeakerId);
        Mics.Update(Quick(s.Mics, s.ActiveMicId), s.ActiveMicId);
    }

    /// <summary>The devices picked for quick switching, plus the one in use.</summary>
    private List<DeviceInfo> Quick(IReadOnlyList<DeviceInfo> devices, string? activeId) =>
        devices.Where(d => d.Id == activeId || !controller.Settings.Excluded.Contains(d.Id)).ToList();

    /// <summary>Sits beside the taskbar on the screen that was clicked, in physical pixels.</summary>
    private void Place()
    {
        var area = Forms.Screen.FromPoint(anchor).WorkingArea;
        var handle = new WindowInteropHelper(this).Handle;
        GetWindowRect(handle, out var r);
        int width = r.Right - r.Left, height = r.Bottom - r.Top;
        var x = Math.Clamp(anchor.X - width / 2, area.Left, Math.Max(area.Left, area.Right - width));
        var y = anchor.Y < area.Top + area.Height / 2 ? area.Top : Math.Max(area.Top, area.Bottom - height);
        SetWindowPos(handle, IntPtr.Zero, x, y, 0, 0, 0x0001 | 0x0004 | 0x0010); // keep size, order and focus
    }

    private void OnMuteChanged(object sender, RoutedEventArgs e) => controller.SetMicMuted(Mute.IsChecked == true);

    private void OnOpenWindow(object sender, RoutedEventArgs e)
    {
        Dismiss();
        openWindow();
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Rect32 { public int Left, Top, Right, Bottom; }

    [DllImport("user32.dll")]
    private static extern bool GetWindowRect(IntPtr hWnd, out Rect32 rect);

    [DllImport("user32.dll")]
    private static extern bool SetWindowPos(IntPtr hWnd, IntPtr after, int x, int y, int cx, int cy, uint flags);
}
