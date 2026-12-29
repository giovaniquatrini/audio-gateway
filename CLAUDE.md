# Audio Gateway

Windows tray app (C#, .NET 10, WPF) that carries audio between virtual devices, used by every app, and the real speaker and microphone. See [README.md](README.md) for what it does.

**Read [CONTRIBUTING.md](CONTRIBUTING.md) before committing.** It covers commit messages, pull requests and releases.

## Commands

```
dotnet build src/AudioGateway -c Release
dotnet test tests/AudioGateway.Tests
```

## Rules

- A `feat:` or `fix:` pushed to `main` is published to everyone within minutes. Never push without the maintainer's explicit approval.
- Never create tags, releases or version numbers by hand.
- Do not add attribution trailers, such as `Co-Authored-By`, to commits.
- The repository is public. Keep out secrets, personal paths, real device names and device IDs.
- Do not bundle the VB-Audio drivers: their license does not allow it. Link to them.
- Code, comments and documentation are in English. Text shown to users goes in `Strings.cs`, in Portuguese and English.

## Where things are

In `src/AudioGateway`:

| File | Role |
|---|---|
| `JitterBuffer.cs` | Buffer between two device clocks; decides latency, and applies mute and volume |
| `AudioRoute.cs` | One route: captures from a device and plays on another |
| `GatewayEngine.cs` | Owns both routes; lists devices and reacts when they come and go |
| `GatewayController.cs` | Everything the user can do; used by the windows, tray and hotkeys |
| `Settings.cs` | Settings file, including the portable mode |
| `MainWindow`, `Flyout`, `TrayIcon` | Full window, quick panel and tray icon |
| `Theme.xaml` | Colors and control styles |

`build/` has the version, package and installer scripts. `.github/workflows/release.yml` runs them.

## Good to know

- The buffer targets 15 ms of audio and trims above 50 ms (constants in `AudioRoute.cs`). Tests with 10 and 25 ms caused audible gaps, so measure before lowering it.
- Virtual devices must never be offered as the real speaker or microphone, or the sound loops.
- The virtual speaker ignores its own Windows volume and mute: loopback capture hears full volume. The speaker route reads them and applies them in `JitterBuffer.Gain`. The real speaker's volume is never touched.
- If the app stops, every program using the virtual devices goes silent. A route that breaks while playing is reopened after 400 ms; one that cannot open waits for a device change or a new selection. Neither may crash the app.
- The default mute key, Play/Pause, stops working for music while the app is running. This is intentional.
