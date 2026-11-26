# endbar — build contract & reference

A Windows 11 smart dock (taskbar replacement) rebuilt to match **endbar.xyz** exactly:
same widgets, same layout, same glass styles, same animations.

Stack: **.NET 9 / WPF** (`Endbar/Endbar.csproj`). No Electron, no web view.

```
dotnet build -v q --nologo                      # build
dotnet run -- --render out.png --style black --widgets clock,cpu --width 900 --scale 3
                                                # headless render of the dock to PNG (verify your widget)
dotnet run                                       # run the real app (dock appears at the bottom edge)
```

Reference images (open them with your image tool):
`assets_raw/<widget>-dark-*.webp` and `assets_raw/<widget>-light-*.webp` — the real product renders.
`assets_raw/dock-theme-{black,white,liquid-glass,ios-glass,midnight}-*.webp` — the five dock styles.

---

## 1. The widget contract

Every widget is a WPF `UserControl` deriving from `Endbar.UI.Widgets.WidgetBase`.

```csharp
namespace Endbar.UI.Widgets;

public sealed class TimerWidget : WidgetBase
{
    public override string Id => "timer";              // registry id (see the table below)
    public override string Category => "productivity"; // see the table below
    public override string DisplayName => "Timer";
    public override double Aspect => 2.97;             // width / height, from the table below

    public override bool Chrome => true;    // false = you paint your own background (rings, photos)
    public override Color? Tint => Color.FromRgb(0x0A,0x84,0xFF);  // used by the "Clear" style
    public override double Radius => 10;    // card corner radius (design px)

    public TimerWidget()
    {
        Content = Ui.Row(4, /* ... */);     // build the visual tree here
    }

    public override void OnTick(AppRuntime rt) { /* called ~1/s - update your visuals */ }

    public override FrameworkElement? CreateCard() => new TimerCard(); // optional big panel
    public override double CardWidth => 340;
}
```

Register it in **your own** partial file (the method names are already declared):

```csharp
namespace Endbar.UI.Widgets;

public static partial class WidgetCatalog
{
    static partial void RegisterProductivity(WidgetRegistry r)
    {
        r.Register(() => new TimerWidget());
        // ...
    }
}
```

**Sizing:** the control is authored at **Height = 44 design px, Width = Aspect × 44**.
The dock hosts it inside a `Viewbox`, so everything scales to S/M/L dock sizes — never hardcode
anything larger than 44 px. Font sizes measured off the reference renders map 1:1 if you divide
the reference pixel size by ~3.5 (reference images are 154 px tall; 154 / 44 = 3.5).

Typical numbers at 44 px design height:
| element | size |
|---|---|
| card padding | 6–7 px |
| small label ("Net revenue", "Session") | 6.2–6.8 px, Medium |
| secondary line / reset time | 5.8–6.4 px |
| big value | 11–16 px, SemiBold |
| icon | 10–14 px |
| progress bar height | 2.4–3 px |
| track colour | `Lb.Track` |

**Colours:** only ever use `Theme.Brush("…")` / `Ui.A(color, alpha)` so all six styles retheme live.

| key | use |
|---|---|
| `Lb.Text` `Lb.Text2` `Lb.Text3` | primary / secondary / tertiary text |
| `Lb.Card` `Lb.Line` `Lb.Track` | card fill, hairline, bar track |
| `Lb.Accent` | user accent colour |
| `Lb.Green` `Lb.Red` `Lb.Orange` `Lb.Yellow` `Lb.Blue` `Lb.Pink` `Lb.Purple` `Lb.Teal` `Lb.Indigo` | fixed accents |

Semantic colour conventions from the product: money/positive = `Lb.Green`, negative = `Lb.Red`,
focus/timer = `Lb.Red`+`Lb.Blue`, weather = `Lb.Yellow`, CPU = `Lb.Teal`, RAM = `Lb.Blue`,
battery = `Lb.Green` (or `Lb.Red` under 20%).

**Building UI:** prefer the helpers in `Endbar.UI.Ui` (`Ui.Text`, `Ui.Num`, `Ui.Row`, `Ui.Col`,
`Ui.Round`, `Ui.Pill`, `Ui.A`, `Ui.Grad`) and the custom controls in `Endbar.UI.Controls`:
`Ring` (circular progress), `Sparkline` (filled line chart), `BarChart`, `DotMatrix`,
`SegmentDigits` (seven-segment), `Marquee`. `Fmt` has `Money`/`Number`/`Bytes`/`Speed`/
`Duration`/`Clock`/`Relative` formatters.

