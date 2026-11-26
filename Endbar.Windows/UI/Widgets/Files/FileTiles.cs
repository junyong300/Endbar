using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Endbar.Core;
using Endbar.Core.Native;

namespace Endbar.UI.Widgets;

/// <summary>Recycle Bin: a round tray with the can, filled from the real bin state.</summary>
public sealed class RecycleBinWidget : WidgetBase
{
    private readonly Border _circle;
    private readonly System.Windows.Shapes.Rectangle _fill;
    private readonly TextBlock _count;
    private int _tick = -1;

    public override string Id => "recycle-bin";
    public override string Category => "apps";
    public override string DisplayName => "Recycle Bin";
    public override double Aspect => 1.0;
    public override double CardWidth => 344;

    public RecycleBinWidget()
    {
        var root = new Grid();
        var can = new Grid { Width = 12, Height = 13.4 };

        // can body outline
        can.Children.Add(Fil.Icon(
            "M1.6,3.2 H10.4 M2.6,3.2 L3.15,11.2 A1.15,1.15 0 0,0 4.3,12.3 H7.7 A1.15,1.15 0 0,0 8.85,11.2 L9.4,3.2 M4.4,3.2 V1.9 A0.7,0.7 0 0,1 5.1,1.2 H6.9 A0.7,0.7 0 0,1 7.6,1.9 V3.2",
            13.2, Fil.Br("Lb.Text2"), 1.2));

        _fill = new System.Windows.Shapes.Rectangle
        {
            Width = 6.2,
            Height = 4,
            RadiusX = 1,
            RadiusY = 1,
            Fill = Ui.A(Fil.C("Lb.Text2"), 0.38),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Bottom,
            Margin = new Thickness(0, 0, 0, 2.6),
            Visibility = Visibility.Collapsed
        };
        can.Children.Add(_fill);

        _count = new TextBlock
        {
            FontSize = 5.4,
            FontWeight = FontWeights.Bold,
            Foreground = Brushes.White,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };

        var badge = new Border
        {
            Width = 11,
            Height = 11,
            CornerRadius = new CornerRadius(5.5),
            Background = Fil.Br("Lb.Accent"),
            Child = _count,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Top,
            Margin = new Thickness(0, 0.5, 0, 0),
            Visibility = Visibility.Collapsed
        };

        _circle = new Border
        {
            Width = 29,
            Height = 29,
            CornerRadius = new CornerRadius(14.5),
            Background = Fil.Ovl(0.07),
            Child = can,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
        root.Children.Add(_circle);
        root.Children.Add(badge);
        _badge = badge;
        Content = root;
        Refresh();
        _tick = 0;
    }

    private readonly Border _badge;

    public override void OnTick(AppRuntime rt)
    {
        try
        {
            _tick++;
            FilesStore.I.Touch();
            if (_tick % 10 == 0) Refresh();
        }
        catch { }
    }

    private void Refresh()
    {
        try
        {
            var s = FilesStore.I;
            bool has = s.BinCount > 0;
            _fill.Visibility = has ? Visibility.Visible : Visibility.Collapsed;
            double frac = Math.Clamp(s.BinCount / 12.0, 0.25, 1.0);
            _fill.Height = 1.6 + frac * 5.2;
            _fill.Fill = Ui.A(Fil.C("Lb.Text2"), 0.30);
            _badge.Visibility = Visibility.Collapsed;
            _circle.Background = has ? Fil.Ovl(0.075) : Fil.Ovl(0.06);
        }
        catch { }
    }

    public override FrameworkElement CreateCard() => new RecycleBinCard();
}

/// <summary>Search or open: magnifier and placeholder text.</summary>
public sealed class SearchWidget : WidgetBase
{
    public override string Id => "search";
    public override string Category => "apps";
    public override string DisplayName => "Search";
    public override double Aspect => 3.64;

