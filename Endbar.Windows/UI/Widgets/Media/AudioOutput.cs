using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Endbar.Core;

namespace Endbar.UI.Widgets;

/// <summary>Audio Output: speaker icon, device name, percentage and a real volume slider.</summary>
public sealed class AudioOutputWidget : WidgetBase
{
    private readonly TextBlock _title;
    private readonly TextBlock _pct;
    private readonly Grid _glyph;
    private readonly Border _iconCircle;
    private readonly VolSlider _slider;

    public override string Id => "audio-output";
    public override string Category => "media";
    public override string DisplayName => "Audio Output";
    public override double Aspect => 3.67;
    public override double CardWidth => 330;

    public AudioOutputWidget()
    {
        var root = new Grid();

        var top = new Grid { Height = 15, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(8.6, 5.6, 8.6, 0) };
        top.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        top.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        top.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        _glyph = new Grid();
        _iconCircle = new Border
        {
            Width = 15,
            Height = 15,
            CornerRadius = new CornerRadius(7.5),
            Background = Med.Ovl(0.075),
            Child = _glyph,
            Cursor = Cursors.Hand
        };
        _iconCircle.MouseLeftButtonUp += (_, e) =>
        {
            try { AudioState.I.ToggleMuted(); Refresh(); } catch { }
            e.Handled = true;
        };
        top.Children.Add(_iconCircle);

        _title = Med.Txt("Speakers", 9.4, Med.Br("Lb.Text"), FontWeights.SemiBold);
        _title.Margin = new Thickness(6.2, 0, 4, 0);
        _title.VerticalAlignment = VerticalAlignment.Center;
        Grid.SetColumn(_title, 1);
        top.Children.Add(_title);

        _pct = Med.Num("62%", 9.0, Med.Br("Lb.Text2"));
        _pct.HorizontalAlignment = HorizontalAlignment.Right;
        _pct.VerticalAlignment = VerticalAlignment.Center;
        Grid.SetColumn(_pct, 2);
        top.Children.Add(_pct);

        _slider = new VolSlider
        {
            TrackHeight = 15,
            TrackBrush = Med.Ovl(0.10),
            FillBrush = Med.Br("Lb.Blue"),
            Height = 15,
            VerticalAlignment = VerticalAlignment.Bottom,
            Margin = new Thickness(8.6, 0, 8.6, 3.7)
        };
        _slider.Changed += v => { try { AudioState.I.SetVolume(v); Refresh(); } catch { } };

        root.Children.Add(top);
        root.Children.Add(_slider);
        Content = root;
        Refresh();
    }

    public override void OnTick(AppRuntime rt)
    {
        try
        {
            AudioState.I.Poll();
            _slider.Value = AudioState.I.Volume;
            Refresh();
        }
        catch { }
    }

    private void Refresh()
    {
        try
        {
            var s = AudioState.I;
            _title.Text = AudioOutputWidget.Name();
            _pct.Text = s.Muted ? "Muted" : s.VolumeText;
            _pct.Foreground = s.Muted ? Med.Br("Lb.Red") : Med.Br("Lb.Text2");
            _glyph.Children.Clear();
            _glyph.Children.Add(SpeakerGlyph(s.Muted ? "mute" : s.Volume < 34 ? "low" : "high", 8, s.Muted ? Med.Br("Lb.Red") : Med.Br("Lb.Text")));
            _slider.FillBrush = s.Muted ? Med.Ovl(0.22) : Med.Br("Lb.Blue");
            _iconCircle.Background = s.Muted ? Ui.A(Med.C("Lb.Red"), 0.14) : Med.Ovl(0.075);
        }
        catch { }
    }

    internal static string Name() => AudioDevices.Short(AudioDevices.OutputName);

    internal static FrameworkElement SpeakerGlyph(string kind, double size, Brush brush)
    {
        string data = kind switch
        {
            "mute" => "M2.6,6.2 H4.9 L8.4,3.2 V12.8 L4.9,9.8 H2.6 Z M10.4,6 L13.6,9.2 M13.6,6 L10.4,9.2",
            "low" => "M2.6,6.2 H4.9 L8.4,3.2 V12.8 L4.9,9.8 H2.6 Z M10.6,6.4 A2.4,2.4 0 0,1 10.6,9.6",
            _ => "M2.6,6.2 H4.9 L8.4,3.2 V12.8 L4.9,9.8 H2.6 Z M10.6,5.4 A4,4 0 0,1 10.6,10.6 M12.4,3.6 A6.6,6.6 0 0,1 12.4,12.4"
        };
        return Med.Icon(data, size, brush, 1.25);
    }

