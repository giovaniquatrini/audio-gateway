using System.IO;
using System.Windows.Forms;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace AudioGateway;

/// <param name="Modifiers">Alt 1, Ctrl 2, Shift 4, Win 8, as RegisterHotKey expects.</param>
public sealed record Hotkey(uint Modifiers, Keys Key)
{
    public override string ToString()
    {
        var parts = new List<string>();
        if ((Modifiers & 2) != 0) parts.Add("Ctrl");
        if ((Modifiers & 1) != 0) parts.Add("Alt");
        if ((Modifiers & 4) != 0) parts.Add("Shift");
        if ((Modifiers & 8) != 0) parts.Add("Win");
        parts.Add(Key == Keys.MediaPlayPause ? "Play/Pause" : Key.ToString());
        return string.Join(" + ", parts);
    }
}

public sealed class Settings
{
    private static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter<DeviceKind>() },
    };

    /// <summary>The portable version ships this file, which keeps the settings next to the app.</summary>
    public const string PortableMarker = "portable.txt";

    public static string DefaultPath => PathFor(AppContext.BaseDirectory);

    public static string PathFor(string appFolder) => Path.Combine(
        File.Exists(Path.Combine(appFolder, PortableMarker))
            ? appFolder
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "AudioGateway"),
        "settings.json");

    /// <summary>Playback endpoint that apps play to.</summary>
    public string? VirtualSpeakerId { get; set; }

    /// <summary>Playback side of the cable whose recording side apps use as microphone.</summary>
    public string? VirtualMicId { get; set; }

    public string? SpeakerId { get; set; }
    public string? MicId { get; set; }

    /// <summary>Devices left out of the tray panel and the hotkeys.</summary>
    public HashSet<string> Excluded { get; set; } = [];

    /// <summary>Icon by device name, for when Windows reports the wrong type.</summary>
    public Dictionary<string, DeviceKind> Icons { get; set; } = [];

    // Ctrl+Alt (3), next to SoundSwitch's defaults so both can run side by side.
    public Hotkey SpeakerHotkey { get; set; } = new(3, Keys.F10);
    public Hotkey MicHotkey { get; set; } = new(3, Keys.F8);
    public Hotkey MuteHotkey { get; set; } = new(0, Keys.MediaPlayPause);

    public static Settings Load(string path) =>
        File.Exists(path) ? JsonSerializer.Deserialize<Settings>(File.ReadAllText(path), Json) ?? new() : new();

    public void Save(string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var temp = path + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(this, Json));
        File.Move(temp, path, overwrite: true);
    }
}
