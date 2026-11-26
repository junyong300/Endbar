using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Endbar.Core;
using Endbar.Core.Media;

namespace Endbar.UI.Widgets;

/// <summary>Portrait now playing for a vertical dock: cover, title, artist and a play button, stacked.</summary>
internal sealed class NowPlayingPortrait : StackPanel
{
    private readonly Border _art;
    private readonly TextBlock _title;
    private readonly TextBlock _artist;
    private readonly Grid _glyph;

    /// <summary>Height for one tile of width (design px), used as the widget's vertical aspect.</summary>
    public const double Aspect = 44.0 / 92;

    public NowPlayingPortrait(Action refresh)
    {
        VerticalAlignment = VerticalAlignment.Center;
        Margin = new Thickness(4, 5, 4, 5);

        _art = (Border)Med.Art(30, 7);
        _art.HorizontalAlignment = HorizontalAlignment.Center;
        Children.Add(_art);

        _title = Med.Txt(MedStore.SampleTitle, 6.6, Med.Br("Lb.Text"), FontWeights.SemiBold, 8.4);
        _title.TextAlignment = TextAlignment.Center;
        _title.TextWrapping = TextWrapping.Wrap;
        _title.TextTrimming = TextTrimming.CharacterEllipsis;
        _title.MaxHeight = 16.9;   // two lines
        _title.Margin = new Thickness(0, 4, 0, 0);
        Children.Add(_title);

        _artist = Med.Txt(MedStore.SampleArtist, 5.5, Med.Br("Lb.Text2"), FontWeights.Medium);
        _artist.TextAlignment = TextAlignment.Center;
        _artist.TextTrimming = TextTrimming.CharacterEllipsis;
        _artist.Margin = new Thickness(0, 1, 0, 0);
        Children.Add(_artist);

        _glyph = new Grid();
        _glyph.Children.Add(Med.Transport("pause", 8, Med.Br("Lb.Text")));
        var play = Med.Circle(18, Med.Ovl(0.095), _glyph);
        play.HorizontalAlignment = HorizontalAlignment.Center;
        play.Margin = new Thickness(0, 4, 0, 0);
        play.MouseLeftButtonUp += (_, e) =>
        {
            MedStore.I.PlayPause(AppRuntime.I);
            refresh();
            e.Handled = true;
        };
        Children.Add(play);
    }

    public void Update(MedStore m)
    {
        _title.Text = m.Title;
        _artist.Text = m.Artist;
        Med.ApplyArt(_art, m.Artwork);
        _glyph.Children.Clear();
        _glyph.Children.Add(Med.Transport(m.Playing ? "pause" : "play", 8, Med.Br("Lb.Text")));
    }
}

/// <summary>Now Playing: cover, title/artist and a round play/pause button (skip on hover).</summary>
public sealed class NowPlayingLarge : WidgetBase
{
    private readonly Grid _landscape;
    private readonly NowPlayingPortrait _portrait;
    public override bool HasVerticalLayout => true;
    public override double VerticalAspect => NowPlayingPortrait.Aspect;
    public override void OnDockOrientationChanged(bool vertical) => Content = vertical ? _portrait : _landscape;

    private readonly Border _art;
    private readonly TextBlock _title;
    private readonly TextBlock _artist;
    private readonly Border _play;
    private readonly Grid _glyph;
    private readonly StackPanel _skips;

    public override string Id => "now-playing";
    public override bool ShouldShow(AppRuntime rt) => MedStore.HasActiveSession(rt);
    public override string Category => "media";
    public override string DisplayName => "Now Playing";
    public override double Aspect => 4.67;
    public override double CardWidth => 344;

