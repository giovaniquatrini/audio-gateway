using System.IO;
using System.Windows.Forms;
using System.Text.Json;

namespace AudioGateway;

public sealed record Hotkey(uint Modifiers, Keys Key);

public sealed class Settings
{
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };

    public static string DefaultPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "AudioGateway", "settings.json");

    /// <summary>Playback endpoint that apps play to.</summary>
    public string? VirtualSpeakerId { get; set; }

    /// <summary>Playback side of the cable whose recording side apps use as microphone.</summary>
    public string? VirtualMicId { get; set; }

    public string? SpeakerId { get; set; }
    public string? MicId { get; set; }

    /// <summary>Devices skipped by the hotkeys.</summary>
    public HashSet<string> Excluded { get; set; } = [];

    // Ctrl+Alt (3), next to SoundSwitch's defaults so both can run side by side.
    public Hotkey SpeakerHotkey { get; set; } = new(3, Keys.F10);
    public Hotkey MicHotkey { get; set; } = new(3, Keys.F8);

    public static Settings Load(string path) =>
        File.Exists(path) ? JsonSerializer.Deserialize<Settings>(File.ReadAllText(path)) ?? new() : new();

    public void Save(string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var temp = path + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(this, Json));
        File.Move(temp, path, overwrite: true);
    }
}