    public override FrameworkElement CreateCard() => new AudioOutputCard();
}

/// <summary>Per-app mixer values (visual placeholder: Windows exposes no per-app volume here).</summary>
internal static class AudioMix
{
    public sealed class Row
    {
        public required string Name { get; init; }
        public required Color Tint { get; init; }
        public double Volume { get; set; } = 70;
        public bool Muted { get; set; }
    }

    public static readonly List<Row> Rows = new()
    {
        new() { Name = "Spotify", Tint = Color.FromRgb(0x1E, 0xD7, 0x60), Volume = 88 },
        new() { Name = "Chrome", Tint = Color.FromRgb(0xEA, 0x43, 0x35), Volume = 54 },
        new() { Name = "Discord", Tint = Color.FromRgb(0x58, 0x65, 0xF2), Volume = 66 },
        new() { Name = "Zoom", Tint = Color.FromRgb(0x2D, 0x8C, 0xFF), Volume = 40 }
    };
}

/// <summary>iOS control-centre style audio panel: big volume slider, mixer, output checklist.</summary>
public sealed class AudioOutputCard : StackPanel
{
    private readonly TextBlock _big;
    private readonly VolSlider _bigSlider;
    private readonly TextBlock _muteNote;
    private readonly Border _muteBtn;
    private readonly Grid _muteGlyph;