    public NowPlayingLarge()
    {
        var root = new Grid();
        root.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        root.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var art = Med.Art(33, 8);
        art.Margin = new Thickness(7, 0, 0, 0);
        art.VerticalAlignment = VerticalAlignment.Center;
        _art = (Border)art;
        Grid.SetColumn(_art, 0);
        root.Children.Add(_art);

        var text = new Grid { Margin = new Thickness(7, 3.6, 4, 3.6) };
        text.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        text.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        _title = Med.Txt(MedStore.SampleTitle, 7.9, Med.Br("Lb.Text"), FontWeights.SemiBold);
        _title.VerticalAlignment = VerticalAlignment.Bottom;
        _title.Margin = new Thickness(0, 0, 0, 0.1);
        _artist = Med.Txt(MedStore.SampleArtist, 7.75, Med.Br("Lb.Text2"), FontWeights.Medium);
        _artist.VerticalAlignment = VerticalAlignment.Top;
        _artist.Margin = new Thickness(0, 1.2, 0, 0);
        text.Children.Add(_title);
        text.Children.Add(_artist);
        Grid.SetRow(_artist, 1);
        Grid.SetColumn(text, 1);
        root.Children.Add(text);

        // transport: skip glyphs sit left of the main button (they fade in on hover)
        var transport = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 8, 0)
        };
        var prev = Med.Circle(14, Brushes.Transparent, Med.Transport("prev", 7, Med.Br("Lb.Text")));
        prev.Background = Brushes.Transparent;
        prev.Opacity = 0;
        prev.Margin = new Thickness(0, 0, 2, 0);
        prev.MouseLeftButtonUp += (_, e) => { Med.Fire(AppRuntime.I.Media.PreviousAsync); e.Handled = true; };
        var next = Med.Circle(14, Brushes.Transparent, Med.Transport("next", 7, Med.Br("Lb.Text")));
        next.Opacity = 0;
        next.Margin = new Thickness(0, 0, 3, 0);
        next.MouseLeftButtonUp += (_, e) => { Med.Fire(AppRuntime.I.Media.NextAsync); e.Handled = true; };
        _skips = new StackPanel { Orientation = Orientation.Horizontal };
        _skips.Children.Add(prev);
        _skips.Children.Add(next);

        _glyph = new Grid();
        _glyph.Children.Add(Med.Transport("pause", 10, Med.Br("Lb.Text")));
        _play = Med.Circle(22, Med.Ovl(0.095), _glyph);
        _play.MouseLeftButtonUp += (_, e) =>
        {
            MedStore.I.PlayPause(AppRuntime.I);
            Refresh(AppRuntime.I);
            e.Handled = true;
        };

        transport.Children.Add(_skips);
        transport.Children.Add(_play);
        Grid.SetColumn(transport, 2);
        root.Children.Add(transport);

        _skips.IsHitTestVisible = false;
        MouseEnter += (_, _) => { _skips.Opacity = 1; _skips.IsHitTestVisible = true; };
        MouseLeave += (_, _) => { _skips.Opacity = 0; _skips.IsHitTestVisible = false; };

        _landscape = root;
        _portrait = new NowPlayingPortrait(() => Refresh(AppRuntime.I));
        OnDockOrientationChanged(SettingsStore.Current.IsVertical);
        Refresh(AppRuntime.I);
    }

    public override void OnTick(AppRuntime rt) => Refresh(rt);

    private void Refresh(AppRuntime rt)
    {
        try
        {
            var m = MedStore.I;
            m.Poll(rt);
            _title.Text = m.Title;
            _artist.Text = m.Artist;
            Med.ApplyArt(_art, m.Artwork);
            _glyph.Children.Clear();
            _glyph.Children.Add(Med.Transport(m.Playing ? "pause" : "play", 10, Med.Br("Lb.Text")));
            _portrait.Update(m);
        }
        catch { }
    }

    public override FrameworkElement CreateCard() => new NowPlayingCard();
}

/// <summary>Compact now playing: cover, title, single round play button.</summary>
public sealed class NowPlayingCompact : WidgetBase
{
    private readonly Grid _landscape;
    private readonly NowPlayingPortrait _portrait;
    public override bool HasVerticalLayout => true;
    public override double VerticalAspect => NowPlayingPortrait.Aspect;
    public override void OnDockOrientationChanged(bool vertical) => Content = vertical ? _portrait : _landscape;

    private readonly Border _art;
    private readonly TextBlock _title;
    private readonly TextBlock _artist;
    private readonly Border _play;
    private readonly Grid _glyph;

