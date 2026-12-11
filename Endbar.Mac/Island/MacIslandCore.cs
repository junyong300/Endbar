using System.Diagnostics;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using ShapePath = Avalonia.Controls.Shapes.Path;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Endbar.Core;
using Endbar.Core.Island;

namespace Endbar.Mac.Island;

// ---------------------------------------------------------------------------------------------
// Motion
// ---------------------------------------------------------------------------------------------

/// <summary>Semi-implicit spring: identical motion at 60/120/144 Hz, snaps exactly when it settles.</summary>
public sealed class Spring
{
    public double Value;
    public double Target;
    public double Velocity;
    public double Stiffness = 340;
    public double Damping = 30;

    public Spring(double value = 0) => Value = Target = value;

    public bool AtRest => Math.Abs(Target - Value) < 0.05 && Math.Abs(Velocity) < 0.7;

    public void To(double target) => Target = target;

    public void Jump(double value)
    {
        Value = Target = value;
        Velocity = 0;
    }

    public bool Step(double dt)
    {
        if (AtRest) { Value = Target; Velocity = 0; return false; }
        double remaining = Math.Clamp(dt, 0, 1.0 / 20);
        const double h = 1.0 / 480.0;
        while (remaining > 1e-9)
        {
            double step = Math.Min(h, remaining);
            double accel = -Stiffness * (Value - Target) - Damping * Velocity;
            Velocity += accel * step;
            Value += Velocity * step;
            remaining -= step;
        }
        if (AtRest) { Value = Target; Velocity = 0; return false; }
        return true;
    }
}

public interface IMacTick
{
    bool Tick(double dt);
}

/// <summary>One dispatcher pump for every island spring; stops the moment nothing moves.</summary>
public static class MacAnim
{
    private static readonly List<IMacTick> Ticks = new();
    private static readonly DispatcherTimer Timer = new() { Interval = TimeSpan.FromMilliseconds(8) };
    private static readonly Stopwatch Clock = Stopwatch.StartNew();
    private static TimeSpan _last;
    private static bool _running;

    static MacAnim() => Timer.Tick += (_, _) => Frame();

    public static void Add(IMacTick tick)
    {
        if (!Ticks.Contains(tick)) Ticks.Add(tick);
    }

    public static void Kick()
    {
        if (_running || Ticks.Count == 0) return;
        _running = true;
        _last = Clock.Elapsed;
        Timer.Start();
    }

    private static void Frame()
    {
        var now = Clock.Elapsed;
        double dt = (now - _last).TotalSeconds;
        _last = now;
        if (dt <= 0 || dt > 0.25) dt = 1.0 / 60.0;

        bool busy = false;
        foreach (var tick in Ticks.ToArray())
        {
            try { busy |= tick.Tick(dt); }
            catch { Ticks.Remove(tick); }
        }
        if (!busy)
        {
            Timer.Stop();
            _running = false;
        }
    }
}

public static class Ease
{
    public static double Clamp01(double value) => value < 0 ? 0 : value > 1 ? 1 : value;
}

// ---------------------------------------------------------------------------------------------
// Metrics
// ---------------------------------------------------------------------------------------------

public static class MacIslandMetrics
{
    public const double CollapsedHeight = 34;
    public const double CollapsedMinWidth = 176;
    public const double CollapsedMaxWidth = 330;
    public const double ExpandedWidth = 566;
    public const double ExpandedMaxHeight = 400;
    public const double NotificationWidth = 430;
    public const double NotificationHeight = 148;
    public const double HudWidth = 300;
    public const double HudHeight = 60;
    public const double Pad = 10;
    public const double ExpandedRadius = 26;
    public const double CollapsedRadius = 17;
    public const double NotificationRadius = 24;
    public const double HudRadius = 20;
    public const double HeaderHeight = 46;
}

// ---------------------------------------------------------------------------------------------
// Palette / small builders
// ---------------------------------------------------------------------------------------------

