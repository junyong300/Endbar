using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Endbar.Core;

namespace Endbar.UI.Widgets;

/// <summary>Microphone: two round buttons — mute the mic / mute the output.</summary>
public sealed class MicrophoneWidget : WidgetBase
{
    private readonly Border _micBtn;
    private readonly Border _outBtn;
    private readonly Grid _micGlyph;
    private readonly Grid _outGlyph;

    public override string Id => "microphone";
    public override string Category => "media";
    public override string DisplayName => "Microphone";
    public override double Aspect => 1.75;
    public override double CardWidth => 322;

    public MicrophoneWidget()
    {
        var root = new Grid();
        var row = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };

        _micGlyph = new Grid();
        _micGlyph.Children.Add(MicGlyph(15, Med.Br("Lb.Text")));
        _micBtn = new Border
        {
            Width = 30,
            Height = 30,
            CornerRadius = new CornerRadius(15),
            Background = Med.Ovl(0.075),
            Child = _micGlyph,
            Cursor = Cursors.Hand,
            Margin = new Thickness(0, 0, 6, 0)
        };
        _micBtn.MouseLeftButtonUp += (_, e) =>
        {
            try { AudioState.I.ToggleMic(true); Refresh(); } catch { }
            e.Handled = true;
        };
        row.Children.Add(_micBtn);

        _outGlyph = new Grid();
        _outGlyph.Children.Add(HeadphoneGlyph(15, Med.Br("Lb.Text")));
        _outBtn = new Border
        {
            Width = 30,
            Height = 30,
            CornerRadius = new CornerRadius(15),
            Background = Med.Ovl(0.075),
            Child = _outGlyph,
            Cursor = Cursors.Hand
        };
        _outBtn.MouseLeftButtonUp += (_, e) =>
        {
            try { AudioState.I.ToggleMic(false); Refresh(); } catch { }
            e.Handled = true;
        };
        row.Children.Add(_outBtn);

        root.Children.Add(row);
        Content = root;
        Refresh();
    }

    public override void OnTick(AppRuntime rt)
    {
        try
        {
            AudioState.I.Poll();
            Refresh();
        }
        catch { }
    }

    private void Refresh()
    {
        try
        {
            var s = AudioState.I;
            _micGlyph.Children.Clear();
            _micGlyph.Children.Add(MicGlyph(15, s.MicMuted ? Med.Br("Lb.Red") : Med.Br("Lb.Text")));
            _micBtn.Background = s.MicMuted ? Ui.A(Med.C("Lb.Red"), 0.15) : Med.Ovl(0.075);

            _outGlyph.Children.Clear();
            _outGlyph.Children.Add(HeadphoneGlyph(16, s.Deafen ? Med.Br("Lb.Red") : Med.Br("Lb.Text")));
            _outBtn.Background = s.Deafen ? Ui.A(Med.C("Lb.Red"), 0.15) : Med.Ovl(0.075);
        }
        catch { }
    }

    internal static FrameworkElement MicGlyph(double size, Brush brush) => Med.Icon(
        "M8,2.4 A2.3,2.3 0 0,1 10.3,4.7 V7.8 A2.3,2.3 0 0,1 5.7,7.8 V4.7 A2.3,2.3 0 0,1 8,2.4 Z " +
        "M4.1,7.4 V8 A3.9,3.9 0 0,0 11.9,8 V7.4 M8,11.9 V13.7",
        size, brush, 1.3);

    internal static FrameworkElement HeadphoneGlyph(double size, Brush brush) => Med.Icon(
        "M3.5,10.8 V8.7 A4.5,4.5 0 0,1 12.5,8.7 V10.8 " +
        "M2.2,10.4 H3.7 A1,1 0 0,1 4.7,11.4 V12.7 A1,1 0 0,1 3.7,13.7 H2.2 Z " +
        "M13.8,10.4 H12.3 A1,1 0 0,0 11.3,11.4 V12.7 A1,1 0 0,0 12.3,13.7 H13.8 Z",
        size, brush, 1.25);

    public override FrameworkElement CreateCard() => new MicrophoneCard();
}

/// <summary>Per-app mute / deafen state for the microphone card (placeholder rows).</summary>
internal static class MicMix
{
    public sealed class Row
    {
        public required string Name { get; init; }
        public required Color Tint { get; init; }
        public bool MicMuted { get; set; }
        public bool Deaf { get; set; }
    }