    public override string Id => "now-playing-2";
    public override bool ShouldShow(AppRuntime rt) => MedStore.HasActiveSession(rt);
    public override string Category => "media";
    public override string DisplayName => "Now Playing (compact)";
    public override double Aspect => 4.53;
    public override double CardWidth => 344;

    public NowPlayingCompact()
    {
        var root = new Grid();
        root.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        root.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var art = Med.Art(30, 8);
        art.Margin = new Thickness(8, 0, 0, 0);
        art.VerticalAlignment = VerticalAlignment.Center;
        _art = (Border)art;
        Grid.SetColumn(_art, 0);
        root.Children.Add(_art);

        var text = new Grid { Margin = new Thickness(8, 4.4, 3, 2.4) };
        text.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        text.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        _title = Med.Txt(MedStore.SampleTitle, 7.7, Med.Br("Lb.Text"), FontWeights.SemiBold);
        _title.VerticalAlignment = VerticalAlignment.Bottom;
        _title.Margin = new Thickness(0, 0, 0, 1.2);
        _artist = Med.Txt(MedStore.SampleArtist, 6.5, Med.Br("Lb.Text2"), FontWeights.Medium);
        _artist.VerticalAlignment = VerticalAlignment.Top;
        _artist.Margin = new Thickness(0, 2.7, 0, 0);
        text.Children.Add(_title);
        Grid.SetRow(_artist, 1);
        text.Children.Add(_artist);
        Grid.SetColumn(text, 1);
        root.Children.Add(text);

        _glyph = new Grid();
        _glyph.Children.Add(Med.Transport("play", 5.8, Med.Br("Lb.Text")));
        _play = Med.Circle(21, Med.Ovl(0.095), _glyph);
        _play.VerticalAlignment = VerticalAlignment.Center;
        _play.Margin = new Thickness(0, 0, 8, 0);
        _play.MouseLeftButtonUp += (_, e) =>
        {
            MedStore.I.PlayPause(AppRuntime.I);
            Refresh(AppRuntime.I);
            e.Handled = true;
        };
        Grid.SetColumn(_play, 2);
        root.Children.Add(_play);

        _landscape = root;
        _portrait = new NowPlayingPortrait(() => Refresh(AppRuntime.I));
        OnDockOrientationChanged(SettingsStore.Current.IsVertical);
        Refresh(AppRuntime.I);
    }

    public override void OnTick(AppRuntime rt) => Refresh(rt);

    private void Refresh(AppRuntime rt)
    {
        try
        {
            var m = MedStore.I;
            m.Poll(rt);
            _title.Text = m.Title;
            _artist.Text = m.Artist;
            Med.ApplyArt(_art, m.Artwork);
            _glyph.Children.Clear();
            _glyph.Children.Add(Med.Transport(m.Playing ? "pause" : "play", 5.8, Med.Br("Lb.Text")));
            _portrait.Update(m);
        }
        catch { }
    }

    public override FrameworkElement CreateCard() => new NowPlayingCard();
}

/// <summary>One round play button with the track progress ring.</summary>
public sealed class NowPlayingMini : WidgetBase
{
    private readonly Endbar.UI.Controls.Ring _ring;
    private readonly Grid _glyph;

    public override string Id => "now-playing-mini";
    public override bool ShouldShow(AppRuntime rt) => MedStore.HasActiveSession(rt);
    public override string Category => "media";
    public override string DisplayName => "Now Playing Mini";
    public override double Aspect => 1.0;

    public NowPlayingMini()
    {
        var root = new Grid();
        _ring = new Endbar.UI.Controls.Ring
        {
            Value = 36,
            Thickness = 2.6,
            RingBrush = Med.Br("Lb.Text"),
            TrackBrush = Ui.A(Colors.White, 0.11),
            Margin = new Thickness(9)
        };
        _glyph = new Grid();
        _glyph.Children.Add(Med.Transport("play", 6.4, Med.Br("Lb.Text")));
        _ring.Content = _glyph;
        _ring.MouseLeftButtonUp += (_, e) =>
        {
            MedStore.I.PlayPause(AppRuntime.I);
            Refresh(AppRuntime.I);
            e.Handled = true;
        };
        root.Children.Add(_ring);
        Content = root;
        Refresh(AppRuntime.I);
    }

