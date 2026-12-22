# Audio Gateway

Apps use one virtual speaker and one virtual microphone. Audio Gateway passes the sound to and from the real devices, and you switch those with a hotkey, without touching each app's settings.

> Early version. Windows 10 and 11.

## How it works

```
apps -> virtual speaker -> Audio Gateway -> real speaker
apps <- virtual microphone <- Audio Gateway <- real microphone
```

The virtual devices come from two drivers by VB-Audio, installed separately. They are donationware, not open source, and are not included here:

- [VB-CABLE](https://vb-audio.com/Cable/): virtual microphone
- [Hi-Fi Cable](https://vb-audio.com/Cable/): virtual speaker

## Download

From the [latest release](https://github.com/giovaniquatrini/audio-gateway/releases/latest):

- **`setup.exe`**: installs for your user, without administrator rights.
- **`portable.zip`**: extract it anywhere and run `AudioGateway.exe`. Settings stay in the same folder.

Neither needs .NET installed. The files are not code-signed yet, so Windows SmartScreen may show a warning.

## Use

1. Install both drivers and restart Windows.
2. In Windows sound settings, make **Hi-Fi Cable Input** the default output and **CABLE Output** the default input.
3. Run Audio Gateway and pick the real speaker and microphone.
4. In **Settings**, turn on **Start with Windows**.

Click the tray icon for the quick panel, or double-click it for the full window. Closing the window keeps the app running.

| Default hotkey | Action |
|---|---|
| Ctrl+Alt+F10 | Next speaker |
| Ctrl+Alt+F8 | Next microphone |
| Play/Pause | Mute the virtual microphone |

Settings are stored in `%APPDATA%\AudioGateway`, or next to the app in the portable version. If Audio Gateway is closed, apps using the virtual devices have no sound.

## Build

Requires the .NET 10 SDK.

```
dotnet build src/AudioGateway -c Release
dotnet test tests/AudioGateway.Tests
```

## Releases

Every push to `main` is tested. The version comes from the commit messages: `feat:` raises the minor version, `fix:` and `perf:` the patch version, and `feat!:` or `BREAKING CHANGE:` the major version. GitHub Actions then creates the tag and publishes both files. Other commits, such as `docs:`, do not create a release.

## License

[AGPL-3.0](LICENSE)
