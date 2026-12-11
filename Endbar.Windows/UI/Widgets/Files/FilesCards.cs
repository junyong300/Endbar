using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using Endbar.Core;
using Endbar.Core.Native;

namespace Endbar.UI.Widgets;

/// <summary>A card that lists files (downloads / recent) with an open-folder action.</summary>
public class FileListCard : StackPanel
{
    private readonly StackPanel _rows;
    private readonly TextBlock _subtitle;
    private readonly Func<IReadOnlyList<FileRow>> _get;
    private readonly string _emptyText;

    public FileListCard(string title, string glyph, Color tint, Func<IReadOnlyList<FileRow>> get, string emptyText)
    {
        _get = get;
        _emptyText = emptyText;
        Width = 316;
        Margin = new Thickness(14);
        Orientation = Orientation.Vertical;

        var head = new Grid { Margin = new Thickness(0, 0, 0, 12) };
        head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        head.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        var icon = new Border
        {
            Width = 26, Height = 26, CornerRadius = new CornerRadius(8),
            Background = Ui.A(tint, 0.16),
            Child = Fil.Icon(glyph, 14, new SolidColorBrush(tint), 1.35),
            Margin = new Thickness(0, 0, 9, 0),
            VerticalAlignment = VerticalAlignment.Center
        };
        head.Children.Add(icon);

        var texts = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        texts.Children.Add(Fil.Txt(title, 13.5, Fil.Br("Eb.Text"), FontWeights.SemiBold));
        _subtitle = Fil.Txt("", 9.8, Fil.Br("Eb.Text3"), FontWeights.Medium);
        texts.Children.Add(_subtitle);
        Grid.SetColumn(texts, 1);
        head.Children.Add(texts);
        Children.Add(head);

        Children.Add(new Border { Height = 1, Background = Fil.Br("Eb.Line"), Margin = new Thickness(0, 0, 0, 6) });
        _rows = new StackPanel { Orientation = Orientation.Vertical };
        Children.Add(_rows);

        Loaded += (_, _) => Rebuild();
    }

    protected void Rebuild()
    {
        try
        {
            _rows.Children.Clear();
            var rows = _get();
            _subtitle.Text = rows.Count == 0 ? _emptyText : $"{rows.Count} item{(rows.Count == 1 ? "" : "s")}";
            if (rows.Count == 0)
            {
                _rows.Children.Add(Fil.Txt(_emptyText, 11, Fil.Br("Eb.Text3"), FontWeights.Medium));
                return;
            }
            foreach (var row in rows.Take(7)) _rows.Children.Add(Row(row));
        }
        catch { }
    }

    private FrameworkElement Row(FileRow row)
    {
        var g = new Grid { Height = 30, Cursor = Cursors.Hand, Background = Brushes.Transparent };
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var tint = Fil.TintFor(row.Name);
        var doc = new Border
        {
            Width = 20, Height = 20, CornerRadius = new CornerRadius(5),
            Background = Ui.A(tint, 0.16),
            Child = Fil.Doc(9, new SolidColorBrush(tint)),
            Margin = new Thickness(0, 0, 9, 0),
            VerticalAlignment = VerticalAlignment.Center
        };
        g.Children.Add(doc);

        var name = Fil.Txt(row.Name, 11, Fil.Br("Eb.Text"), FontWeights.Medium);
        name.TextTrimming = TextTrimming.CharacterEllipsis;
        Grid.SetColumn(name, 1);
        g.Children.Add(name);

        var meta = Fil.Num(row.Meta, 9.3, Fil.Br("Eb.Text3"));
        meta.Margin = new Thickness(8, 0, 0, 0);
        Grid.SetColumn(meta, 2);
        g.Children.Add(meta);

        g.MouseEnter += (_, _) => g.Background = Fil.Ovl(0.05);
        g.MouseLeave += (_, _) => g.Background = Brushes.Transparent;
        g.MouseLeftButtonUp += (_, e) =>
        {
            try { if (!string.IsNullOrEmpty(row.Path)) ShellLink.Open(row.Path); } catch { }
            e.Handled = true;
        };
        return g;
    }
}

/// <summary>The Recycle Bin panel: contents and an Empty action.</summary>
public sealed class RecycleBinCard : StackPanel
{
    private readonly StackPanel _rows;
    private readonly TextBlock _subtitle;
    private readonly Border _empty;