    public override void OnTick(AppRuntime rt) => Refresh(rt);

    private void Refresh(AppRuntime rt)
    {
        try
        {
            var m = MedStore.I;
            m.Poll(rt);
            _ring.Value = Math.Clamp(m.Progress * 100, 0, 100);
            _ring.RingBrush = Med.Br("Lb.Text");
            _ring.TrackBrush = Med.Ovl(0.11);
            bool playing = m.HasReal ? m.Playing : false;
            _glyph.Children.Clear();
            _glyph.Children.Add(Med.Transport(playing ? "pause" : "play", 6.4, Med.Br("Lb.Text")));
        }
        catch { }
    }

    public override FrameworkElement CreateCard() => new NowPlayingCard();
}

/// <summary>Track + progress bar + skip controls.</summary>
public sealed class NowPlayingBar : WidgetBase
{
    private readonly Grid _landscape;
    private readonly NowPlayingPortrait _portrait;
    public override bool HasVerticalLayout => true;
    public override double VerticalAspect => NowPlayingPortrait.Aspect;
    public override void OnDockOrientationChanged(bool vertical) => Content = vertical ? _portrait : _landscape;

    private readonly Border _art;
    private readonly TextBlock _title;
    private readonly TextBlock _artist;
    private readonly Grid _glyph;
    private readonly VolSlider _bar;

    public override string Id => "now-playing-bar";
    public override bool ShouldShow(AppRuntime rt) => MedStore.HasActiveSession(rt);
    public override string Category => "media";
    public override string DisplayName => "Now Playing Bar";
    public override double Aspect => 4.83;
    public override double CardWidth => 344;

    public NowPlayingBar()
    {
        var root = new Grid();
        root.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        root.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var art = Med.Art(30, 8);
        art.Margin = new Thickness(8, 0, 0, 0);
        art.VerticalAlignment = VerticalAlignment.Center;
        _art = (Border)art;
        Grid.SetColumn(_art, 0);
        root.Children.Add(_art);

        var mid = new Grid { Margin = new Thickness(8, 0, 8, 0) };
        _title = Med.Txt(MedStore.SampleTitle, 7.5, Med.Br("Lb.Text"), FontWeights.SemiBold);
        _title.VerticalAlignment = VerticalAlignment.Top;
        _title.Margin = new Thickness(0, 10.4, 0, 0);
        _artist = Med.Txt(MedStore.SampleArtist, 6.6, Med.Br("Lb.Text2"), FontWeights.Medium);
        _artist.VerticalAlignment = VerticalAlignment.Top;
        _artist.Margin = new Thickness(0, 20.4, 0, 0);
        _bar = new VolSlider
        {
            Value = 34,
            TrackHeight = 2.6,
            TrackBrush = Med.Ovl(0.11),
            FillBrush = Med.Br("Lb.Text"),
            Cursor = Cursors.Arrow,
            VerticalAlignment = VerticalAlignment.Bottom,
            Margin = new Thickness(0, 0, 0, 10.8)
        };
        _bar.Changed += v =>
        {
            try
            {
                var t = AppRuntime.I.Media.Current;
                if (t.HasTrack && t.Duration.TotalSeconds > 1)
                    Med.Fire(() => AppRuntime.I.Media.SeekAsync(TimeSpan.FromSeconds(t.Duration.TotalSeconds * v / 100)));
            }
            catch { }
        };
        mid.Children.Add(_title);
        mid.Children.Add(_artist);
        mid.Children.Add(_bar);
        Grid.SetColumn(mid, 1);
        root.Children.Add(mid);

        var right = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 11.5, 0)
        };
        _glyph = new Grid();
        _glyph.Children.Add(Med.Transport("pause", 10, Med.Br("Lb.Text")));
        var play = Med.Circle(21, Med.Ovl(0.095), _glyph);
        play.Margin = new Thickness(0, 0, 4.7, 0);
        play.MouseLeftButtonUp += (_, e) =>
        {
            MedStore.I.PlayPause(AppRuntime.I);
            Refresh(AppRuntime.I);
            e.Handled = true;
        };
        var skip = Med.Circle(16, Brushes.Transparent, Med.Transport("next", 7, Med.Br("Lb.Text")));
        skip.Background = Brushes.Transparent;
        skip.MouseLeftButtonUp += (_, e) => { Med.Fire(AppRuntime.I.Media.NextAsync); e.Handled = true; };
        right.Children.Add(play);
        right.Children.Add(skip);
        Grid.SetColumn(right, 2);
        root.Children.Add(right);

        _landscape = root;
        _portrait = new NowPlayingPortrait(() => Refresh(AppRuntime.I));
        OnDockOrientationChanged(SettingsStore.Current.IsVertical);
        Refresh(AppRuntime.I);
    }

    public override void OnTick(AppRuntime rt) => Refresh(rt);

    private void Refresh(AppRuntime rt)
    {
        try
        {
            var m = MedStore.I;
            m.Poll(rt);
            _title.Text = m.Title;
            _artist.Text = m.Artist;
            Med.ApplyArt(_art, m.Artwork);
            _bar.Value = m.Progress * 100;
            _glyph.Children.Clear();
            _glyph.Children.Add(Med.Transport(m.Playing ? "pause" : "play", 10, Med.Br("Lb.Text")));
            _portrait.Update(m);
        }
        catch { }
    }

    public override FrameworkElement CreateCard() => new NowPlayingCard();
}

