# Endbar Island

The island is Endbar's compact top-of-screen shell: a pill that sits at the top of the active
display, stays out of the way until you need it, and morphs into a full panel on hover.
It replaces the "show every widget at once" dock with one compact surface that grows on demand.

## Platforms

| | Windows (WPF) | macOS (Avalonia) | Linux (Avalonia) |
| --- | --- | --- | --- |
| Animated pill → panel | yes | yes | yes |
| AI usage drop cards | yes | yes | yes |
| Tabs | 11 (incl. Apps + dock widget cards) | 10 | 10 |
| Clipboard history | yes | yes | yes |
| File shelf (drop / open / reveal) | drag out supported | drop + reveal | drop + reveal |
| Command palette | `Ctrl+Alt+K` global | `⌘K` / palette glyph, in-island | same as macOS |
| Volume / battery HUD | yes | volume + battery notes | volume when readable |
| Window snap | Win32 | System Events (Accessibility permission) | `wmctrl` when installed |
| Keep awake | `SetThreadExecutionState` | `caffeinate` | `systemd-inhibit` |

Both shells read and write the same `settings.json` (`"Shell": "Island" | "Dock"`), so switching
platforms keeps the choice and the island settings.

## Run it

The island is the default shell (`Settings → Island → Show as`). To force it from a shortcut:

```powershell
endbar.exe --island            # island shell (Windows)
endbar.exe --dock              # classic edge dock
endbar.exe --island-expanded   # island, opened, for demos or screenshots
```

On macOS and Linux the same shell is chosen from the menu-bar/tray menu or `Settings → Island`,
and the retired command-line switches are not needed.

## Motion

Everything moves on one spring pump (`IslandAnimationHub`), stepped from
`CompositionTarget.Rendering`, so the motion matches the display's refresh rate (60 / 120 /
144 Hz) and costs nothing at rest — the loop stops the moment every spring settles.

| Gesture | What happens |
| --- | --- |
| Hover the pill (~85 ms) | Expands with a soft, slightly overshooting spring |
| Move away (460 ms) | Collapses back to the pill |
| Click the pill | Expands and pins |
| Click the chevron / press Esc | Collapses |
| Drag files onto the island | They land on the File Shelf |

The panel keeps a per-page height, so Home is compact and Clipboard/Notes are tall; switching
tabs animates the height rather than jumping.

## Tabs

Home, AI usage, Now playing, Focus, Clipboard, Notes, Calendar, Shelf, System, Apps, Widgets.

- **Home** — greeting, live activities (media, focus session), next events, top tasks, weather,
  screen time and the AI window with the highest usage.
- **AI usage** — one animated bar per quota window for every connected provider, with reset
  countdowns and sparklines. Every bar shares one colour: green while quota *remaining* is
  shown, red while quota *used* is; brand colours live only on the provider badges.
- **Now playing** — artwork, transport, seek, volume and a spectrum visualiser.
- **Focus** — pomodoro wheel, presets (15/25/45/60), stopwatch and timer.
- **Clipboard** — searchable history with pin, copy, delete and smart kinds (link, colour, email,
  code).
- **Notes** — quick notes list + editor.
- **Calendar** — today and tomorrow.
- **Shelf** — a drag-and-drop file shelf; drag items back out to Explorer.
- **System** — CPU/RAM/battery rings, CPU history, network, storage, top processes and toggles
  (DND, keep awake, dark mode, mute).
- **Apps** — pinned and running apps.
- **Widgets** — the dock's own widget cards, hosted inside the island.

## AI usage drop alerts

This is the headline behaviour: whenever a quota window goes **down**, the island morphs into a
notification card showing

- which provider and window it is,
- the previous value the island showed and the new one ("62% → 3%"),
- the delta chip ("−59%"),
- the bar travelling from the old fill to the new one, with the distance it lost drawn behind it,
- the reset countdown, and a "window reset" vs "usage fell" caption.

The baseline is persisted to `%APPDATA%\Endbar\island-usage.json`, so a restart does not
re-announce a drop you already saw. Small corrections below the threshold
(`Settings → Island → AI usage alerts → Smallest change`) stay silent. Cards queue up, pause
while the pointer is over them, and dismiss after ~6 s.

## HUDs

Volume, brightness, charging and low battery slide out of the island instead of the system
overlay (`Settings → Island → HUDs`). The island never changes the volume itself: no scroll
wheel binding, so scrolling over the pill is harmless.

## Command palette

`Ctrl+Alt+K` (or the search glyph on Home) opens a searchable palette with every tab, window
snap (halves, quarters, thirds, centre, maximise), monitor moves, focus actions, clipboard/shelf
maintenance, settings and app launches. `Ctrl+Alt+Space` toggles the island.

## Settings

| Setting | Meaning |
| --- | --- |
| Show as | Island or the classic dock bar |
| Distance from the top | Gap under the taskbar in DIPs |
| Volume, brightness and battery HUDs | Island HUDs on/off |
| Announce when a quota goes down | Drop alerts on/off |
| Smallest change to announce | Threshold in percentage points |

## Files and state

| File | Purpose |
| --- | --- |
| `settings.json` | Shell choice and island settings |
| `island-usage.json` | Last shown value per quota window (drop baseline) |
| `island-clipboard.json` | Clipboard history |
| `island-shelf.json` | File shelf |

## Visual QA without a window

```powershell
endbar.exe --island-preview out\dir --style black --scale 2
```

Renders every state (collapsed, each tab, a usage drop, a HUD) offscreen to PNG. This is how the
layout is checked without taking over the desktop.

## Known limits

- The island targets the display under the pointer at launch on Windows (the primary display on
  macOS/Linux); it does not follow windows between monitors while running.
- `Ctrl+Alt+K` and `Ctrl+Alt+Space` are global hotkeys on Windows only; macOS/Linux use `⌘K`
  (or the palette glyph) while the island has focus.
- On macOS/Linux the palette opens from the search glyph in the header or Cmd/Ctrl+K while the island has focus (no global hotkey).\n- macOS window snapping needs Accessibility permission for System Events; Linux snapping needs
  `wmctrl`. Both degrade silently when unavailable.
- Brightness HUDs are Windows-only: macOS and Linux have no portable brightness API wired up yet.
- The Avalonia shell ships the same drop-detection code as Windows (`Shared/UsageWatch.cs`) but
  its visual QA is compile-only so far — the Windows shell is the one exercised by
  `--island-preview`.
