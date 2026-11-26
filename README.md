# Endbar

A strip of live widgets for Windows 11 that sits **alongside** the Windows taskbar rather than
replacing it: AI usage limits, calendar, media, system stats, weather, clock and more. Native
.NET 9 / WPF, GPU-rendered. (It began as a recreation of endbar.xyz.)

## Run it

Build, then run it straight from `dist` — no install step:

```
dotnet publish Endbar.Windows -c Release -r win-x64 --self-contained true -o dist
dist\endbar.exe
```

**If it runs crippled** (can't save settings, can't bring other windows forward, browsers it
opens crash): `C:\Users\jyp\Projects` has picked up a Windows *Low* integrity label again (the
Codex sandbox sets it), and every exe under it inherits that. Check and reset it:

```
icacls dist\endbar.exe
icacls "C:\Users\jyp\Projects" /setintegritylevel "(OI)(CI)M" /T /C /Q
```

The first should not list `Low Mandatory Level`. The old installed copy in
`%LOCALAPPDATA%\Programs\Endbar` is no longer needed and can be deleted.

- **First start** → setup screen: Claude, OpenCode Go, Antigravity, ChatGPT, Google calendars.
  Reopen it from the tray icon › Set up accounts…, or start with `--setup`.
- **Left-click a widget** → its card opens; it closes when you click elsewhere or leave it for 4 s.
- **Drag either end of the bar** (↔ cursor) → stretch/shrink; double-click an end → auto width.
- **Unlock widgets** (right-click the bar, or the tray icon) → drag a widget to move it, drag the
  blue grip on its trailing edge to widen/shorten it, double-click the grip to reset; **Done** locks
  again. Sizes are kept per widget and per orientation (`Length` / `VerticalLength` in settings).
  Hidden widgets (Now Playing with nothing playing) show dimmed while unlocked.
- **Left/right docks**: widgets with a portrait layout (AI tiles, Now Playing, Calendar, Weather,
  clocks, CPU/RAM tops) restack for the column; the rest shrink to fit (`HasVerticalLayout` /
  `VerticalAspect` in `WidgetBase`).
- **Tray widget** (^) → opens Windows' own hidden-icons panel.
- **Now Playing** hides itself when nothing is playing.
- **Right-click the bar** → Widgets…, Settings…, Auto-hide, Lock, Quit.
- App icons + Start button are off by default (Settings › App icons) — with them on, hovering a
  running app shows Windows-style live window previews.
- Data lives in `%APPDATA%\Endbar` (copied once from the old `%APPDATA%\endbar`).
- Claude: official usage via `~/.claude/.credentials.json`; with Accounts › claude › autoRefresh
  on, Endbar renews the expired token itself (backup kept at `.credentials.json.endbar-backup`).

## What's implemented

**Shell**
- Six dock styles: Black, White, Liquid Glass, iOS Glass, Midnight, Clear (glass styles capture the
  real desktop behind the bar, blur it and tint it, live).