    public AudioOutputCard()
    {
        Width = 302;
        Margin = new Thickness(14);
        Orientation = Orientation.Vertical;

        var head = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 14) };
        var headIcon = new Border
        {
            Width = 26, Height = 26, CornerRadius = new CornerRadius(8),
            Background = Ui.A(Med.C("Lb.Blue"), 0.16),
            Child = AudioOutputWidget.SpeakerGlyph("high", 13, Med.Br("Lb.Blue")),
            Margin = new Thickness(0, 0, 9, 0)
        };
        head.Children.Add(headIcon);
        var headText = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        headText.Children.Add(Med.Txt("Audio Output", 13.5, Med.Br("Lb.Text"), FontWeights.SemiBold));
        headText.Children.Add(Med.Txt(AudioOutputWidget.Name() + " • " + AudioDevices.Short(AudioDevices.CaptureName) + " input", 9.8, Med.Br("Lb.Text3"), FontWeights.Medium));
        head.Children.Add(headText);
        Children.Add(head);

        var volRow = new Grid { Margin = new Thickness(0, 0, 0, 8) };
        volRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        volRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        volRow.Children.Add(Med.Txt("Volume", 10.5, Med.Br("Lb.Text3"), FontWeights.Medium));
        _big = Med.Num("62%", 20, Med.Br("Lb.Text"));
        _big.HorizontalAlignment = HorizontalAlignment.Right;
        Grid.SetColumn(_big, 1);
        volRow.Children.Add(_big);
        Children.Add(volRow);

        _bigSlider = new VolSlider
        {
            TrackHeight = 48,
            TrackBrush = Med.Ovl(0.10),
            FillBrush = Med.Br("Lb.Blue"),
            Height = 48
        };
        _bigSlider.Changed += v =>
        {
            try
            {
                AudioState.I.SetVolume(v);
                _big.Text = AudioState.I.Muted ? "Muted" : AudioState.I.VolumeText;
                _muteNote.Text = AudioState.I.Muted ? "Muted" : "Tap the speaker to mute";
            }
            catch { }
        };
        Children.Add(_bigSlider);

        var btnRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 10, 0, 0) };
        _muteGlyph = new Grid();
        _muteBtn = new Border
        {
            Width = 34, Height = 34, CornerRadius = new CornerRadius(17),
            Background = Med.Ovl(0.08), Child = _muteGlyph, Cursor = Cursors.Hand,
            Margin = new Thickness(0, 0, 10, 0)
        };
        _muteBtn.MouseLeftButtonUp += (_, e) =>
        {
            try { AudioState.I.ToggleMuted(); Refresh(); } catch { }
            e.Handled = true;
        };
        btnRow.Children.Add(_muteBtn);
        _muteNote = Med.Txt("Tap the speaker to mute", 10, Med.Br("Lb.Text3"), FontWeights.Medium);
        _muteNote.VerticalAlignment = VerticalAlignment.Center;
        btnRow.Children.Add(_muteNote);
        Children.Add(btnRow);

        Children.Add(new Border { Height = 1, Background = Med.Br("Lb.Line"), Margin = new Thickness(0, 14, 0, 12) });
        Children.Add(Section("Per app"));
        foreach (var row in AudioMix.Rows) Children.Add(MixRow(row));

        Children.Add(new Border { Height = 1, Background = Med.Br("Lb.Line"), Margin = new Thickness(0, 12, 0, 12) });
        Children.Add(Section("Output"));
        foreach (var dev in AudioDevices.Outputs.Take(3)) Children.Add(DeviceRow(dev.Name));

        Loaded += (_, _) =>
        {
            Refresh();
            AppRuntime.I.Tick += OnTick;
        };
        Unloaded += (_, _) => { try { AppRuntime.I.Tick -= OnTick; } catch { } };
    }

    private void OnTick() => Refresh();

    private void Refresh()
    {
        try
        {
            AudioState.I.Poll();
            _bigSlider.Value = AudioState.I.Volume;
            _big.Text = AudioState.I.Muted ? "Muted" : AudioState.I.VolumeText;
            _muteNote.Text = AudioState.I.Muted ? "Muted" : "Tap the speaker to mute";
            _muteGlyph.Children.Clear();
            _muteGlyph.Children.Add(AudioOutputWidget.SpeakerGlyph(AudioState.I.Muted ? "mute" : "high", 15,
                AudioState.I.Muted ? Med.Br("Lb.Red") : Med.Br("Lb.Text")));
            _muteBtn.Background = AudioState.I.Muted ? Ui.A(Med.C("Lb.Red"), 0.16) : Med.Ovl(0.08);
        }
        catch { }
    }

    private static TextBlock Section(string text) => new TextBlock
    {
        Text = text.ToUpperInvariant(),
        FontSize = 9.5,
        FontWeight = FontWeights.SemiBold,
        Foreground = Med.Br("Lb.Text3"),
        Margin = new Thickness(0, 0, 0, 8)
    };

    private FrameworkElement MixRow(AudioMix.Row row)
    {
        var g = new Grid { Height = 30, Tag = row };
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(52) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(30) });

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
        name.Margin = new Thickness(0, 0, 6, 0);
        Grid.SetColumn(name, 1);
        g.Children.Add(name);

        var slider = new VolSlider
        {
            TrackHeight = 5,
            TrackBrush = Med.Ovl(0.12),
            FillBrush = new SolidColorBrush(row.Tint),
            VerticalAlignment = VerticalAlignment.Center,
            Value = row.Volume
        };
        slider.Changed += v => { row.Volume = v; };
        g.Children.Add(SliderHost(slider));
        Grid.SetColumn((UIElement)g.Children[^1], 2);

        var pct = Med.Num($"{row.Volume:0}%", 9.5, Med.Br("Lb.Text3"));
        pct.HorizontalAlignment = HorizontalAlignment.Right;
        pct.TextAlignment = TextAlignment.Right;
        slider.Changed += v => pct.Text = $"{v:0}%";
        Grid.SetColumn(pct, 3);
        g.Children.Add(pct);
        return g;
    }

    private static Border SliderHost(VolSlider slider) => new()
    {
        Child = slider,
        VerticalAlignment = VerticalAlignment.Center,
        Height = 20,
        Margin = new Thickness(0, 0, 8, 0)
    };

    private FrameworkElement DeviceRow(string name)
    {
        var g = new Grid { Height = 30 };
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        bool current = string.Equals(name, AudioDevices.OutputName, StringComparison.OrdinalIgnoreCase);
        var glyph = new Border
        {
            Width = 22, Height = 22, CornerRadius = new CornerRadius(6),
            Background = Med.Ovl(0.07),
            Child = AudioOutputWidget.SpeakerGlyph("high", 11, current ? Med.Br("Lb.Text") : Med.Br("Lb.Text2")),
            Margin = new Thickness(0, 0, 9, 0)
        };
        g.Children.Add(glyph);

        var label = Med.Txt(name, 11, current ? Med.Br("Lb.Text") : Med.Br("Lb.Text2"),
            current ? FontWeights.SemiBold : FontWeights.Medium);
        Grid.SetColumn(label, 1);
        g.Children.Add(label);

        var check = new Border
        {
            Width = 16, Height = 16, CornerRadius = new CornerRadius(8),
            Background = current ? Med.Br("Lb.Accent") : Brushes.Transparent,
            BorderBrush = current ? null : Med.Ovl(0.18),
            BorderThickness = new Thickness(current ? 0 : 1),
            Child = current ? Med.Icon("M4,8.4 L6.8,11.2 L12,5.6", 9, Brushes.White, 1.6) : null
        };
        Grid.SetColumn(check, 2);
        g.Children.Add(check);
        return g;
    }
}