    public SearchWidget()
    {
        var root = new Grid();
        var host = new Border
        {
            CornerRadius = new CornerRadius(9),
            Background = Brushes.Transparent,
            Margin = new Thickness(1.5)
        };
        var inner = new Grid();
        var icon = Fil.Icon("M2.9,7.1 A4.2,4.2 0 1,0 11.3,7.1 A4.2,4.2 0 1,0 2.9,7.1 M10.4,10.4 L14,14",
            8.7, Fil.Br("Lb.Text2"), 1.35);
        icon.HorizontalAlignment = HorizontalAlignment.Left;
        icon.Margin = new Thickness(8.3, 0, 0, 0);
        inner.Children.Add(icon);
        var text = Fil.Txt("Search or open", 9.2, Fil.Br("Lb.Text2"), FontWeights.Medium);
        text.Margin = new Thickness(23.4, 0, 6, 0);
        text.HorizontalAlignment = HorizontalAlignment.Left;
        inner.Children.Add(text);
        host.Child = inner;
        root.Children.Add(host);
        root.MouseEnter += (_, _) => host.Background = Fil.Ovl(0.05);
        root.MouseLeave += (_, _) => host.Background = Brushes.Transparent;
        Content = root;
    }
}

/// <summary>Command palette placeholder: green prompt chevron and monospace hint.</summary>
public sealed class CommandsWidget : WidgetBase
{
    public override string Id => "commands";
    public override string Category => "apps";
    public override string DisplayName => "Commands";
    public override double Aspect => 3.78;

    public CommandsWidget()
    {
        var root = new Grid();
        var chevron = Fil.Icon("M1.6,1.2 L4.6,3.9 L1.6,6.6", 4.4, Fil.Br("Lb.Green"), 1.45);
        chevron.HorizontalAlignment = HorizontalAlignment.Left;
        chevron.Margin = new Thickness(8.2, 0, 0, 0);
        root.Children.Add(chevron);
        var text = new TextBlock
        {
            Text = "command",
            FontSize = 7.9,
            FontFamily = new FontFamily("Cascadia Mono, Consolas, Courier New"),
            Foreground = Fil.Br("Lb.Text3"),
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(17.4, 0, 6, 0),
            HorizontalAlignment = HorizontalAlignment.Left
        };
        root.Children.Add(text);
        Content = root;
    }
}

/// <summary>Capture a dragged screen region directly to the clipboard.</summary>
public sealed class ScreenshotCaptureWidget : WidgetBase
{
    public override string Id => "screenshot-capture";
    public override string Category => "apps";
    public override string DisplayName => "Screenshot Capture";
    public override double Aspect => 2.29;

    public ScreenshotCaptureWidget()
    {
        var row = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
        row.Children.Add(Btn(Color.FromRgb(0x30, 0xD1, 0x58),
            "M5.1,2.4 V10.9 H13.6 M2.4,5.1 H10.9 V13.6",
            13.4, "Capture a region to the clipboard", CaptureRegion, 0));
        Content = row;
    }


    private static FrameworkElement Btn(Color tint, string data, double glyphSize, string tip, Action onClick, double marginRight)
    {
        var b = new Border
        {
            Width = 24,
            Height = 24,
            CornerRadius = new CornerRadius(12),
            Background = Ui.A(tint, 0.15),
            Child = Fil.Icon(data, glyphSize, new SolidColorBrush(tint), 1.55),
            Cursor = Cursors.Hand,
            Margin = new Thickness(0, 0, marginRight, 0),
            ToolTip = tip
        };
        b.MouseLeftButtonUp += (_, e) => { try { onClick(); } catch { } e.Handled = true; };
        return b;
    }


    private static void CaptureRegion()
    {
        using var picker = new RegionPicker();
        if (picker.ShowDialog() == System.Windows.Forms.DialogResult.OK && picker.Selection is { } bounds)
            CaptureRect(bounds);
    }

    private static void CaptureRect(System.Drawing.Rectangle bounds)
    {
        if (bounds.Width <= 2 || bounds.Height <= 2) return;
        try
        {
            using var bmp = new System.Drawing.Bitmap(bounds.Width, bounds.Height);
            using (var g = System.Drawing.Graphics.FromImage(bmp))
                g.CopyFromScreen(bounds.Location, System.Drawing.Point.Empty, bounds.Size);
            System.Windows.Forms.Clipboard.SetImage(bmp);
        }
        catch { }
    }

