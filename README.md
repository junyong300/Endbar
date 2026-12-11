# Endbar

Endbar is a customizable desktop dock with compact widgets for Windows 11 and macOS. It is built
with .NET 9, WPF on Windows, and Avalonia on macOS.

> **Early release:** the shell and core widgets are usable, but some Windows integrations are still
> visual previews or have limited data sources. Review [Data and limitations](#data-and-limitations)
> before relying on any account, market, or productivity figures.

## Features

- **Island shell (Windows, macOS, Linux):** a Notchy-style Dynamic Island at the top of the
  screen — hover to expand, click to pin, and it morphs between Home, AI usage, Now playing,
  Focus, Clipboard, Notes, Calendar, File shelf, System, Apps and widgets. See
  [docs/ISLAND.md](docs/ISLAND.md).
- **AI usage drop alerts:** when a quota window falls, the island shows the old and new value, the
  delta and the bar animating down, plus the reset countdown.
- Dock placement on four screen edges, appearance settings, auto-hide, and hover magnification.
- Widget picker with resize, reorder, and per-widget settings.
- System, clock, calendar, notes, task, timer, media, and supported AI usage widgets.
- Command palette (`Ctrl+Alt+K`), clipboard history, file shelf, window snapping and island HUDs.
- iCal feeds and local account readers for supported AI tools.
- macOS menu bar controls and Apple Silicon and Intel builds.

See [Endbar.Mac/README.md](Endbar.Mac/README.md) for macOS setup and its supported integrations.

## Build

Requirements: .NET 9 SDK. Build the Windows app on Windows:

```powershell
dotnet build Endbar.Windows/Endbar.Windows.csproj -c Release
```

Create the two release downloads (one Windows x64 archive and one universal macOS archive):

```powershell
powershell -ExecutionPolicy Bypass -File tools/package-release.ps1
```

The archives are written to `dist/release/`. The Windows archive is self-contained. The macOS
archive includes both Apple Silicon and Intel app bundles, with one installer and launcher.
The GitHub Actions workflow attaches those two ZIPs when a GitHub Release is published.
GitHub-built release binaries embed the stable `latest.json` URL, so updates work without setting
anything in the app. Local builds can use **Settings → Updates → Update source** to override it.
The manifest is built from `CHANGELOG.md`; the app uses it for update detection, verified downloads,
and the What's New notes.

To build only the macOS archive, run `pwsh -File Endbar.Mac/tools/pack-mac.ps1`.

## Data and limitations

- Windows system readings, media sessions, iCal feeds, notes and to-dos use local OS or user data.
- Claude and ChatGPT usage depend on supported local sign-in data. OpenCode Go and Gemini require
  their respective local credentials or CLI setup. Missing data should be treated as unavailable.
- Widgets without implemented live sources are excluded from the picker. Weather, finance, social,
  currency, stock, crypto, and provider analytics are not currently available.
- Screen Time measures only foreground app time since the app started. Weekly totals, web usage,
  and historical comparisons are not available.
- The macOS feature set is smaller than Windows and some controls require macOS Automation
  permission. Its bundles are ad-hoc signed and not notarized.
- Endbar stores its settings and local data under the current user's application-data folder. It
  reads local credentials only for explicitly supported account integrations.

## Development

Set `ENDBAR_DATA_DIR` to a scratch directory when running a development build. This keeps test or
preview data separate from the normal user profile.

## License

See [LICENSE](LICENSE).
