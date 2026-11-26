# Changelog

All notable changes to Endbar. The updater reads this file to build `latest.json`, so keep the
`## <version>` headings machine-readable.

## 1.0.1 — 2026-11-26

- macOS archive now ships both architectures (`Endbar.app` for Apple Silicon, `Endbar-x64.app` for
  Intel) and the installer picks the right one.
- macOS launcher ad-hoc signs the bundle, which is required for the kernel to run it at all, and
  reports the real reason when a launch fails.
- Fixed the zip layout: entries use `/` separators, so macOS extracts a real `.app` instead of one
  flat file.
- Added `troubleshoot.command` for diagnosing a launch failure.

## 1.0.0 — 2026-11-26

- Renamed the project from LumaBar to Endbar: folders, projects, namespaces and documentation.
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