**Data:** read from `AppRuntime.I` (`System`, `Media`, `Toggles`, `ScreenTime`, `Todos`,
`Settings`, `Now`) and `WeatherStore.I`, `AiLimitsStore.I`, `AppsService.I`, `SettingsStore.Current`.
If your widget needs data that does not exist yet, create a small store class **in your own folder**
(singleton, seeded sample values like the reference renders, real data where cheap) and use it.
Never edit another family's files.

**Cards:** `CreateCard()` returns the panel that opens when the widget is clicked. Cards are real
app-sized panels (like the reference: Quick Toggles list, Storage breakdown, Screen Time chart,
Temperature sensors, Bluetooth). Style: no background (the host paints `Lb.Panel` + 16 px radius),
`Padding = 14`, width `CardWidth` (default 340), sections separated by 1 px `Lb.Line`.
Look at the video frames `video/hi/t108.jpg` (Bluetooth), `t114.jpg` (Quick Toggles),
`t120.jpg` (Screen Time), `t060.jpg` (Storage), `t084.jpg` (Temperature) for exactly how cards look.

**Rules**
- One file per widget (or a few tightly related ones) in your own folder: `UI/Widgets/<Family>/`.
- Register only through your assigned partial method(s).
- Never edit `DockBar.cs`, `DockWindow.*`, `WidgetRegistry.cs`, `WidgetBase.cs`, `Theme.cs`,
  `Settings.cs`, `Primitives.cs`, `Ui.cs` — ask the Lead instead.
- Keep it cheap: `OnTick` runs once a second for every widget on the dock. No timers of your own,
  no file I/O, no network in `OnTick`.
- Your widgets must never throw: wrap risky work in try/catch.
- Build often. If `dotnet build` reports a file lock, wait a second and retry (other agents build too).

---

## 2. Widget table (id · name · category · aspect)

Category ids: `ai`, `productivity`, `system`, `apps`, `media`, `analytics`, `social`, `stocks`,
`finance`, `weather`, `online`, `clocks`.

### AI (`ai`)
| id | name | aspect |
|---|---|---|
| ai-limits | AI Limits | 4.67 |
| claude-usage | Claude Usage | 2.74 |
| claude-plan-usage | Claude Plan Usage | 5.07 |
| chatgpt-usage | ChatGPT Usage | 4.58 |
| gemini-usage | Gemini Usage (Antigravity CLI quota) | 4.58 |
| grok-usage | Grok Usage | 4.58 |
| deepseek-balance | DeepSeek Balance | 4.58 |
| glm-usage | GLM Usage | 4.58 |
| opencode-usage | OpenCode Usage | 2.83 |
| opencode-plan-usage | OpenCode Plan Usage | 4.53 |
| cursor-usage | Cursor Usage | 4.58 |

### Productivity (`productivity`)
| id | name | aspect |
|---|---|---|
| day-timeline | Day Timeline | 5.21 |
| screen-time | Screen Time | 3.71 |
| pomodoro | Pomodoro | 3.16 |
| timer | Timer | 2.97 |
| stopwatch | Stopwatch | 3.14 |
| todos | Todos | 3.57 |
| notes | Notes | 3.57 |
| calendar | Calendar | 3.99 |
| whatsapp | WhatsApp | 2.81 |
| currency | Currency | 3.57 |

### Finance (`finance`)
| id | name | aspect |
|---|---|---|
| total-revenue | Total Revenue | 2.65 |
| dodo-payments | Dodo Payments | 2.35 |
| dodo-chart | Dodo Chart | 3.12 |
| lemon-squeezy | Lemon Squeezy | 2.34 |
| lemon-squeezy-chart | Lemon Squeezy Chart | 3.12 |
| paddle | Paddle | 2.34 |
| paddle-chart | Paddle Chart | 3.12 |
| gumroad | Gumroad | 2.34 |
| gumroad-chart | Gumroad Chart | 3.12 |

### Analytics (`analytics`)
| id | name | aspect |
|---|---|---|
| search-console | Search Console | 2.62 |
| datafast-chart | DataFast Chart | 3.12 |
| plausible | Plausible | 3.69 |
| dub | Dub | 3.69 |

### Developer (`online`)
| id | name | aspect |
|---|---|---|
| resend | Resend | 3.69 |
| linear | Linear | 3.84 |
| supabase | Supabase | 3.81 |

### Social (`social`)
| id | name | aspect |
|---|---|---|
| x-profile | X Profile | 2.83 |
| tiktok | TikTok | 2.83 |
| youtube | YouTube | 2.83 |
| instagram | Instagram | 2.81 |
| gmail | Gmail | 2.83 |

### Online & Mail (`online`)
| id | name | aspect |
|---|---|---|
| wallpaper-gallery | Wallpaper Gallery | 1.0 |
| github-activity | GitHub Activity | 2.67 |
| github | GitHub | 2.98 |
| github-overview | GitHub Overview | 2.83 |
| leetcode-stats | LeetCode Stats | 2.83 |