public static class MacIslandPalette
{
    public static IBrush Text => MacTheme.Brush("Eb.Text");
    public static IBrush Text2 => MacTheme.Brush("Eb.Text2");
    public static IBrush Text3 => MacTheme.Brush("Eb.Text3");
    public static IBrush Accent => MacTheme.Brush("Eb.Accent");
    public static IBrush Line => MacTheme.Brush("Eb.Line");
    public static IBrush Track => MacTheme.Brush("Eb.Track");
    public static IBrush Hover => MacTheme.Brush("Eb.Hover");
    public static IBrush Card => MacTheme.Brush("Eb.Card");
    public static IBrush Dock => MacTheme.Brush("Eb.Dock");
    public static IBrush Panel => MacTheme.Brush("Eb.Panel");
    public static IBrush Orange => MacTheme.Brush("Eb.Orange");

    public static Color AccentColor => MacTheme.Accent;

    public static Color ProviderColor(string brand) => brand switch
    {
        "claude" => Color.Parse("#D97757"),
        "chatgpt" => Color.Parse("#10A37F"),
        "gemini" => Color.Parse("#4C8BF5"),
        "grok" => Color.Parse("#B9C2D0"),
        "deepseek" => Color.Parse("#5377FF"),
        "opencode" => Color.Parse("#8B9CFF"),
        "cursor" => Color.Parse("#E6E6EA"),
        _ => MacTheme.Accent
    };

    public static IBrush ProviderBrush(string brand) => new SolidColorBrush(ProviderColor(brand));

    /// <summary>Green for "remaining", red for "used" - the colour every AI bar shares.</summary>
    public static Color MeasureColor => Color.Parse(AiMeasure.BarHex);

    public static IBrush MeasureBrush => new SolidColorBrush(MeasureColor);

    public static IBrush MeasureFill => new LinearGradientBrush
    {
        StartPoint = new RelativePoint(0, 0.5, RelativeUnit.Relative),
        EndPoint = new RelativePoint(1, 0.5, RelativeUnit.Relative),
        GradientStops =
        {
            new GradientStop(MeasureColor, 0),
            new GradientStop(Lighten(MeasureColor, 0.3), 1)
        }
    };

    public static IBrush MeasureGhost => new SolidColorBrush(Color.FromArgb(0x73, MeasureColor.R, MeasureColor.G, MeasureColor.B));

    public static IBrush ProviderFill(string brand)
    {
        var colour = ProviderColor(brand);
        return new LinearGradientBrush
        {
            StartPoint = new RelativePoint(0, 0.5, RelativeUnit.Relative),
            EndPoint = new RelativePoint(1, 0.5, RelativeUnit.Relative),
            GradientStops =
            {
                new GradientStop(colour, 0),
                new GradientStop(Lighten(colour, 0.3), 1)
            }
        };
    }

    public static Color Lighten(Color c, double amount) => Color.FromArgb(c.A,
        (byte)Math.Clamp(c.R + (255 - c.R) * amount, 0, 255),
        (byte)Math.Clamp(c.G + (255 - c.G) * amount, 0, 255),
        (byte)Math.Clamp(c.B + (255 - c.B) * amount, 0, 255));
}

public static class MacIslandUi
{
    public static TextBlock Text(string text, double size, IBrush? brush = null, FontWeight? weight = null)
    {
        var block = new TextBlock
        {
            Text = text,
            FontSize = size,
            Foreground = brush ?? MacIslandPalette.Text,
            FontWeight = weight ?? FontWeight.Normal,
            FontFamily = MacUi.TxtFont,
            TextTrimming = TextTrimming.CharacterEllipsis,
            VerticalAlignment = VerticalAlignment.Center
        };
        return block;
    }

