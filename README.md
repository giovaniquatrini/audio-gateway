# Audio Gateway

Apps use one virtual speaker and one virtual microphone. Audio Gateway passes the sound to and from the real devices, and you switch those with a hotkey, without touching each app's settings.

> Early version. Windows 10 and 11.

<p align="center"><img src="docs/images/window.png" width="720" alt="Audio Gateway window with the list of speakers and microphones"></p>

| Quick panel, one click on the tray icon | Choose an icon for each device |
|:---:|:---:|
| <img src="docs/images/panel.png" width="300" alt="Quick panel for switching speaker and microphone"> | <img src="docs/images/icons.png" width="440" alt="Icon library in the settings"> |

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

## Contributing

See [CONTRIBUTING.md](CONTRIBUTING.md) for how to set up the project, write commits, open pull requests and how releases work.

## License

[AGPL-3.0](LICENSE)