### System (`system`)
| id | name | aspect |
|---|---|---|
| top-cpu | Top CPU | 3.05 |
| top-ram | Top RAM | 3.05 |
| tray | Tray | 1.0 |
| language | Language | 1.0 |
| temperature | Temperature | 2.93 |
| cpu | CPU | 1.0 |
| ram | RAM | 1.0 |
| network | Network | 2.96 |
| battery | Battery | 1.0 |
| battery-ring | Battery Ring | 1.0 |
| battery-core | Battery Core | 1.0 |
| battery-dots | Battery Dots | 1.0 |
| battery-gauge | Battery Gauge | 1.0 |
| quick-toggles | Quick Toggles | 4.34 |
| brightness | Brightness | 3.67 |
| theme-toggle | Theme Toggle | 1.12 |
| do-not-disturb | Do Not Disturb | 1.0 |
| notifications | Notifications | 1.0 |
| show-desktop | Show Desktop | 1.0 |
| keyboard | Keyboard | 1.0 |
| month-progress | Month Progress | 2.06 |
| day-progress | Day Progress | 2.39 |
| year-progress | Year Progress | 2.36 |
| storage | Storage | 2.34 |

### Media & Audio (`media`)
| id | name | aspect |
|---|---|---|
| now-playing | Now Playing | 4.67 |
| now-playing-2 | Now Playing (compact) | 4.53 |
| now-playing-mini | Now Playing Mini | 1.0 |
| now-playing-bar | Now Playing Bar | 4.83 |
| audio-output | Audio Output | 3.67 |
| microphone | Microphone | 1.75 |

### Apps & Files (`apps`)
| id | name | aspect |
|---|---|---|
| apps | Apps | 5.43 |
| recently-opened | Recently Opened | 1.75 |
| recycle-bin | Recycle Bin | 1.0 |
| search | Search | 3.64 |
| commands | Commands | 3.78 |
| screenshot-capture | Screenshot Capture | 2.29 |

### Weather (`weather`)
| id | name | aspect |
|---|---|---|
| weather | Weather | 1.90 |
| weather-details | Weather Details | 3.34 |
| today-and-forecast | Today & Forecast | 3.99 |
| weather-status | Weather Status | 3.49 |
| hourly | Hourly | 4.17 |
| sunrise-and-sunset | Sunrise & Sunset | 3.04 |
| 7-days | 7 Days | 4.53 |

### Stocks (`stocks`)
| id | name | aspect |
|---|---|---|
| stock | Stock | 2.58 |
| stock-chart | Stock Chart | 3.04 |
| stock-watchlist | Stock Watchlist | 4.23 |
| crypto | Crypto | 3.58 |
| metric | Metric | 3.21 |

### Clocks (`clocks`)
| id | name | aspect |
|---|---|---|
| clock | Clock | 2.24 |
| flip-clock | Flip Clock | 2.51 |
| world-clocks | World Clocks | 2.56 |
| world-time | World Time | 3.57 |
| today | Today | 3.09 |
| date | Date | 3.04 |
| day-number | Day Number | 1.0 |
| analog-minimal | Analog Minimal | 1.0 |
| analog-classic | Analog Classic | 1.0 |
| segment-clock | Segment Clock | 2.68 |
| clock-and-weather | Clock & Weather | 1.0 |

---

## 3. Cards the product has (build these too)

| card | owner | what it shows (from the demo video / site) |
|---|---|---|
| Widgets picker | Lead | every widget tile, categories, search |
| Settings | Lead | Appearance, Dock, Widgets, Calendars, Automations, Accounts, About |
| Quick Toggles | system | switch list: Wi-Fi, Bluetooth, Hotspot, Airplane, Night light, Microphone, Camera, Keep awake, Desktop icons, Display mode, Energy saver, Do not disturb |
| Storage | files | drive selector, usage segments by category, free space, "See what fills your drive" |
| Temperature | system | current °C, sensor list with bars, 10-minute chart, CPU/RAM load |
| Screen Time | productivity | today/week toggle, hourly bars, app list with times |
| Audio Output | media | volume slider (iOS control-centre style), per-app mixer, output checklist |
| Bluetooth | system | toggle, paired devices with battery |
| Calendar | productivity | month grid + agenda (Google/Outlook/iCloud + renewals/payouts) |
| Now Playing | media | big art, seek bar, controls |
| AI usage | ai | per-limit chart through the window + reset time |
| Weather | weather | hourly + 7-day forecast |
| Todos / Notes / Timer / Pomodoro / Stopwatch | productivity | list / editor / duration editor / rounds / laps |