- Dock size S/M/L, width/length (auto / full / drag-resizable along the dock's long axis), padding,
  distance from edge, bottom/top/left/right placement with drag-to-snap, lock, auto-hide with
  hot-edge, magnification + strength, icon size, app names, window previews, 12/24-hour clock,
  seconds, launch at startup, taskbar Off/Hidden/Auto-hide.
- Window shaping (`SetWindowRgn`) so the transparent window never eats clicks; hides under
  fullscreen games/videos and comes back.
- App tiles: real Start-menu/taskbar-pin apps with real icons, running dots, click to launch,
  right-click menu, drag to reorder, macOS magnification, hover names.
- Context menus, cards and the picker all use the product's dark/light panel styling.

**Widgets** — 100+ registered across 12 categories, each authored at the dock's design size and
scaled in a Viewbox (crisp at S/M/L):
- **AI**: AI Limits, Claude Usage / Claude Plan Usage, ChatGPT, Gemini, Grok, DeepSeek Balance, GLM,
  OpenCode Usage / OpenCode Plan Usage, Cursor.
- **Productivity**: Day Timeline, Screen Time, Pomodoro, Timer, Stopwatch, Todos, Notes, Calendar,
  WhatsApp, Currency.
- **System**: Top CPU, Top RAM, Tray, Language, Temperature, CPU, RAM, VRAM, Network, five battery tiles
  (Battery, Ring, Core, Dots, Gauge), Quick Toggles, Brightness, Theme Toggle, Do Not Disturb,
  Notifications, Show Desktop, Keyboard, Month/Day/Year Progress, Storage. CPU and RAM cards rank
  the top processes; VRAM reports dedicated GPU memory in use.
- **Media & Audio**: Now Playing (4 variants), Audio Output, Microphone.
- **Apps & Files**: Apps, Recently Opened, Recycle Bin, Search, Commands, Screenshot Capture, Downloads,
  Wallpaper Gallery.
- **Analytics / Developer / Social / Online**: Search Console, DataFast, Plausible, Dub, Resend, Linear,
  Supabase, GitHub ×3, LeetCode, X, YouTube, TikTok, Instagram, Gmail.
- **Weather / Stocks / Clocks**: 7 weather tiles, Stocks/Crypto/Metric, 11 clock faces.
- Cards for the widgets that have one (Quick Toggles, Temperature, Bluetooth, Volume/Brightness,
  Notifications, Screen Time, Calendar, Todos, Notes, Timers, revenue, AI usage, weather, stocks,
  analytics, social, GitHub…).
- **Widget picker**: sidebar categories with live counts, search, size filter, live preview tiles,
  click to add/remove, updates the dock immediately.
- **Settings**: General, Appearance (style swatches + accent + icons + names), Dock (all of the above),
  Widgets (reorder/remove), Calendars (iCal feeds), Automations, Accounts (29 services with key
  fields), About (version, license activation, links).

## Real data vs demo data

- **Real**: all system widgets (CPU/RAM/network/storage/temperature/processes/battery), media
  (Windows media session, album art, transport via WinRT), audio volume/mute (CoreAudio),
  brightness, DND, keep-awake, clock/date/calendar maths, screen time, todos, notes, timers,
  app icons/launch, window/screen geometry, **ChatGPT and Claude usage**, and **OpenCode Go usage**.
- **Claude**: reads the Claude Code install on this PC — plan and account from `~/.claude.json`,
  and real token usage (session / week / top model) parsed incrementally from
  `~/.claude/projects/**/*.jsonl`. If an OAuth token exists in `~/.claude/.credentials.json`, the
  official `/api/oauth/usage` endpoint is used instead (official utilization percentages).
- **OpenCode Go**: live from `https://opencode.ai/inference/go/v1/usage` with the key in the local
  OpenCode install (`~/.local/share/opencode/auth.json`, or `OPENCODE_GO_API_KEY`) — the same
  rolling / weekly / monthly percentages the OpenCode app shows.

- **ChatGPT**: live Codex rate-limit windows from `https://chatgpt.com/backend-api/wham/usage`,
  using the read-only Codex sign-in in `~/.codex/auth.json` (or `$CODEX_HOME/auth.json`).
  Sign in to Codex once; unavailable data is shown as unavailable, never as sample percentages.
- **Seeded** (the services need keys you have not connected): revenue (Stripe/Polar/Shopify/…),
  analytics, social, GitHub/LeetCode, weather fallback, and AI providers other than ChatGPT,
  Claude and OpenCode Go. Settings › Accounts has a key field for each; the tiles have a connect card.
  Numbers are seeded from the product's reference renders so the design matches.

## Build from source

```
cd Endbar.Windows
dotnet build
dotnet run                     # run
dotnet run -- --render out.png --style black --widgets clock,cpu,ram --width 1300 --scale 3
dotnet run -- --render out.png --edge left --widgets claude-plan-usage,calendar   # vertical dock
dotnet run -- --render out.png --edit --widgets "weather,claude-plan-usage@300"    # unlocked, resized
dotnet run -- --selftest-edit  # drag/resize maths in an offscreen window, PASS/FAIL per check
dotnet run -- --render-card ai-limits --style black --scale 2.5
dotnet run -- --usage-dump     # print the Claude / OpenCode Go numbers the tiles use
cd .. && pwsh -NoProfile -File Endbar.Windows/tools/build.ps1   # snapshot build + run helper
```

Set `ENDBAR_DATA_DIR` to a scratch folder to run a copy without touching `%APPDATA%\Endbar`.

`tools/preview.ps1` builds a copy without the widget families, `tools/build.ps1` builds a full copy
(both avoid file locks when several builds run at once).

## Layout

```
Endbar/
  Core/            settings, AppRuntime, system monitor, media, calendar, todos, screen time,
                   native Win32 interop, desktop capture, accounts (Claude, OpenCode Go)
  UI/              DockWindow/DockBar/AppTile/WidgetSlot/PanelHost, theme, context menus, picker,
                   settings window, render harness
  UI/Widgets/      one folder per family (Ai, Finance, Productivity, Clocks, System, Media, Files,
                   Web, WeatherData) + Builtin placeholders
  docs/REFERENCE.md  the design/build contract used while recreating the product
```