    public static TextBlock Num(string text, double size, IBrush? brush = null)
    {
        var block = Text(text, size, brush ?? MacIslandPalette.Text, FontWeight.SemiBold);
        block.FontFamily = MacUi.NumFont;
        return block;
    }

    public static Border Chip(Control child, IBrush fill, double radius = 999, Thickness? padding = null) => new()
    {
        Background = fill,
        CornerRadius = new CornerRadius(radius),
        Padding = padding ?? new Thickness(7, 2, 7, 2),
        Child = child,
        VerticalAlignment = VerticalAlignment.Center
    };

    public static Border Surface(Control? child = null, double radius = 13, double pad = 11) => new()
    {
        Background = MacIslandPalette.Card,
        BorderBrush = MacIslandPalette.Line,
        BorderThickness = new Thickness(0.7),
        CornerRadius = new CornerRadius(radius),
        Padding = new Thickness(pad),
        Child = child
    };

    public static TextBlock Section(string text) => Text(text.ToUpperInvariant(), 9.5, MacIslandPalette.Text3, FontWeight.SemiBold);

    public static Border Icon(string data, double size, IBrush brush, double thickness = 1.4, IBrush? fill = null) => new()
    {
        Width = size,
        Height = size,
        Child = new ShapePath
        {
            Data = Geometry.Parse(data),
            Stroke = fill is null ? brush : null,
            StrokeThickness = fill is null ? thickness : 0,
            Fill = fill,
            Stretch = Stretch.Uniform,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            StrokeLineCap = PenLineCap.Round,
            StrokeJoin = PenLineJoin.Round
        }
    };

    public static Border Button(string label, IBrush fill, IBrush foreground, Action onClick, double height = 26, double padX = 12)
    {
        var border = new Border
        {
            Height = height,
            CornerRadius = new CornerRadius(height / 2),
            Background = fill,
            Padding = new Thickness(padX, 0, padX, 0),
            Child = Text(label, 11.5, foreground, FontWeight.SemiBold),
            Cursor = new Cursor(StandardCursorType.Hand),
            VerticalAlignment = VerticalAlignment.Center
        };
        border.PointerPressed += (_, e) => { e.Handled = true; onClick(); };
        return border;
    }

    public static Border RoundIcon(string glyph, Action onClick, double size = 30, double icon = 15, IBrush? wash = null, string tip = "")
    {
        var content = new Grid();
        content.Children.Add(Icon(glyph, icon, MacIslandPalette.Text));
        var border = new Border
        {
            Width = size,
            Height = size,
            CornerRadius = new CornerRadius(size / 2),
            Background = wash ?? Brushes.Transparent,
            Child = content,
            Cursor = new Cursor(StandardCursorType.Hand)
        };
        border.PointerEntered += (_, _) => border.Background = wash ?? MacIslandPalette.Hover;
        border.PointerExited += (_, _) => border.Background = wash ?? Brushes.Transparent;
        border.PointerPressed += (_, e) => { e.Handled = true; onClick(); };
        if (tip.Length > 0) ToolTip.SetTip(border, tip);
        return border;
    }
}

// ---------------------------------------------------------------------------------------------
// Controls
// ---------------------------------------------------------------------------------------------

/// <summary>Usage bar: a rounded track with a fill that eases to its value, plus a ghost trail.</summary>
public sealed class MacMeter : Grid, IMacTick
{
    private readonly Border _track;
    private readonly Border _fill;
    private readonly Border _ghost;
    private readonly Spring _value = new(0) { Stiffness = 220, Damping = 26 };
    private readonly Spring _ghostValue = new(0) { Stiffness = 120, Damping = 24 };
    private readonly Spring _ghostFade = new(0);
    private double _target;
    private IBrush _fillBrush = MacIslandPalette.Accent;