    public RecycleBinCard()
    {
        Width = 316;
        Margin = new Thickness(14);
        Orientation = Orientation.Vertical;

        var head = new Grid { Margin = new Thickness(0, 0, 0, 12) };
        head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        head.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var icon = new Border
        {
            Width = 26, Height = 26, CornerRadius = new CornerRadius(8),
            Background = Fil.Ovl(0.07),
            Child = Fil.Icon("M4.4,7.2 H11.6 M5.2,7.2 L5.65,13.4 A1,1 0 0,0 6.65,14.3 H9.35 A1,1 0 0,0 9.35,14.3 L10.35,7.2 M6.7,7.2 V5.7 A0.6,0.6 0 0,1 7.3,5.1 H8.7 A0.6,0.6 0 0,1 9.3,5.7 V7.2", 14, Fil.Br("Eb.Text2"), 1.2),
            Margin = new Thickness(0, 0, 9, 0),
            VerticalAlignment = VerticalAlignment.Center
        };
        head.Children.Add(icon);

        var texts = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        texts.Children.Add(Fil.Txt("Recycle Bin", 13.5, Fil.Br("Eb.Text"), FontWeights.SemiBold));
        _subtitle = Fil.Txt("Empty", 9.8, Fil.Br("Eb.Text3"), FontWeights.Medium);
        texts.Children.Add(_subtitle);
        Grid.SetColumn(texts, 1);
        head.Children.Add(texts);

        _empty = GhostButton("Empty", Med.C("Eb.Red"));
        _empty.MouseLeftButtonUp += (_, e) =>
        {
            try
            {
                if (FilesStore.I.EmptyBin()) Rebuild();
            }
            catch { }
            e.Handled = true;
        };
        Grid.SetColumn(_empty, 2);
        head.Children.Add(_empty);
        Children.Add(head);

        Children.Add(new Border { Height = 1, Background = Fil.Br("Eb.Line"), Margin = new Thickness(0, 0, 0, 6) });
        _rows = new StackPanel { Orientation = Orientation.Vertical };
        Children.Add(_rows);

        Loaded += (_, _) => Rebuild();
    }

    private void Rebuild()
    {
        try
        {
            _rows.Children.Clear();
            var s = FilesStore.I;
            _subtitle.Text = s.BinSummary;
            _empty.Opacity = s.BinCount > 0 ? 1 : 0.4;
            _empty.IsHitTestVisible = s.BinCount > 0;
            var rows = s.BinRows;
            if (rows.Count == 0)
            {
                _rows.Children.Add(Fil.Txt("Nothing in the bin", 11, Fil.Br("Eb.Text3"), FontWeights.Medium));
                return;
            }
            foreach (var row in rows.Take(7))
            {
                var g = new Grid { Height = 30 };
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                var tint = Fil.TintFor(row.Name);
                g.Children.Add(new Border
                {
                    Width = 20, Height = 20, CornerRadius = new CornerRadius(5),
                    Background = Ui.A(tint, 0.16),
                    Child = Fil.Doc(9, new SolidColorBrush(tint)),
                    Margin = new Thickness(0, 0, 9, 0),
                    VerticalAlignment = VerticalAlignment.Center
                });
                var name = Fil.Txt(row.Name, 11, Fil.Br("Eb.Text"), FontWeights.Medium);
                Grid.SetColumn(name, 1);
                g.Children.Add(name);
                var meta = Fil.Num(row.Meta, 9.3, Fil.Br("Eb.Text3"));
                meta.Margin = new Thickness(8, 0, 0, 0);
                Grid.SetColumn(meta, 2);
                g.Children.Add(meta);
                _rows.Children.Add(g);
            }
        }
        catch { }
    }

    private static Border GhostButton(string text, Color color) => StyleButton(text, color);

