using System.IO;
using System.Windows.Forms;

namespace AudioGateway.Tests;

public sealed class SettingsTests : IDisposable
{
    private readonly string folder = Directory.CreateTempSubdirectory("audio-gateway-tests-").FullName;

    public void Dispose() => Directory.Delete(folder, recursive: true);

    [Fact]
    public void Settings_survive_a_save_and_load()
    {
        var path = Path.Combine(folder, "settings.json");
        new Settings
        {
            SpeakerId = "speaker",
            Excluded = ["a"],
            Icons = { ["Desk"] = DeviceKind.DeskMicrophone },
            MuteHotkey = new(3, Keys.M),
        }.Save(path);

        var loaded = Settings.Load(path);
        Assert.Equal("speaker", loaded.SpeakerId);
        Assert.Equal(["a"], loaded.Excluded);
        Assert.Equal(DeviceKind.DeskMicrophone, loaded.Icons["Desk"]);
        Assert.Equal("Ctrl + Alt + M", loaded.MuteHotkey.ToString());
    }

    [Fact]
    public void Portable_version_keeps_settings_next_to_the_app()
    {
        Assert.False(Settings.PathFor(folder).StartsWith(folder));
        File.WriteAllText(Path.Combine(folder, Settings.PortableMarker), "");
        Assert.Equal(Path.Combine(folder, "settings.json"), Settings.PathFor(folder));
    }
}
