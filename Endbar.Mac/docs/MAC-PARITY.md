# macOS parity

What the Apple Silicon build does today, what it deliberately does not, and why.
The Windows app is the reference; this file is the contract for the port.

## Shell

| Capability | macOS build |
| --- | --- |
| Borderless, always-on-top dock that never takes focus | yes |
| Six dock styles (Black, White, Liquid, IOS, Midnight, Clear) | yes |
| Accent colour, dock size (S/M/L), spacing, padding, edge distance | yes |
| Edges: bottom, top, left, right (vertical docks use compact tiles) | yes |
| Auto-hide with hover reveal and a 3 px grab sliver | yes |
| Hover magnification with adjustable strength | yes |
| Refit on display add/remove/resize, width clamped to the working area | yes |
| Settings window, persisted to `settings.json` | yes |
| Per-widget options (e.g. world-clock cities) | yes |
| Menu-bar item, right-click dock menu, tile tooltips | yes |
| Pinned apps, window previews, Start menu, taskbar hiding | **no** — macOS owns that surface; the native Dock already launches apps |
| Reserving screen space like a taskbar | **no** — the dock floats above windows instead |

## Widgets

29 widgets are available. Windows registers 116 widget classes, but many are visual
variants of one family (five now-playing styles, six battery styles, four weather tiles).

### Ported

| Family | macOS widget(s) | Data source |
| --- | --- | --- |
| AI quota | Claude, ChatGPT, OpenCode Go, Gemini, AI Limits | local credentials/CLI, shared Core readers |
| Time | Clock, Analog, Flip, Segment, World Clock | system clock, IANA zones |
| Productivity | Calendar, Agenda, To-dos, Notes, Timer, Stopwatch, Pomodoro | iCal feeds, `todos.json`, `notes.json` |
| System | CPU, Memory, Battery, Network, Screen Time, Volume, Wi-Fi, Appearance | host_statistics, vm_stat, pmset, netstat, IOKit idle, AppleScript, networksetup |
| Media | Now Playing | Music/Spotify via AppleScript |
| Weather | Weather | Open-Meteo |
| Files | Recent Files | Downloads/Desktop/Documents scan |
| Money | Currency | bundled rate table |

### Not ported, with reasons

| Windows widgets | Why not |
| --- | --- |
| Stocks, crypto, revenue (Stripe/Paddle/Dodo/Gumroad/Lemon Squeezy), web analytics (Plausible, Datafast, Dub, Resend, Supabase, Search Console), social (GitHub, Gmail, Instagram, TikTok, YouTube, X, WhatsApp, Linear) | They render generated sample data, not live accounts. The macOS build does not show invented telemetry. Rewiring them to real APIs is a separate feature, not a port. |
| Tray, quick toggles, show desktop, keyboard layout, notifications, DND, storage, VRAM, top CPU/RAM, recycle bin, screenshot, wallpaper, search, commands | Windows shell integration with no macOS equivalent; several would need private APIs or extra helper binaries. |
| Brightness, temperature, microphone, audio-output picker | macOS exposes these through private IOKit/CoreAudio interfaces; driving them safely needs a dedicated native helper rather than `osascript`. |
| Windows-only widget variants (five now-playing, six battery, four weather, multiple dock clocks) | Visual variants collapse into one configurable widget per family. |
| Apps launcher, downloaded-files browser | Deliberately omitted: the macOS Dock launches apps, and Recent Files covers the common case. |

## Known limitations

- The bundle is unsigned. First run needs `bash run.command` (clears quarantine and sets the
  executable bit).
- Now Playing and Appearance ask for Automation permission once. Declining leaves a hint in
  the card instead of retrying.
- Screen Time measures input activity (idle < 60 s), not per-app usage.
- Gemini quota needs the Antigravity CLI (`agy`) installed and signed in.

## Verifying a build

```sh
Endbar.app/Contents/MacOS/endbar --diagnose     # every data source, one report
dotnet run --project endbar\Endbar.Preview -c Release -- endbar\dist\preview   # dock + cards + settings PNGs
```

The preview renders the dock, the catalog, every popover and the settings window offscreen, so
layout regressions are visible without a Mac.