    private static Border StyleButton(string text, Color color)
    {
        var label = new TextBlock
        {
            Text = text,
            FontSize = 10,
            FontWeight = FontWeights.SemiBold,
            Foreground = new SolidColorBrush(color),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
        var shell = new Border
        {
            CornerRadius = new CornerRadius(7),
            Background = Ui.A(color, 0.14),
            Padding = new Thickness(10, 4, 10, 4),
            Child = label,
            Cursor = Cursors.Hand,
            VerticalAlignment = VerticalAlignment.Center
        };
        shell.MouseEnter += (_, _) => shell.Background = Ui.A(color, 0.22);
        shell.MouseLeave += (_, _) => shell.Background = Ui.A(color, 0.14);
        return shell;
    }
}

/// <summary>Downloads panel: newest files from the Downloads folder.</summary>
public sealed class DownloadsCard : FileListCard
{
    public DownloadsCard() : base(
        "Downloads",
        "M8,2.6 V10.9 M4.6,7.5 L8,10.9 L11.4,7.5 M4.4,13.4 H11.6",
        Color.FromRgb(0x0A, 0x84, 0xFF),
        () => FilesStore.I.Downloads,
        "No downloads yet")
    {
        Loaded += (_, _) => FilesStore.I.Touch(force: true);
    }
}

/// <summary>Recently opened panel: the last files touched in Downloads / Screenshots.</summary>
public sealed class RecentFilesCard : FileListCard
{
    public RecentFilesCard() : base(
        "Recently Opened",
        "M8.6,3.1 A4.9,4.9 0 1,0 12.9,8.8 M8.6,3.1 V7.4 L11.3,9.1 M3.9,5.2 L3.4,2.9 L5.7,3.4",
        Color.FromRgb(0x64, 0xD2, 0xFF),
        () => FilesStore.I.Recent,
        "Nothing opened yet")
    {
        Loaded += (_, _) => FilesStore.I.Touch(force: true);
    }
}

/// <summary>All installed apps in a grid, opened with a click.</summary>
public sealed class AppsCard : StackPanel
{
    public AppsCard()
    {
        Width = 316;
        Margin = new Thickness(14);
        Orientation = Orientation.Vertical;

        var head = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 10) };
        head.Children.Add(new Border
        {
            Width = 26, Height = 26, CornerRadius = new CornerRadius(8),
            Background = Fil.Ovl(0.07),
            Child = Fil.Icon("M3.4,3.4 H7.4 V7.4 H3.4 Z M8.6,3.4 H12.6 V7.4 H8.6 Z M3.4,8.6 H7.4 V12.6 H3.4 Z M8.6,8.6 H12.6 V12.6 H8.6 Z", 13, Fil.Br("Eb.Text"), 1.2),
            Margin = new Thickness(0, 0, 9, 0),
            VerticalAlignment = VerticalAlignment.Center
        });
        var texts = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        texts.Children.Add(Fil.Txt("Apps", 13.5, Fil.Br("Eb.Text"), FontWeights.SemiBold));
        var count = Fil.Txt("", 9.8, Fil.Br("Eb.Text3"), FontWeights.Medium);
        texts.Children.Add(count);
        head.Children.Add(texts);
        Children.Add(head);
        Children.Add(new Border { Height = 1, Background = Fil.Br("Eb.Line"), Margin = new Thickness(0, 0, 0, 8) });

        var grid = new UniformGrid { Columns = 4 };
        try
        {
            var apps = AppsService.I.All.Count > 0 ? AppsService.I.All : AppsService.I.Pinned;
            count.Text = $"{apps.Count} installed";
            foreach (var app in apps.Take(16)) grid.Children.Add(AppCell(app));
        }
        catch { }
        Children.Add(grid);
    }

    private static FrameworkElement AppCell(StartApp app)
    {
        var panel = new StackPanel { Margin = new Thickness(2, 4, 2, 4), Cursor = Cursors.Hand };
        var icon = app.Icon ?? IconUtil.FromFile(app.Path);
        panel.Children.Add(new Border
        {
            Width = 34, Height = 34, CornerRadius = new CornerRadius(9),
            Background = Brushes.Transparent,
            HorizontalAlignment = HorizontalAlignment.Center,
            Child = icon != null
                ? new Image { Source = icon, Stretch = Stretch.UniformToFill }
                : AppsTile.LetterIcon(app.Name, Color.FromRgb(0x5E, 0x5C, 0xE6), 30)
        });
        var name = Fil.Txt(app.Name, 8.6, Fil.Br("Eb.Text2"), FontWeights.Medium);
        name.HorizontalAlignment = HorizontalAlignment.Center;
        name.TextAlignment = TextAlignment.Center;
        name.MaxWidth = 68;
        name.Margin = new Thickness(0, 4, 0, 0);
        panel.Children.Add(name);
        panel.MouseLeftButtonUp += (_, e) =>
        {
            try { StartAppLauncher.Launch(app); } catch { }
            e.Handled = true;
        };
        return panel;
    }
}
