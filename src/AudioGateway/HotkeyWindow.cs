using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace AudioGateway;

/// <summary>Message-only window that receives global hotkeys.</summary>
public sealed class HotkeyWindow : NativeWindow, IDisposable
{
    private const int WmHotkey = 0x0312;
    private const uint NoRepeat = 0x4000;
    private readonly Dictionary<int, Action> actions = [];

    public HotkeyWindow() => CreateHandle(new CreateParams { Parent = new IntPtr(-3) });

    public bool Register(Hotkey hotkey, Action action)
    {
        var id = actions.Count + 1;
        if (!RegisterHotKey(Handle, id, hotkey.Modifiers | NoRepeat, (uint)hotkey.Key)) return false;
        actions[id] = action;
        return true;
    }

    public void Clear()
    {
        foreach (var id in actions.Keys) UnregisterHotKey(Handle, id);
        actions.Clear();
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == WmHotkey && actions.TryGetValue((int)m.WParam, out var action)) action();
        base.WndProc(ref m);
    }

    public void Dispose()
    {
        Clear();
        DestroyHandle();
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint modifiers, uint key);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);
}