    public MacMeter(double height = 7)
    {
        Height = height;
        _track = new Border { Background = MacIslandPalette.Track, CornerRadius = new CornerRadius(height / 2) };
        _ghost = new Border { Background = Brushes.Transparent, CornerRadius = new CornerRadius(height / 2), HorizontalAlignment = HorizontalAlignment.Left };
        _fill = new Border { Background = _fillBrush, CornerRadius = new CornerRadius(height / 2), HorizontalAlignment = HorizontalAlignment.Left };
        Children.Add(_track);
        Children.Add(_ghost);
        Children.Add(_fill);
        MacAnim.Add(this);
    }

    public IBrush FillBrush
    {
        get => _fillBrush;
        set { _fillBrush = value; _fill.Background = value; }
    }

    public bool ShowGhost { get; set; } = true;

    public void Jump(double percent)
    {
        _target = percent;
        _value.Jump(percent < 0 ? 0 : percent);
        _ghostValue.Jump(percent < 0 ? 0 : percent);
        _ghostFade.Jump(0);
        Layout();
    }

    public void Present(double percent, double? from = null)
    {
        if (from is { } start && Math.Abs(start - percent) > 0.4)
        {
            _value.Jump(start);
            _ghostValue.Jump(start);
            _ghostFade.Jump(1);
            _value.To(percent);
            _ghostValue.To(percent);
            _ghostFade.To(0);
        }
        else
        {
            _value.To(percent < 0 ? 0 : percent);
        }
        _target = percent;
        MacAnim.Kick();
    }

    public bool Tick(double dt)
    {
        bool moving = _value.Step(dt);
        moving |= _ghostValue.Step(dt);
        moving |= _ghostFade.Step(dt);
        if (moving) Layout();
        return moving;
    }

    private void Layout()
    {
        double width = Bounds.Width;
        if (width <= 0) return;
        double value = Math.Clamp(_value.Value, 0, 100);
        double ghost = Math.Clamp(_ghostValue.Value, 0, 100);
        _fill.Width = Math.Max(0, width * value / 100.0);
        if (ShowGhost && ghost > value + 0.2)
        {
            double fade = Math.Clamp(_ghostFade.Value, 0, 1);
            var colour = MacIslandPalette.ProviderColor(CurrentBrand);
            _ghost.Background = new SolidColorBrush(Color.FromArgb((byte)(70 * fade), colour.R, colour.G, colour.B));
            _ghost.Margin = new Thickness(width * value / 100.0, 0, 0, 0);
            _ghost.Width = Math.Max(0, width * (ghost - value) / 100.0);
        }
        else
        {
            _ghost.Width = 0;
        }
    }

    public string CurrentBrand { get; set; } = "";

    protected override Size ArrangeOverride(Size finalSize)
    {
        var size = base.ArrangeOverride(finalSize);
        Layout();
        return size;
    }
}

/// <summary>Circular gauge with a spring sweep.</summary>
public sealed class MacRing : Control, IMacTick
{
    private readonly Spring _value = new(0) { Stiffness = 200, Damping = 24 };
    private double _target;

    public MacRing()
    {
        MacAnim.Add(this);
    }

    public IBrush FillBrush { get; set; } = MacIslandPalette.Accent;
    public IBrush TrackBrush { get; set; } = MacIslandPalette.Track;
    public double StrokeWidth { get; set; } = 6;
    public string Unit { get; set; } = "";
    public double LabelSize { get; set; } = 19;

    public void Jump(double percent)
    {
        _target = percent;
        _value.Jump(percent);
        InvalidateVisual();
    }

    public void Present(double percent)
    {
        if (Math.Abs(percent - _target) < 0.05) return;
        _target = percent;
        _value.To(percent);
        MacAnim.Kick();
    }

    public bool Tick(double dt)
    {
        bool moving = _value.Step(dt);
        if (moving) InvalidateVisual();
        return moving;
    }

