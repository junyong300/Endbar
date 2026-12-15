# Changelog

All notable changes to Endbar. The updater reads this file to build `latest.json`, so keep the
`## <version>` headings machine-readable.

## 1.5.11 — 2026-12-15

- **Resolution, work-area and DPI changes are picked up.** The island listens for
  DisplaySettingsChanged and the WPF display parameters, then re-places itself under the new top
  edge and republishes its shape instead of staying where the old display put it.
- **Hover only triggers on the island itself.** The window has to be as tall as the open panel, so
  its rectangle is not the hot zone any more: a point over the pill is hit-tested against the
  island's actual body, and resting there for 300 ms opens it. Moving the cursor across the empty
  space under the pill - or past it on the way to a browser tab - no longer pops the panel open.
## 1.5.10 — 2026-12-14

- **The usage-drop card no longer overlaps what is under it.** The pill or panel fades out before
  the card appears, and the AI usage page fades in only after the card has gone. The tab icons no
  longer show faintly behind the card or the volume and brightness HUD.
- The collapsed pill shows short bars for up to ten AI quota windows.
- The open and close zoom is slower and steadier, system readings no longer run on the UI thread,
  and the panel has no square corners showing.
- Claude usage keeps the last official reading when a request fails or is throttled, instead of
  showing an estimate that could read "0% left" right after a reset.

## 1.5.9 — 2026-12-13

- **Fixed the AI rows pairing a percentage with another window's reset time.** Building the list
  read each provider's snapshot property by property, so a poll landing mid-build could take the
  percentage from one snapshot and the reset time from the next. That is how a row could read
  "0% left, resets in 4h" while the provider itself reported a fresh window. Each provider is now
  read once per build.
## 1.5.8 — 2026-12-13

- **Fresh numbers when you look.** Opening the AI tab now forces a read from every provider, the
  tab shows how old the reading is ("live", "updated 3m ago"), and there is a refresh button. The
  readers throttle to ~2 minutes, so the panel used to show a snapshot that could disagree with the
  provider's own page right after a reset (e.g. Claude reporting 0% left while its site said 72%
  used).
- Fixed the collapsed pill bleeding through the expanded panel (the panel now has an opaque plate,
  so the two layers never show through each other while they cross-fade).
## 1.5.7 — 2026-12-12

- The collapsed pill shows **quota**, not the current track: the most recently changed AI window
  with its percentage (e.g. "Claude · 81% left"). Media stays on the Now playing tab.
- The island is **sticky once you touch it**: clicking the pill or any tab pins the panel, so it no
  longer collapses back while you read (the old behaviour collapsed it about a second after the
  pointer left). Close it with the chevron, Esc, or Ctrl+Alt+Space.
## 1.5.6 — 2026-12-12

- **The usage-drop card now follows the number you see.** Detection compares the displayed
  percentage, so in "remaining" mode draining a quota announces a fall (62% left → 55% left)
  instead of waiting for a reset. Before, it only fired when *consumed* fell, which is the
  opposite of what the bar shows in remaining mode.
- After a card is dismissed the island stays open on the **AI usage** tab, and the window that
  changed is listed first, instead of snapping back to the pill.
- The island reopens on the tab you last used instead of resetting to Home.
- Island pages hide their scrollbars (wheel still scrolls the list).
## 1.5.5 — 2026-12-12

- **Smoother island morph.** Measured frame times during expand/collapse went from 27-33 ms
  (with 16-19 dropped frames per animation) to 15-17 ms with at most 2-3 late frames. What changed:
  the drop shadow is no longer a live effect on the resizing surface (it re-rendered the whole
  panel every frame), the expanded panel keeps its final size so the width animation no longer
  re-measures and re-wraps every label and card each frame, the window region is published once
  per morph instead of on every growth step, and the springs are snappier (expand ~0.35 s).
- Fixed the collapsed pill showing the tab strip when a long track title made it almost as wide as
  the panel: the panel is now revealed by height, not by width.
## 1.5.4 — 2026-12-11

- Every AI reading is now normalised to **consumed quota** inside the app. Antigravity reports
  what is *left*, and that fraction was being handled as if it were consumption, so its rows could
  invert; it is converted once, at the source, together with the widget path.
- Result: the *used / remaining* setting is the only thing that decides the wording, for every
  provider and every surface (island rows, Home tile, drop card, dock tiles). No provider reports
  a different unit any more.
- Wording made explicit where it was implicit: the Home AI tile shows the provider and the unit
  ("ChatGPT · 54% left"), and the usage-drop card reads "62% left → 3% left".
## 1.5.3 — 2026-12-11

- Every AI usage bar now shares one colour across providers: **green** while the app shows quota
  **remaining**, **red** while it shows quota **used**. This covers the island's AI rows and their
  sparklines, the usage-drop card, the Home glance tile, the collapsed pill meter and the dock's
  AI tiles. Provider brand colours stay only on the small brand badges.
- The colour follows the measure mode, so switching *Settings → AI → show as used/remaining*
  recolours every bar immediately.
## 1.5.2 — 2026-12-11

- The island no longer turns the scroll wheel into a volume control; scrolling over it does
  nothing, so it cannot change the volume by accident.
- Added a settings button to the island: a gear in the header, one in the Home quick actions, and
  **Accounts…** / **Settings…** in the AI tab (plus a **Set up accounts…** button when nothing is
  connected).
- Fixed the AI tab reporting a connected provider as "Not connected": the plan label now comes
  from the live account snapshot, and duplicate labels are hidden.
## 1.5.1 — 2026-12-11

- **Windows: the island shell.** Endbar can now run as an island at the top of
  the screen instead of a dock that shows everything at once. The pill expands on hover with a
  spring animation, pins on click, and morphs between pages with per-page heights.
