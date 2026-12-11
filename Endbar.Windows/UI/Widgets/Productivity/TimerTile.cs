using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Endbar.Core;

namespace Endbar.UI.Widgets;

/// <summary>Countdown timer: blue-bordered card that starts in one click.</summary>
public sealed class TimerTile : WidgetBase
{
    private readonly TextBlock _time;
    private readonly ProdKit.IconButton _play;
    private bool _wasFinished;

    public override string Id => "timer";
    public override string Category => "productivity";
    public override string DisplayName => "Timer";
    public override double Aspect => 2.97;
    public override Color? Tint => Theme.ColorOf("Eb.Blue");
    public override double CardWidth => 340;

    public TimerTile()
    {
        var blue = Theme.Brush("Eb.Blue");
        var frame = new Border
        {
            Margin = new Thickness(1.5),
            CornerRadius = new CornerRadius(9.5),
            BorderBrush = blue,
            BorderThickness = new Thickness(1.4),
            Background = Brushes.Transparent
        };

        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var left = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(4, 0, 0, 0) };
        left.Children.Add(ProdKit.T("Timer", 8.4, blue, FontWeights.SemiBold));
        _time = ProdKit.Num("1:00", 18, Theme.Brush("Eb.Text"));
        _time.FontFamily = Ui.NumFont;
        _time.Margin = new Thickness(0, 0, 0, 0);
        left.Children.Add(_time);
        Grid.SetColumn(left, 0);
        grid.Children.Add(left);

        _play = new ProdKit.IconButton(22.5, blue, ProdKit.Play(9, Brushes.White));
        _play.Margin = new Thickness(0, 0, 8, 0);
        ProdKit.Tap(_play, () => TimeHub.TimerToggle(AppRuntime.I.Now));
        Grid.SetColumn(_play, 1);
        grid.Children.Add(_play);

        frame.Child = grid;
        Content = frame;
    }

    public override void OnTick(AppRuntime rt)
    {
        try
        {
            TimeHub.Sync(rt.Now);
            double left = TimeHub.TimerLeft(rt.Now);
            _time.Text = TimeHub.ShortClock(left);
            bool fin = TimeHub.TimerFinished;
            if (fin != _wasFinished)
            {
                _wasFinished = fin;
                _time.Foreground = fin ? Theme.Brush("Eb.Red") : Theme.Brush("Eb.Text");
            }
            _play.Glyph(TimeHub.TimerRunning ? ProdKit.Pause(8.4, Brushes.White) : ProdKit.Play(8.4, Brushes.White));
        }
        catch { }
    }

    public override FrameworkElement? CreateCard() => new TimerCard();
}

/// <summary>Timer card: big countdown, h/m/s editor and saved lengths.</summary>
public sealed class TimerCard : Border
{
    private readonly TextBlock _time;
    private readonly TextBlock _startLabel;
    private readonly Border _start;
    private readonly ProdKit.Stepper _h, _m, _s;
    private readonly StackPanel _saved;
    private readonly WrapPanel _savedWrap;

    private static readonly int[] Presets = { 1, 3, 5, 10, 15, 25, 45 };