    public override void Render(DrawingContext context)
    {
        double size = Math.Min(Bounds.Width, Bounds.Height);
        if (size < 6) return;
        var centre = new Point(Bounds.Width / 2, Bounds.Height / 2);
        double radius = size / 2 - StrokeWidth / 2 - 1;

        var track = new Pen(TrackBrush, StrokeWidth, lineCap: PenLineCap.Round);
        var fill = new Pen(FillBrush, StrokeWidth, lineCap: PenLineCap.Round);

        if (radius > 2)
        {
            var full = BuildArc(centre, radius, 0, 360);
            context.DrawGeometry(null, track, full);
            double pct = Math.Clamp(_value.Value, 0, 100);
            if (pct > 0.6) context.DrawGeometry(null, fill, BuildArc(centre, radius, 0, 360 * pct / 100.0));
        }

        var text = new FormattedText(Math.Round(Math.Clamp(_value.Value, 0, 100)).ToString("0"),
            CultureInfo.CurrentCulture, FlowDirection.LeftToRight,
            new Typeface(MacUi.NumFont, FontStyle.Normal, FontWeight.SemiBold), LabelSize, MacIslandPalette.Text);
        context.DrawText(text, new Point(centre.X - text.Width / 2, centre.Y - text.Height / 2 - 4));

        if (Unit.Length > 0)
        {
            var unit = new FormattedText(Unit, CultureInfo.CurrentCulture, FlowDirection.LeftToRight,
                new Typeface(MacUi.TxtFont, FontStyle.Normal, FontWeight.Medium), LabelSize * 0.42, MacIslandPalette.Text2);
            context.DrawText(unit, new Point(centre.X - unit.Width / 2, centre.Y + text.Height / 2 - 6));
        }
    }

    private static Geometry BuildArc(Point centre, double radius, double startDeg, double sweepDeg)
    {
        var geometry = new StreamGeometry();
        using var ctx = geometry.Open();
        double start = (startDeg - 90) * Math.PI / 180;
        var from = new Point(centre.X + radius * Math.Cos(start), centre.Y + radius * Math.Sin(start));
        double end = (startDeg - 90 + sweepDeg) * Math.PI / 180;
        var to = new Point(centre.X + radius * Math.Cos(end), centre.Y + radius * Math.Sin(end));
        ctx.BeginFigure(from, false);
        ctx.ArcTo(to, new Size(radius, radius), 0, sweepDeg > 180, SweepDirection.Clockwise);
        ctx.EndFigure(false);
        return geometry;
    }
}

/// <summary>Sparkline for a usage shape.</summary>
public sealed class MacSpark : Control
{
    public double[] Values { get; set; } = Array.Empty<double>();
    public IBrush Stroke { get; set; } = MacIslandPalette.Accent;
    public double Thickness { get; set; } = 1.2;

    public override void Render(DrawingContext context)
    {
        var values = Values;
        if (values.Length < 2 || Bounds.Width < 4 || Bounds.Height < 3) return;
        double min = values.Min(), max = values.Max();
        double span = Math.Max(0.001, max - min);
        double stepX = Bounds.Width / (values.Length - 1);

        var geometry = new StreamGeometry();
        using (var ctx = geometry.Open())
        {
            ctx.BeginFigure(new Point(0, Bounds.Height - (values[0] - min) / span * (Bounds.Height - 1)), false);
            for (int i = 1; i < values.Length; i++)
                ctx.LineTo(new Point(i * stepX, Bounds.Height - (values[i] - min) / span * (Bounds.Height - 1)));
            ctx.EndFigure(false);
        }
        context.DrawGeometry(null, new Pen(Stroke, Thickness, lineCap: PenLineCap.Round, lineJoin: PenLineJoin.Round), geometry);
    }
}

// ---------------------------------------------------------------------------------------------
// Services
// ---------------------------------------------------------------------------------------------

/// <summary>Clipboard history for the macOS/Linux island.</summary>
public sealed class MacClipboardHistory
{
    private static MacClipboardHistory? _instance;
    public static MacClipboardHistory I => _instance ??= new MacClipboardHistory();

