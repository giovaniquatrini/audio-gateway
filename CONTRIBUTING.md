# Contributing to Audio Gateway

Bug reports, fixes, translations and new device icons are welcome. For a larger change, open an issue first so we can agree on the approach.

## Set up

You need Windows 10 or 11, the [.NET 10 SDK](https://dotnet.microsoft.com/download) and, to hear the result, the two virtual audio drivers listed in the [README](README.md#how-it-works).

```
dotnet run --project src/AudioGateway
dotnet test tests/AudioGateway.Tests
```

Only one copy of the app runs at a time, so close the installed one first.

## Make a change

1. Fork the repository, or create a branch if you have write access: `feat/short-name` or `fix/short-name`.
2. Keep the change focused on one thing.
3. Add or update a test when the logic can be tested without audio hardware.
4. Run the tests.
5. Try the change in the app. For audio changes, listen to a real call or some music and switch devices while it plays.

## Commit messages

The commit message decides the next version, following [Conventional Commits](https://www.conventionalcommits.org/):

| Message starts with | Use for | Version |
|---|---|---|
| `feat:` | something new for users | 0.1.0 → 0.2.0 |
| `fix:` or `perf:` | a bug fix or a speed improvement | 0.1.0 → 0.1.1 |
| `feat!:`, or `BREAKING CHANGE:` in the body | something that stops working as before | 0.1.0 → 1.0.0 |
| `docs:`, `test:`, `refactor:`, `ci:`, `chore:` | everything else | no release |

Messages are in English and describe what changes for the user: they become the release notes.

## Pull requests

- Open the pull request against `main`. The tests run automatically and must pass.
- Give it a title in the commit format above. Pull requests are squashed, and the title becomes the commit message.
- Say what changed and how you tested it. Include screenshots for interface changes.
- Do not include `dist/`, personal settings, or real device names and IDs.

## Releases

Releases are automatic, so **do not create tags or edit version numbers by hand**. When a commit reaches `main`, GitHub Actions:

1. runs the tests;
2. works out the version from the commits since the last tag (`build/next-version.ps1`);
3. builds the installer and the portable zip (`build/package.ps1`);
4. creates the tag and publishes the release.

A `feat:` or `fix:` that reaches `main` is therefore published to everyone right away.

To build the same files on your computer, install [Inno Setup 6](https://jrsoftware.org/isinfo.php) and run:

```
powershell -ExecutionPolicy Bypass -File build/package.ps1 -Version 0.0.1 -Iscc "C:\Program Files (x86)\Inno Setup 6\ISCC.exe"
```

## License

By contributing, you agree that your work is released under the [AGPL-3.0](LICENSE).