/// <summary>Big now-playing panel: cover, seek bar, transport, source app.</summary>
public sealed class NowPlayingCard : StackPanel
{
    private readonly Border _art;
    private readonly TextBlock _title;
    private readonly TextBlock _artist;
    private readonly TextBlock _album;
    private readonly TextBlock _left;
    private readonly TextBlock _right;
    private readonly VolSlider _seek;
    private readonly Grid _glyph;
    private readonly TextBlock _app;
    private bool _dragging;

    public NowPlayingCard()
    {
        Width = 316;
        Margin = new Thickness(14);
        Orientation = Orientation.Vertical;

        var head = new Grid();
        head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        head.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        var art = Med.Art(86, 12);
        art.Margin = new Thickness(0, 0, 14, 0);
        _art = (Border)art;
        head.Children.Add(_art);

        var info = new Grid { Margin = new Thickness(0, 2, 0, 2) };
        info.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        info.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        info.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        info.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        _title = Med.Txt(MedStore.SampleTitle, 15.5, Med.Br("Lb.Text"), FontWeights.SemiBold);
        _title.VerticalAlignment = VerticalAlignment.Bottom;
        _artist = Med.Txt(MedStore.SampleArtist, 12, Med.Br("Lb.Text2"), FontWeights.Medium);
        _artist.VerticalAlignment = VerticalAlignment.Center;
        _album = Med.Txt(MedStore.SampleAlbum, 10.5, Med.Br("Lb.Text3"), FontWeights.Medium);
        _album.VerticalAlignment = VerticalAlignment.Center;
        _app = Med.Txt(MedStore.SampleApp, 9.5, Med.Br("Lb.Text3"), FontWeights.Medium);
        _app.VerticalAlignment = VerticalAlignment.Top;
        info.Children.Add(_title);
        Grid.SetRow(_artist, 1);
        info.Children.Add(_artist);
        Grid.SetRow(_album, 2);
        info.Children.Add(_album);
        Grid.SetRow(_app, 3);
        info.Children.Add(_app);
        Grid.SetColumn(info, 1);
        head.Children.Add(info);
        Children.Add(head);

        Children.Add(new Border { Height = 1, Background = Med.Br("Lb.Line"), Margin = new Thickness(0, 14, 0, 14) });

        var seekRow = new Grid();
        seekRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        seekRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        _seek = new VolSlider
        {
            Value = 34,
            TrackHeight = 3,
            TrackBrush = Med.Ovl(0.14),
            FillBrush = Med.Br("Lb.Text"),
            ShowThumb = true,
            ThumbSize = 9,
            VerticalAlignment = VerticalAlignment.Center
        };
        _seek.Changed += v =>
        {
            _dragging = true;
            try
            {
                var t = AppRuntime.I.Media.Current;
                if (t.Duration.TotalSeconds > 1)
                {
                    Med.Fire(() => AppRuntime.I.Media.SeekAsync(TimeSpan.FromSeconds(t.Duration.TotalSeconds * v / 100)));
                    _left.Text = Clock(TimeSpan.FromSeconds(t.Duration.TotalSeconds * v / 100));
                }
            }
            catch { }
        };
        _seek.MouseLeftButtonUp += (_, _) => _dragging = false;
        seekRow.Children.Add(_seek);

        var times = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(10, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
        _left = Med.Num("1:07", 10, Med.Br("Lb.Text2"));
        var dash = Med.Txt(" / ", 10, Med.Br("Lb.Text3"));
        _right = Med.Num("3:18", 10, Med.Br("Lb.Text3"));
        times.Children.Add(_left);
        times.Children.Add(dash);
        times.Children.Add(_right);
        Grid.SetColumn(times, 1);
        seekRow.Children.Add(times);
        Children.Add(seekRow);

        var transport = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, 16, 0, 4)
        };
        var prev = Med.Circle(34, Med.Ovl(0.08), Med.Transport("prev", 14, Med.Br("Lb.Text")));
        prev.Margin = new Thickness(0, 0, 14, 0);
        prev.MouseLeftButtonUp += (_, e) => { Med.Fire(AppRuntime.I.Media.PreviousAsync); e.Handled = true; };
        _glyph = new Grid();
        _glyph.Children.Add(Med.Transport("pause", 17, Brushes.White));
        var play = Med.Circle(46, Med.Br("Lb.Accent"), _glyph);
        play.Margin = new Thickness(0, 0, 14, 0);
        play.MouseLeftButtonUp += (_, e) =>
        {
            MedStore.I.PlayPause(AppRuntime.I);
            Refresh();
            e.Handled = true;
        };
        var next = Med.Circle(34, Med.Ovl(0.08), Med.Transport("next", 14, Med.Br("Lb.Text")));
        next.MouseLeftButtonUp += (_, e) => { Med.Fire(AppRuntime.I.Media.NextAsync); e.Handled = true; };
        transport.Children.Add(prev);
        transport.Children.Add(play);
        transport.Children.Add(next);
        Children.Add(transport);