    private readonly List<ClipRecord> _items = new();
    private readonly DispatcherTimer _timer;
    private IClipboard? _clipboard;
    private string _lastSeen = "";
    private bool _busy;
    private DateTime _lastSave = DateTime.MinValue;

    private static string FilePath => Path.Combine(AppPaths.DataDir, "island-clipboard.json");

    public IReadOnlyList<ClipRecord> Items => _items;
    public event Action? Changed;

    public MacClipboardHistory()
    {
        Load();
        _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(700) };
        _timer.Tick += (_, _) => _ = PollAsync();
        _timer.Start();
    }

    /// <summary>The clipboard belongs to a top level; the island hands its own in.</summary>
    public void Attach(IClipboard? clipboard) => _clipboard = clipboard;

    private async Task PollAsync()
    {
        if (_busy || _clipboard is null) return;
        _busy = true;
        try
        {
            var text = await _clipboard.GetTextAsync();
            if (string.IsNullOrWhiteSpace(text) || text.Length > 40_000 || text == _lastSeen) return;
            _lastSeen = text;
            Add(text);
        }
        catch { }
        finally { _busy = false; }
    }

    public void Add(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return;
        var existing = _items.FirstOrDefault(i => i.Text == text);
        if (existing != null)
        {
            existing.At = DateTime.Now;
            _items.Remove(existing);
            _items.Insert(0, existing);
        }
        else
        {
            _items.Insert(0, new ClipRecord { Text = text, At = DateTime.Now, Kind = ClipRecord.Classify(text) });
            var keep = _items.Where(i => i.Pinned).Concat(_items.Where(i => !i.Pinned).Take(80)).ToList();
            _items.Clear();
            _items.AddRange(keep);
        }
        Save();
        Changed?.Invoke();
    }

    public async Task CopyAsync(ClipRecord item)
    {
        try
        {
            if (_clipboard != null) await _clipboard.SetTextAsync(item.Text);
            _lastSeen = item.Text;
        }
        catch { }
    }

    public void TogglePin(ClipRecord item)
    {
        item.Pinned = !item.Pinned;
        Save();
        Changed?.Invoke();
    }

    public void Delete(ClipRecord item)
    {
        _items.Remove(item);
        Save();
        Changed?.Invoke();
    }

    public void Clear()
    {
        _items.RemoveAll(i => !i.Pinned);
        Save();
        Changed?.Invoke();
    }

    public IEnumerable<ClipRecord> Search(string query)
    {
        if (string.IsNullOrWhiteSpace(query)) return _items;
        var terms = query.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return _items.Where(i => terms.All(t => i.Text.Contains(t, StringComparison.OrdinalIgnoreCase)));
    }

    private void Load()
    {
        try
        {
            if (!File.Exists(FilePath)) return;
            var list = System.Text.Json.JsonSerializer.Deserialize<List<ClipRecord>>(File.ReadAllText(FilePath));
            if (list != null) _items.AddRange(list);
        }
        catch { }
    }

    private void Save()
    {
        if ((DateTime.UtcNow - _lastSave).TotalMilliseconds < 800) return;
        try
        {
            Directory.CreateDirectory(AppPaths.DataDir);
            File.WriteAllText(FilePath, System.Text.Json.JsonSerializer.Serialize(_items.Take(100).ToList()));
            _lastSave = DateTime.UtcNow;
        }
        catch { }
    }
}

/// <summary>One file parked on the shelf.</summary>
public sealed class MacShelfItem
{
    public string Path { get; set; } = "";
    public string Name { get; set; } = "";
    public bool IsDir { get; set; }
}

/// <summary>File shelf: drop files on the island, drag/reveal them later.</summary>
public sealed class MacShelf
{
    private static MacShelf? _instance;
    public static MacShelf I => _instance ??= new MacShelf();