    private sealed class RegionPicker : System.Windows.Forms.Form
    {
        private System.Drawing.Point _start;
        private System.Drawing.Point _end;
        private bool _dragging;
        public System.Drawing.Rectangle? Selection { get; private set; }

        public RegionPicker()
        {
            FormBorderStyle = System.Windows.Forms.FormBorderStyle.None;
            StartPosition = System.Windows.Forms.FormStartPosition.Manual;
            Bounds = System.Windows.Forms.SystemInformation.VirtualScreen;
            BackColor = System.Drawing.Color.Black;
            Opacity = 0.28;
            ShowInTaskbar = false;
            TopMost = true;
            Cursor = System.Windows.Forms.Cursors.Cross;
            KeyPreview = true;
            DoubleBuffered = true;
        }

        protected override void OnMouseDown(System.Windows.Forms.MouseEventArgs e)
        {
            if (e.Button != System.Windows.Forms.MouseButtons.Left) return;
            _start = _end = e.Location;
            _dragging = true;
            Capture = true;
            Invalidate();
        }

        protected override void OnMouseMove(System.Windows.Forms.MouseEventArgs e)
        {
            if (!_dragging) return;
            _end = e.Location;
            Invalidate();
        }

        protected override void OnMouseUp(System.Windows.Forms.MouseEventArgs e)
        {
            if (!_dragging || e.Button != System.Windows.Forms.MouseButtons.Left) return;
            _end = e.Location;
            _dragging = false;
            Capture = false;
            var rect = System.Drawing.Rectangle.FromLTRB(
                Math.Min(_start.X, _end.X), Math.Min(_start.Y, _end.Y),
                Math.Max(_start.X, _end.X), Math.Max(_start.Y, _end.Y));
            if (rect.Width < 4 || rect.Height < 4) return;
            rect.Offset(Bounds.Location);
            Selection = rect;
            DialogResult = System.Windows.Forms.DialogResult.OK;
            Close();
        }

        protected override void OnKeyDown(System.Windows.Forms.KeyEventArgs e)
        {
            if (e.KeyCode == System.Windows.Forms.Keys.Escape)
            {
                DialogResult = System.Windows.Forms.DialogResult.Cancel;
                Close();
            }
            base.OnKeyDown(e);
        }

        protected override void OnPaint(System.Windows.Forms.PaintEventArgs e)
        {
            base.OnPaint(e);
            if (!_dragging) return;
            var rect = System.Drawing.Rectangle.FromLTRB(
                Math.Min(_start.X, _end.X), Math.Min(_start.Y, _end.Y),
                Math.Max(_start.X, _end.X), Math.Max(_start.Y, _end.Y));
            using var fill = new System.Drawing.SolidBrush(System.Drawing.Color.FromArgb(35, 10, 132, 255));
            using var edge = new System.Drawing.Pen(System.Drawing.Color.FromArgb(240, 10, 132, 255), 2);
            e.Graphics.FillRectangle(fill, rect);
            e.Graphics.DrawRectangle(edge, rect);
        }
    }

    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
    private struct RECT { public int Left, Top, Right, Bottom; }

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern bool GetWindowRect(IntPtr hWnd, out RECT rect);
}

/// <summary>Newest download: blue arrow badge, label, file name, date and size.</summary>
public sealed class DownloadsWidget : WidgetBase
{
    private readonly TextBlock _title;
    private readonly TextBlock _meta;
    private int _tick;

    public override string Id => "downloads";
    public override string Category => "apps";
    public override string DisplayName => "Downloads";
    public override double Aspect => 3.46;
    public override double CardWidth => 344;