    public TimerCard()
    {
        Padding = new Thickness(14);
        Width = 340;
        var root = new StackPanel();

        var header = new Grid();
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        header.Children.Add(ProdKit.CardTitle("Timer"));
        var reset = ProdKit.PillButton("Reset", () => { TimeHub.TimerReset(); Sync(); });
        Grid.SetColumn(reset, 1);
        header.Children.Add(reset);
        root.Children.Add(header);

        var row = new Grid { Margin = new Thickness(0, 12, 0, 2) };
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        _time = ProdKit.Num("1:00", 42, Theme.Brush("Eb.Text"));
        _time.FontFamily = Ui.NumFont;
        row.Children.Add(_time);
        _startLabel = ProdKit.T("Start", 11.5, Brushes.White, FontWeights.SemiBold, TextAlignment.Center);
        _start = new Border
        {
            CornerRadius = new CornerRadius(7),
            Padding = new Thickness(18, 7, 18, 7),
            Background = Theme.Brush("Eb.Blue"),
            Child = _startLabel,
            Cursor = System.Windows.Input.Cursors.Hand,
            VerticalAlignment = VerticalAlignment.Center
        };
        _start.MouseLeftButtonUp += (_, e) =>
        {
            e.Handled = true;
            if (!TimeHub.TimerRunning && TimeHub.TimerLeft(AppRuntime.I.Now) <= 0.5)
            {
                int total = _h.Value * 3600 + _m.Value * 60 + _s.Value;
                TimeHub.TimerSet(Math.Max(1, total));
            }
            TimeHub.TimerToggle(AppRuntime.I.Now);
            Sync();
        };
        Grid.SetColumn(_start, 1);
        row.Children.Add(_start);
        root.Children.Add(row);

        root.Children.Add(ProdKit.Line());

        var setHeader = new Grid();
        setHeader.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        setHeader.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        setHeader.Children.Add(ProdKit.SectionLabel("Set a length"));
        var apply = ProdKit.PillButton("Set", ApplyEditor, accent: true);
        Grid.SetColumn(apply, 1);
        setHeader.Children.Add(apply);
        root.Children.Add(setHeader);

        _h = new ProdKit.Stepper("Hours", 0, 0, 23, 1, "");
        _m = new ProdKit.Stepper("Minutes", 1, 0, 59, 1, "");
        _s = new ProdKit.Stepper("Seconds", 0, 0, 59, 5, "");
        _h.Margin = new Thickness(0, 0, 0, 4);
        _m.Margin = new Thickness(0, 0, 0, 4);
        _h.ValueChanged += _ => EditorChanged();
        _m.ValueChanged += _ => EditorChanged();
        _s.ValueChanged += _ => EditorChanged();
        root.Children.Add(_h);
        root.Children.Add(_m);
        root.Children.Add(_s);

        root.Children.Add(ProdKit.Line());
        root.Children.Add(ProdKit.SectionLabel("Saved lengths"));
        _saved = new StackPanel { Orientation = Orientation.Horizontal };
        var savedWrap = new WrapPanel();
        root.Children.Add(savedWrap);
        _savedWrap = savedWrap;

        Child = root;
        ProdKit.OnCardTick(this, _ => Sync());
        RebuildSaved();
        Sync();
    }

    private void EditorChanged()
    {
        int total = _h.Value * 3600 + _m.Value * 60 + _s.Value;
        if (total > 0) _time.Text = TimeHub.ShortClock(total);
    }

    private void ApplyEditor()
    {
        int total = _h.Value * 3600 + _m.Value * 60 + _s.Value;
        TimeHub.TimerSet(Math.Max(1, total));
        Sync();
    }

    private void RebuildSaved()
    {
        _savedWrap.Children.Clear();
        foreach (var minutes in Presets)
        {
            int m = minutes;
            var b = ProdKit.PillButton(FormatPreset(minutes), () =>
            {
                TimeHub.TimerSet(m * 60);
                Sync();
            });
            b.Margin = new Thickness(0, 0, 6, 6);
            _savedWrap.Children.Add(b);
        }
        _ = _saved;
    }

    private static string FormatPreset(int minutes) =>
        minutes < 60 ? minutes + " min" : minutes % 60 == 0 ? minutes / 60 + " h" : $"{minutes / 60} h {minutes % 60}";

    private void Sync()
    {
        try
        {
            var now = AppRuntime.I.Now;
            TimeHub.Sync(now);
            _time.Text = TimeHub.ShortClock(TimeHub.TimerLeft(now));
            _startLabel.Text = TimeHub.TimerRunning ? "Pause" : "Start";
            _start.Background = TimeHub.TimerRunning ? Ui.A(Colors.White, 0.14) : Theme.Brush("Eb.Blue");

            var set = TimeHub.TimerLength;
            _h.Set(set / 3600);
            _m.Set(set % 3600 / 60);
            _s.Set(set % 60);
        }
        catch { }
    }
}