    private readonly List<MacShelfItem> _items = new();
    private static string FilePath => Path.Combine(AppPaths.DataDir, "island-shelf.json");

    public IReadOnlyList<MacShelfItem> Items => _items;
    public event Action? Changed;

    public MacShelf() => Load();

    public int Add(IEnumerable<string> paths)
    {
        int added = 0;
        foreach (var path in paths)
        {
            try
            {
                if (!File.Exists(path) && !Directory.Exists(path)) continue;
                if (_items.Any(i => string.Equals(i.Path, path, StringComparison.OrdinalIgnoreCase))) continue;
                _items.Insert(0, new MacShelfItem { Path = path, Name = Path.GetFileName(path), IsDir = Directory.Exists(path) });
                added++;
            }
            catch { }
        }
        if (added > 0) { Save(); Changed?.Invoke(); }
        return added;
    }

    public void Remove(MacShelfItem item)
    {
        _items.Remove(item);
        Save();
        Changed?.Invoke();
    }

    public void Clear() { _items.Clear(); Save(); Changed?.Invoke(); }

    public void Reveal(MacShelfItem item)
    {
        try
        {
            var args = OperatingSystem.IsMacOS() ? $"-R \"{item.Path}\"" : $"\"{Path.GetDirectoryName(item.Path)}\"";
            var exe = OperatingSystem.IsMacOS() ? "open" : "xdg-open";
            Process.Start(new ProcessStartInfo(exe, args) { UseShellExecute = false });
        }
        catch { }
    }

    public void Open(MacShelfItem item)
    {
        try
        {
            var exe = OperatingSystem.IsMacOS() ? "open" : "xdg-open";
            Process.Start(new ProcessStartInfo(exe, $"\"{item.Path}\"") { UseShellExecute = false });
        }
        catch { }
    }

    private void Load()
    {
        try
        {
            if (!File.Exists(FilePath)) return;
            var list = System.Text.Json.JsonSerializer.Deserialize<List<MacShelfItem>>(File.ReadAllText(FilePath));
            if (list != null) _items.AddRange(list.Where(i => File.Exists(i.Path) || Directory.Exists(i.Path)));
        }
        catch { }
    }

    private void Save()
    {
        try
        {
            Directory.CreateDirectory(AppPaths.DataDir);
            File.WriteAllText(FilePath, System.Text.Json.JsonSerializer.Serialize(_items, new System.Text.Json.JsonSerializerOptions { WriteIndented = true }));
        }
        catch { }
    }
}

/// <summary>Keeps the machine awake on macOS (caffeinate) and Linux (systemd-inhibit).</summary>
public static class MacKeepAwake
{
    private static Process? _process;
    public static bool Active => _process is { HasExited: false };
    public static event Action? Changed;

    public static void Toggle()
    {
        if (Active) { Stop(); return; }
        try
        {
            if (OperatingSystem.IsMacOS())
                _process = Process.Start(new ProcessStartInfo("caffeinate", "-dimsu") { UseShellExecute = false, CreateNoWindow = true });
            else if (OperatingSystem.IsLinux())
                _process = Process.Start(new ProcessStartInfo("systemd-inhibit",
                    "--what=idle:sleep --who=Endbar --why=Endbar keep awake sleep infinity")
                { UseShellExecute = false, CreateNoWindow = true });
        }
        catch { }
        Changed?.Invoke();
    }

    public static void Stop()
    {
        try { _process?.Kill(true); } catch { }
        _process = null;
        Changed?.Invoke();
    }

    public static string Label => Active ? "Awake" : "Keep awake";
}

/// <summary>Builds the shared usage readings from the CLI account readers on this machine.</summary>
public sealed class MacUsageFeed
{
    private static MacUsageFeed? _instance;
    public static MacUsageFeed I => _instance ??= new MacUsageFeed();

    private readonly UsageDropDetector _detector = new();