    public static readonly List<Row> Rows = new()
    {
        new() { Name = "Discord", Tint = Color.FromRgb(0x58, 0x65, 0xF2) },
        new() { Name = "Zoom", Tint = Color.FromRgb(0x2D, 0x8C, 0xFF) },
        new() { Name = "Teams", Tint = Color.FromRgb(0x5B, 0x5F, 0xC6), Deaf = true },
        new() { Name = "Chrome", Tint = Color.FromRgb(0xEA, 0x43, 0x35) },
        new() { Name = "Steam", Tint = Color.FromRgb(0x1B, 0x28, 0x39) }
    };
}

/// <summary>Microphone panel: big mute / deafen controls plus a per-app list.</summary>
public sealed class MicrophoneCard : StackPanel
{
    private readonly Grid _micGlyph;
    private readonly Grid _outGlyph;
    private readonly Border _micBtn;
    private readonly Border _outBtn;
    private readonly TextBlock _micState;
    private readonly TextBlock _outState;
    private readonly List<Action> _sync = new();

    public MicrophoneCard()
    {
        Width = 294;
        Margin = new Thickness(14);
        Orientation = Orientation.Vertical;

        var head = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 16) };
        head.Children.Add(new Border
        {
            Width = 26, Height = 26, CornerRadius = new CornerRadius(8),
            Background = Ui.A(Med.C("Lb.Red"), 0.15),
            Child = MicrophoneWidget.MicGlyph(14, Med.Br("Lb.Red")),
            Margin = new Thickness(0, 0, 9, 0)
        });
        var headText = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        headText.Children.Add(Med.Txt("Microphone", 13.5, Med.Br("Lb.Text"), FontWeights.SemiBold));
        headText.Children.Add(Med.Txt(AudioDevices.Short(AudioDevices.CaptureName), 9.8, Med.Br("Lb.Text3"), FontWeights.Medium));
        head.Children.Add(headText);
        Children.Add(head);

        var toggles = new Grid { Margin = new Thickness(0, 0, 0, 16) };
        toggles.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        toggles.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        var mic = BigToggle("Microphone", true);
        _micBtn = mic.Button;
        _micGlyph = mic.Glyph;
        _micState = mic.State;
        toggles.Children.Add(mic.Panel);

        var output = BigToggle("Output", false);
        _outBtn = output.Button;
        _outGlyph = output.Glyph;
        _outState = output.State;
        Grid.SetColumn(output.Panel, 1);
        toggles.Children.Add(output.Panel);
        Children.Add(toggles);

        Children.Add(new Border { Height = 1, Background = Med.Br("Lb.Line"), Margin = new Thickness(0, 0, 0, 12) });
        Children.Add(new TextBlock
        {
            Text = "PER APP",
            FontSize = 9.5,
            FontWeight = FontWeights.SemiBold,
            Foreground = Med.Br("Lb.Text3"),
            Margin = new Thickness(0, 0, 0, 8)
        });

        foreach (var row in MicMix.Rows) Children.Add(AppRow(row));

        Loaded += (_, _) =>
        {
            Refresh();
            AppRuntime.I.Tick += OnTick;
        };
        Unloaded += (_, _) => { try { AppRuntime.I.Tick -= OnTick; } catch { } };
    }

    private void OnTick() => Refresh();

    private sealed record BigToggleUi(StackPanel Panel, Border Button, Grid Glyph, TextBlock State);

    private BigToggleUi BigToggle(string label, bool isMic)
    {
        var panel = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center };
        var glyph = new Grid();
        glyph.Children.Add(isMic ? MicrophoneWidget.MicGlyph(22, Med.Br("Lb.Text")) : MicrophoneWidget.HeadphoneGlyph(24, Med.Br("Lb.Text")));
        var btn = new Border
        {
            Width = 62, Height = 62, CornerRadius = new CornerRadius(31),
            Background = Med.Ovl(0.07), Child = glyph, Cursor = Cursors.Hand,
            HorizontalAlignment = HorizontalAlignment.Center
        };
        btn.MouseLeftButtonUp += (_, e) =>
        {
            try { AudioState.I.ToggleMic(isMic); Refresh(); } catch { }
            e.Handled = true;
        };
        var caption = Med.Txt(label, 10.5, Med.Br("Lb.Text2"), FontWeights.Medium);
        caption.HorizontalAlignment = HorizontalAlignment.Center;
        caption.Margin = new Thickness(0, 7, 0, 1);
        var state = Med.Num("Live", 10, Med.Br("Lb.Green"));
        state.HorizontalAlignment = HorizontalAlignment.Center;
        state.TextAlignment = TextAlignment.Center;
        panel.Children.Add(btn);
        panel.Children.Add(caption);
        panel.Children.Add(state);
        return new BigToggleUi(panel, btn, glyph, state);
    }

    private void Refresh()
    {
        try
        {
            AudioState.I.Poll();
            var s = AudioState.I;

            _micGlyph.Children.Clear();
            _micGlyph.Children.Add(MicrophoneWidget.MicGlyph(22, s.MicMuted ? Med.Br("Lb.Red") : Med.Br("Lb.Text")));
            _micBtn.Background = s.MicMuted ? Ui.A(Med.C("Lb.Red"), 0.16) : Med.Ovl(0.07);
            _micState.Text = s.MicMuted ? "Muted" : "Live";
            _micState.Foreground = s.MicMuted ? Med.Br("Lb.Red") : Med.Br("Lb.Green");

            _outGlyph.Children.Clear();
            _outGlyph.Children.Add(MicrophoneWidget.HeadphoneGlyph(24, s.Deafen ? Med.Br("Lb.Red") : Med.Br("Lb.Text")));
            _outBtn.Background = s.Deafen ? Ui.A(Med.C("Lb.Red"), 0.16) : Med.Ovl(0.07);
            _outState.Text = s.Deafen ? "Muted" : "Live";
            _outState.Foreground = s.Deafen ? Med.Br("Lb.Red") : Med.Br("Lb.Green");

            foreach (var sync in _sync) sync();
        }
        catch { }
    }

    private FrameworkElement AppRow(MicMix.Row row)
    {
        var g = new Grid { Height = 32 };
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var glyph = new Border
        {
            Width = 22, Height = 22, CornerRadius = new CornerRadius(6),
            Background = new SolidColorBrush(row.Tint),
            Child = new TextBlock
            {
                Text = row.Name[..1],
                FontSize = 11,
                FontWeight = FontWeights.Bold,
                Foreground = Brushes.White,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            },
            Margin = new Thickness(0, 0, 9, 0)
        };
        g.Children.Add(glyph);

        var name = Med.Txt(row.Name, 11, Med.Br("Lb.Text"), FontWeights.Medium);
        Grid.SetColumn(name, 1);
        g.Children.Add(name);

        var micPill = Pill("mic", row, true);
        micPill.Margin = new Thickness(0, 0, 6, 0);
        Grid.SetColumn(micPill, 2);
        g.Children.Add(micPill);

        var deafPill = Pill("head", row, false);
        Grid.SetColumn(deafPill, 3);
        g.Children.Add(deafPill);
        return g;
    }

    private FrameworkElement Pill(string kind, MicMix.Row row, bool isMic)
    {
        var glyph = new Grid();
        Border? border = null;
        Action sync = () =>
        {
            bool on = isMic ? !row.MicMuted : !row.Deaf;
            glyph.Children.Clear();
            glyph.Children.Add(isMic
                ? MicrophoneWidget.MicGlyph(11, on ? Med.Br("Lb.Text") : Med.Br("Lb.Red"))
                : MicrophoneWidget.HeadphoneGlyph(12, on ? Med.Br("Lb.Text") : Med.Br("Lb.Red")));
            if (border != null) border.Background = on ? Med.Ovl(0.07) : Ui.A(Med.C("Lb.Red"), 0.16);
        };
        border = new Border
        {
            Width = 26, Height = 26, CornerRadius = new CornerRadius(13),
            Background = Med.Ovl(0.07), Child = glyph, Cursor = Cursors.Hand
        };
        border.MouseLeftButtonUp += (_, e) =>
        {
            try
            {
                if (isMic) row.MicMuted = !row.MicMuted;
                else row.Deaf = !row.Deaf;
                sync();
            }
            catch { }
            e.Handled = true;
        };
        sync();
        _sync.Add(sync);
        return border;
    }
}