        Loaded += (_, _) =>
        {
            Refresh();
            AppRuntime.I.Tick += OnTick;
        };
        Unloaded += (_, _) => { try { AppRuntime.I.Tick -= OnTick; } catch { } };
    }

    private void OnTick()
    {
        if (_dragging) return;
        Refresh();
    }

    private void Refresh()
    {
        try
        {
            var m = MedStore.I;
            m.Poll(AppRuntime.I);
            _title.Text = m.Title;
            _artist.Text = m.Artist;
            _album.Text = m.HasReal ? "" : MedStore.SampleAlbum;
            _app.Text = string.IsNullOrWhiteSpace(m.App) ? "Media session" : m.App;
            Med.ApplyArt(_art, m.Artwork);
            _glyph.Children.Clear();
            _glyph.Children.Add(Med.Transport(m.Playing ? "pause" : "play", 17, Brushes.White));
            _seek.Value = m.Progress * 100;
            var t = AppRuntime.I.Media.Current;
            if (t.HasTrack && t.Duration.TotalSeconds > 1)
            {
                _left.Text = Clock(t.Position);
                _right.Text = Clock(t.Duration);
            }
            else
            {
                _left.Text = "1:07";
                _right.Text = "3:18";
            }
        }
        catch { }
    }

    private static string Clock(TimeSpan t) =>
        t.TotalHours >= 1 ? $"{(int)t.TotalHours}:{t.Minutes:00}:{t.Seconds:00}" : $"{t.Minutes}:{t.Seconds:00}";
}