    public IReadOnlyList<UsageReading> Readings { get; private set; } = Array.Empty<UsageReading>();
    public event Action<UsageDrop>? Dropped;

    public bool Enabled
    {
        get => _detector.Enabled;
        set => _detector.Enabled = value;
    }

    public double Threshold
    {
        get => _detector.Threshold;
        set => _detector.Threshold = value;
    }

    public IReadOnlyList<UsageReading> Build()
    {
        var list = new List<UsageReading>();
        var claude = MacRuntime.I.ClaudeUsage.Snapshot;
        var chatgpt = MacRuntime.I.ChatGptUsage.Snapshot;
        var opencode = MacRuntime.I.OpenCodeUsage.Snapshot;

        if (claude.Ok)
        {
            Add("claude/5h", "Claude", "claude", "5h", claude.SessionPercent, Reset(claude.SessionReset), UsageShapes.Session);
            Add("claude/weekly", "Claude", "claude", "Weekly", claude.WeeklyPercent, Reset(claude.WeeklyReset), UsageShapes.Weekly);
        }
        if (chatgpt.Ok)
        {
            Add("chatgpt/session", "ChatGPT", "chatgpt", "5h", chatgpt.PrimaryPercent, Reset(chatgpt.PrimaryReset), UsageShapes.Session);
            if (chatgpt.HasSecondary)
                Add("chatgpt/weekly", "ChatGPT", "chatgpt", "Weekly", chatgpt.SecondaryPercent, Reset(chatgpt.SecondaryReset), UsageShapes.Weekly);
        }
        if (opencode.Ok)
        {
            Add("opencode/rolling", "OpenCode Go", "opencode", "Rolling", opencode.RollingPercent, Reset(opencode.RollingReset), UsageShapes.Session);
            Add("opencode/weekly", "OpenCode Go", "opencode", "Weekly", opencode.WeeklyPercent, Reset(opencode.WeeklyReset), UsageShapes.Weekly);
            Add("opencode/monthly", "OpenCode Go", "opencode", "Monthly", opencode.MonthlyPercent, Reset(opencode.MonthlyReset), UsageShapes.Burst);
        }
        foreach (var (id, label) in new[] { ("gemini-5h", "5h"), ("gemini-weekly", "Weekly") })
        {
            var quota = MacRuntime.I.AntigravityUsage.Snapshot.Rows.FirstOrDefault(row => row.Id == id);
            if (quota is null) continue;
            Add("gemini/" + label.ToLowerInvariant(), "Gemini", "gemini", label, 100 - quota.RemainingPercent,
                ResetText(quota.ResetAt?.ToString("HH:mm") ?? ""), UsageShapes.Weekly);
        }
        return list;

        void Add(string key, string provider, string brand, string window, double consumed, string reset, double[] shape)
        {
            if (!double.IsFinite(consumed) || consumed < 0) return;
            list.Add(new UsageReading
            {
                Key = key,
                Provider = provider,
                Brand = brand,
                Window = window,
                Consumed = consumed,
                Reset = reset,
                ValueText = AiMeasure.Text(AiMeasure.FromUsed(consumed)),
                Shape = shape
            });
        }
    }

    public void Poll()
    {
        Readings = Build();
        foreach (var drop in _detector.Poll(Readings))
        {
            try { Dropped?.Invoke(drop); } catch { }
        }
    }

    public void Reset(string key) => _detector.Reset(key);

    private static string Reset(DateTimeOffset? value)
    {
        if (value is null) return "";
        var left = value.Value - DateTimeOffset.Now;
        if (left.TotalMinutes < 1) return "now";
        if (left.TotalHours < 1) return (int)left.TotalMinutes + "m";
        if (left.TotalHours < 24) return (int)left.TotalHours + "h " + left.Minutes + "m";
        return value.Value.LocalDateTime.ToString("ddd d");
    }

    private static string ResetText(string value) => value ?? "";
}