    public DownloadsWidget()
    {
        var root = new Grid();
        root.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        var badge = new Border
        {
            Width = 29,
            Height = 29,
            CornerRadius = new CornerRadius(9),
            Background = new LinearGradientBrush(Color.FromRgb(0x4F, 0xAC, 0xFF), Color.FromRgb(0x0A, 0x6C, 0xE8), 90),
            Child = Fil.Icon("M8,3 V10.9 M4.7,7.6 L8,10.9 L11.3,7.6", 13.4, Brushes.White, 1.9),
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(8.3, 0, 0, 0)
        };
        Grid.SetColumn(badge, 0);
        root.Children.Add(badge);

        var text = new Grid { Margin = new Thickness(6.4, 7.2, 5, 0.8) };
        text.RowDefinitions.Add(new RowDefinition { Height = new GridLength(9.6) });
        text.RowDefinitions.Add(new RowDefinition { Height = new GridLength(11.6) });
        text.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

        var label = Fil.TrackedLabel("DOWNLOADS", 6.0, 0.4, Fil.Br("Lb.Text2"));
        label.VerticalAlignment = VerticalAlignment.Center;
        text.Children.Add(label);

        _title = Fil.Txt("endbar-0.1.10-64-bit.exe", 8.6, Fil.Br("Lb.Text"), FontWeights.SemiBold);
        _title.VerticalAlignment = VerticalAlignment.Center;
        Grid.SetRow(_title, 1);
        text.Children.Add(_title);

        _meta = Fil.Txt("29 Sept · 9.2 MB", 6.8, Fil.Br("Lb.Text2"), FontWeights.Medium);
        _meta.VerticalAlignment = VerticalAlignment.Top;
        Grid.SetRow(_meta, 2);
        text.Children.Add(_meta);

        Grid.SetColumn(text, 1);
        root.Children.Add(text);
        Content = root;
        Refresh();
    }

    public override void OnTick(AppRuntime rt)
    {
        try
        {
            _tick++;
            FilesStore.I.Touch();
            if (_tick % 10 == 0) Refresh();
        }
        catch { }
    }

    private void Refresh()
    {
        try
        {
            var row = FilesStore.I.Downloads.FirstOrDefault();
            if (row == null) return;
            _title.Text = row.Name;
            _meta.Text = $"{row.DateText} · {row.SizeText}";
        }
        catch { }
    }

    public override FrameworkElement CreateCard() => new DownloadsCard();
}

/// <summary>Current wallpaper as a rounded thumbnail.</summary>
public sealed class WallpaperGalleryWidget : WidgetBase
{
    private readonly Border _host;
    private ImageSource? _shown;
    private int _tick;

    public override string Id => "wallpaper-gallery";
    public override string Category => "apps";
    public override string DisplayName => "Wallpaper Gallery";
    public override double Aspect => 1.0;
    public override bool Chrome => false;

    public WallpaperGalleryWidget()
    {
        _host = new Border
        {
            CornerRadius = new CornerRadius(10),
            ClipToBounds = true,
            Background = Fallback(),
            Cursor = Cursors.Hand,
            Margin = new Thickness(1.4)
        };
        _host.MouseLeftButtonUp += (_, e) =>
        {
            try { ShellLink.Open("ms-settings:personalization-background"); } catch { }
            e.Handled = true;
        };
        Content = _host;
        Refresh();
    }

    private static Brush Fallback() => new LinearGradientBrush
    {
        StartPoint = new Point(0, 0),
        EndPoint = new Point(0.7, 1),
        GradientStops =
        {
            new GradientStop(Color.FromRgb(0xDA, 0xE8, 0xF2), 0),
            new GradientStop(Color.FromRgb(0x8F, 0xB6, 0xD4), 0.42),
            new GradientStop(Color.FromRgb(0x37, 0x6B, 0x9B), 0.72),
            new GradientStop(Color.FromRgb(0x1E, 0x3F, 0x62), 1)
        }
    };

    public override void OnTick(AppRuntime rt)
    {
        try
        {
            _tick++;
            FilesStore.I.Touch();
            if (_tick % 10 == 0) Refresh();
        }
        catch { }
    }

    private void Refresh()
    {
        try
        {
            var img = FilesStore.I.Wallpaper;
            if (img == null)
            {
                if (_shown != null)
                {
                    _shown = null;
                    _host.Background = Fallback();
                }
                return;
            }
            if (ReferenceEquals(img, _shown)) return;
            _shown = img;
            _host.Background = new ImageBrush(img) { Stretch = Stretch.UniformToFill };
        }
        catch { }
    }
}
