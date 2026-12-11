# Endbar for macOS and Linux

The Avalonia build is Endbar's cross-platform shell. It shares the portable `Endbar.Core` account
readers, settings and the island's usage-drop detector with the Windows app, so quota values, dock
styles and `settings.json` behave the same way on every platform.

It runs either the **island** (the default: a Dynamic-Island pill at the top of the screen that
expands into a tabbed panel) or the classic **dock bar**; the choice is in `settings.json` as
`"Shell"`, in the menu-bar menu, and under Settings → Island.

## What the island brings here

- Hover to expand, click to pin, per-page animated heights.
- Home (with a weather tile), AI usage, Now playing, Focus, Clipboard, Notes, Calendar, Shelf,\n  Apps and System tabs.
- AI usage drop cards (same shared detector as Windows): old → new value, delta, bar travelling
  down, reset countdown.
- Volume/battery HUDs, in-island command palette (`⌘K`) with window snapping through System
  Events (macOS, needs Accessibility permission) or `wmctrl` (Linux), keep-awake through
  `caffeinate` / `systemd-inhibit`, lock screen, clipboard history and the drag-and-drop file
  shelf.

Known gaps on this shell: no Apps tab yet, no weather tile, no brightness HUD, and no global
hotkey (the palette is `⌘K` while the island has focus).

## Run it

1. Download `Endbar-<version>-macos-universal.zip` and unzip it (Finder: double-click).
2. In Terminal, inside the unzipped folder:

   ```sh
   bash install.command      # copies to /Applications and opens it
   ```

   or, to try it without installing:

   ```sh
   bash run.command
   ```

Use `bash <script>`, **not** `./<script>`: Finder's unzip drops the executable bit, so a direct run
reports "permission denied" and `chmod` is not needed with `bash`.

The single macOS archive holds both bundles — `Endbar.app` (Apple Silicon) and `Endbar-x64.app`
(Intel) — and the script picks the one matching your Mac, clears the quarantine flag and
**ad-hoc signs** it. An
unsigned arm64 binary is refused by the kernel even after quarantine is removed, which is the
"Endbar can't be opened" / "Launchd job spawn failed" error. No Apple developer account or `sudo`
is needed.

If it still refuses:

```sh
bash troubleshoot.command
```

It prints the chip, the binary type of each bundle, the signature state and the quarantine
attributes — enough to tell an architecture mismatch from a signing problem.

The bundles are not notarized: there is no Apple Developer certificate behind them, so every build
is signed ad hoc on your machine by these scripts.

**Start at login** is a checkbox in Settings — it writes a user LaunchAgent
(`~/Library/LaunchAgents/app.endbar.dock.plist`), so no administrator rights are needed.
## What works today

| Area | State |
| --- | --- |
| Dock surface, always-on-top, no focus stealing | working |
| Dock styles (Black, White, Liquid, iOS, Midnight, Clear), accent, size, edge | working |
| Auto-hide with hover reveal (all four edges) | working |
| Vertical dock on the left/right edges (compact tile layouts) | working |
| Refits when displays are added, removed or rearranged | working |
| Per-widget options saved in `settings.json` (world clock cities) | working |
| Hover magnification with adjustable strength | working |
| Settings window: style, size, edge, accent swatches, spacing, padding, distance, widget order | working |
| Menu bar: settings, auto-hide, refresh widgets, reveal settings file, quit | working |
| Settings window and menu-bar item | working |
| Settings persisted to `~/.config/Endbar/settings.json` | working |
| Clock widget | working |
| Claude, ChatGPT, OpenCode Go and Gemini quota widgets with popover cards | working |
| Gemini quota via the Antigravity CLI (`agy -p /usage --output-format json`) | working |
| AI Limits (Claude + OpenCode) widget | working |
| Calendar widget and popover, reading the same iCal feeds | working |
| To-dos widget and popover, backed by `todos.json` | working |
| Weather | unavailable; live conditions are not wired into the widget yet |
| Now Playing widget and popover (Music / Spotify) | working, needs one Automation permission |
| Battery widget (pmset) | working |
| CPU widget (host_statistics) and Memory widget (vm_stat) | working |
| Network up/down widget (netstat counters) | working |
| Timer, Stopwatch (with laps) and Pomodoro widgets with popover controls | working |
| Notes widget with editing popover, backed by `notes.json` | working |
| Currency conversion | unavailable; no live exchange-rate source is configured |
| Analog clock, World clock widgets | working |
| Screen Time widget (IOKit idle detection) | working |
| Volume widget with slider popover (AppleScript) | working |
| Flip clock and seven-segment clock | working |
| Recent Files widget with clickable list (Downloads/Desktop/Documents) | working |
| Appearance widget (light/dark toggle via System Events) | working, needs Automation permission |
| Wi-Fi widget (network name, power toggle via `networksetup`) | working |
| Agenda widget (next three events with relative times) | working |
| Tile tooltips and a right-click dock menu | working |

## Check a build on the Mac

```sh
Endbar.app/Contents/MacOS/endbar --diagnose
```
Prints the platform, settings path and the current reading of every data source (Antigravity
per-window quota, Claude, ChatGPT, OpenCode, CPU, memory, battery, screen time, Wi-Fi, volume,
appearance, media, weather, calendar). Use it when a tile looks wrong — it shows whether the
source is unavailable or the UI is.
| Remaining Windows widgets (finance, web stats, files browser, window list) | not ported yet |
| Native macOS services (volume, brightness, Spaces, window list, app launcher) | not ported yet |

## Preview the dock without a Mac

```powershell
dotnet run --project Endbar\Endbar.Preview -c Release -- Endbar\dist\preview
```

Renders the dock offscreen through Avalonia's headless platform (all four dock styles plus the
vertical layout) into PNGs. Layout, tile widths and text clipping can be checked from any
machine — this is how the 44 px tile sizes were tuned.

Add `--zoom <widget-id>` for a 4× close-up of one tile, and `catalog.png` shows every widget
at its natural dock size in a single image.

```powershell
pwsh -File Endbar.Mac/tools/pack-mac.ps1
```

Output: `dist/release/Endbar-<version>-macos-universal.zip`.
The archive contains the Apple Silicon and Intel bundles. Pass `-NoBuild` to repackage existing
`_build/mac-arm64` and `_build/mac-x64` publishes.

The project cross-compiles for `osx-arm64`; no Mac is needed to produce the bundle,
but the GUI can only be verified on macOS.

## Notes

- Live Gemini quota needs the Antigravity CLI installed and signed in on the Mac
  (`agy` interactive sign-in). Endbar never reads your Google credentials.
- Claude/ChatGPT/OpenCode readers use the same local files as on Windows
  (`~/.claude`, `~/.codex`, `~/.local/share/opencode`).
- `LSUIElement` is set, so Endbar runs as a menu-bar accessory without a Dock icon.