- **AI usage drop alerts.** When a quota window falls, the island shows a card with the previous
  and new value, a delta chip, and the bar travelling down with the distance it lost drawn behind
  it. The baseline is persisted, so restarts do not re-announce a drop, and small corrections stay
  silent below the threshold you set.
- Island tabs: Home, AI usage, Now playing, Focus, Clipboard, Notes, Calendar, File shelf, System,
  Apps and the dock's own widget cards.
- Clipboard history with search, pin, copy and smart kinds; a drag-and-drop file shelf; a command
  palette on `Ctrl+Alt+K` with window snapping, monitor moves and app launches.
- Volume, brightness, charging and low-battery HUDs that slide out of the island; scroll over the
  island to change volume.
- A dedicated settings page (Shell, distance from the top, HUDs, usage alerts and threshold), a
  tray entry to swap between the island and the dock, and `--island` / `--dock` /
  `--island-expanded` launch switches.
- `--island-preview out\dir` renders every island state offscreen to PNG for visual review.
- **macOS and Linux: the island shell.** The Avalonia app now runs the same island
  surface — hover to expand, click to pin, per-page heights — with Home, AI usage, Now playing,
  Focus, Clipboard, Notes, Calendar, Shelf, Apps and System tabs, a weather tile on Home, the shared AI usage drop cards,
  volume/battery HUDs, an in-island command palette (`⌘K`) with window snapping
  (System Events on macOS, `wmctrl` on Linux), clipboard history, the file shelf and keep-awake
  (`caffeinate` / `systemd-inhibit`). Shell and island settings live in the same `settings.json`
  and are exposed under Settings → Island.
- The Avalonia project now targets `osx-arm64`, `osx-x64`, `linux-x64` and `linux-arm64`; the
  drop-detection baseline moved to `Shared/UsageWatch.cs` so both shells behave identically.
- Removed leftover third-party naming from the codebase, documentation and UI. The theme
  resource keys now use the `Eb.*` prefix, the settings and help wording is product-neutral,
  and the docs no longer reference another app.
- No behavioural changes: the island, the usage drop cards and the widgets behave exactly as in
  1.5.0.

## 1.4.1 — 2026-12-04

- Removed seeded to-do rows and reference-track/media values; idle views now show empty states.
- Removed fabricated file-browser and account metrics from the Windows widget catalog.
- Hid unfinished weather and system widgets that otherwise showed synthetic readings.
- Removed the obsolete brand-history entry and legacy data-folder migration.
- Added public build documentation, an MIT license, and Windows/macOS CI builds.

## 1.4.0 — 2026-11-26

- AI tiles now show one bar per window: 5-hour and weekly for Claude, ChatGPT and Gemini, plus
  monthly for OpenCode Go — each row labelled, metered and valued.
- Vertical dock follows the Windows widget contract (VerticalAspect / HasVerticalLayout): every
  daily widget has a deliberate portrait layout instead of being scaled down.
- Preview harness waits for the account readers, so rendered tiles show real values.

## 1.3.0 — 2026-11-26

- macOS tiles rebuilt to match the Windows dock for the widgets in daily use: CPU and Memory are
  circular ring gauges, Weather shows the large temperature with H/L range, the Clock is sized to
  the Windows tile, and the AI tiles use the Windows aspect ratios.
- Weather no longer shows numbers before a successful fetch.

## 1.2.0 — 2026-11-26

- macOS dock can show pinned app icons in front of the widgets, like the Windows dock: real bundle
  icons, running dots, click to launch, right-click to open, reveal in Finder, or keep/remove.
- Pinning uses the shared `pinned` list in settings.json, so the same entries work on both platforms
  when the app exists on each.
- Behaviour settings gained a "Show app icons in the dock" switch.

## 1.1.0 — 2026-11-26

- macOS: 16 new widgets — app launcher with real bundle icons, Storage, Top CPU, Top Memory,
  Thermal, Trash (with empty action), Downloads, Screenshot, Day/Month/Year progress, Date,
  Day Number, Sunrise and 7-day forecast.
- macOS: app list scanned from /Applications and ~/Applications; icons converted from .icns with
  sips and cached in ~/Library/Caches/Endbar/icons.
- macOS: disk, process, thermal and folder readings polled on a schedule instead of every tick.

## 1.0.1 — 2026-11-26

- macOS archive now ships both architectures (`Endbar.app` for Apple Silicon, `Endbar-x64.app` for
  Intel) and the installer picks the right one.
- macOS launcher ad-hoc signs the bundle, which is required for the kernel to run it at all, and
  reports the real reason when a launch fails.
- Fixed the zip layout: entries use `/` separators, so macOS extracts a real `.app` instead of one
  flat file.
- Added `troubleshoot.command` for diagnosing a launch failure.

## 1.0.0 — 2026-11-26

- Renamed the project to Endbar: folders, projects, namespaces and documentation.
- AI tiles can now show quota as **used** or **left** (Claude, ChatGPT, OpenCode, Gemini), with the
  wording, percentage and bar always in agreement.
- macOS build: Apple Silicon dock with 29 widgets, six styles, four edges, hover magnification,
  auto-hide, per-widget options and a menu-bar item.
- macOS: `--diagnose` prints every data source; the offscreen preview harness renders the dock,
  every popover and the settings window.
- Settings cleanup: removed dead options (icon size, app cards, album-art accent, desktop-only
  auto-hide); "Launch at startup" now really writes the per-user Run key.
- New updater: checks a published `latest.json`, shows patch notes, downloads the platform build
  and installs it on restart.

## 0.1.0 — 2026-11-20

- First packaged build of the Windows dock.





