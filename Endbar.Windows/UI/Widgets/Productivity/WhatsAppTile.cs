using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using Endbar.Core;

namespace Endbar.UI.Widgets;

/// <summary>WhatsApp: unread count and who wrote last.</summary>
public sealed class WhatsAppTile : WidgetBase
{
    private readonly TextBlock _count;
    private readonly TextBlock _who;

    public override string Id => "whatsapp";
    public override string Category => "productivity";
    public override string DisplayName => "WhatsApp";
    public override double Aspect => 2.81;
    public override Color? Tint => Color.FromRgb(0x25, 0xD3, 0x66);
    public override double CardWidth => 360;

    public override void Configure(IReadOnlyDictionary<string, string> settings)
    {
    }

    public WhatsAppTile()
    {
        var root = new Grid();
        root.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        var icon = WhatsAppIcon(32);
        icon.Margin = new Thickness(6.3, 0, 0, 0);
        icon.VerticalAlignment = VerticalAlignment.Center;
        Grid.SetColumn(icon, 0);
        root.Children.Add(icon);

        var col = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(6.5, 0, 6, 0) };
        _count = ProdKit.Num("3", 15, Theme.Brush("Lb.Text"));
        _count.FontFamily = Ui.NumFont;
        _who = ProdKit.T("Anna", 8, Theme.Brush("Lb.Text2"), FontWeights.Medium);
        _who.Margin = new Thickness(0, -1.5, 0, 0);
        col.Children.Add(_count);
        col.Children.Add(_who);
        Grid.SetColumn(col, 1);
        root.Children.Add(col);

        Content = root;
    }

    /// <summary>Green rounded-square WhatsApp glyph.</summary>
    public static FrameworkElement WhatsAppIcon(double size)
    {
        var green = new SolidColorBrush(Color.FromRgb(0x25, 0xD3, 0x66));
        var g = new Grid { Width = size, Height = size };
        g.Children.Add(new Border
        {
            Width = size,
            Height = size,
            CornerRadius = new CornerRadius(size * 0.27),
            Background = green
        });
        var scale = size / 32.0;
        var path = new Path
        {
            Data = Geometry.Parse(
                "M16 5.4c-5.8 0-10.5 4.7-10.5 10.5 0 1.9 0.5 3.7 1.5 5.3L5.4 26l4.9-1.5c1.5 0.9 3.3 1.4 5.1 1.4 5.8 0 10.5-4.7 10.5-10.5S21.8 5.4 16 5.4z"),
            Stroke = Brushes.White,
            StrokeThickness = 1.7 * scale,
            StrokeLineJoin = PenLineJoin.Round,
            Fill = Brushes.Transparent,
            Stretch = Stretch.Uniform,
            Width = size,
            Height = size,
            Margin = new Thickness(size * 0.16)
        };
        var handset = new Path
        {
            Data = Geometry.Parse(
                "M12.4 12.6c0.7 1.4 2.2 2.9 3.6 3.6l1.3-1.3c0.3-0.3 0.7-0.3 1-0.1l2.2 1.1c0.3 0.2 0.5 0.6 0.3 0.9-0.4 1.5-1.7 2.6-3.3 2.4-3.1-0.3-5.7-2.9-6-6-0.1-1.6 0.9-2.9 2.4-3.3 0.4-0.1 0.8 0.1 0.9 0.4l1.1 2.2c0.2 0.4 0.1 0.7-0.1 1l-1.4 1.3z"),
            Fill = Brushes.White,
            Stretch = Stretch.Uniform,
            Width = size * 0.5,
            Height = size * 0.5,
            Margin = new Thickness(size * 0.19, size * 0.15, 0, 0),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
        g.Children.Add(path);
        g.Children.Add(handset);
        return g;
    }

    public override void OnTick(AppRuntime rt)
    {
        try
        {
            var m = WhatsAppStore.I;
            int unread = m.Unread; _ = unread;
            _count.Text = m.Messages.Count > 0 ? m.Messages[0].Unread.ToString() : "0";
            _count.Foreground = unread > 0 ? Theme.Brush("Lb.Text") : Theme.Brush("Lb.Text2");
            _who.Text = m.Messages.Count > 0 ? m.Messages[0].Sender : "No unread";
        }
        catch { }
    }

    public override FrameworkElement? CreateCard() => new WhatsAppCard();
}

/// <summary>Placeholder message list for WhatsApp (read from Windows notifications in the product).</summary>
public sealed class WhatsAppStore
{
    private static WhatsAppStore? _i;
    public static WhatsAppStore I => _i ??= new WhatsAppStore();

    public sealed record Message(string Sender, string Preview, string Time, int Unread, Color Color);

    public int Unread => Messages.Sum(m => m.Unread);
    public string LastSender => Messages.Count == 0 ? "No unread" : Messages[0].Sender;

    public readonly List<Message> Messages = new()
    {
        new Message("Anna", "The 0.1.11 build looks good — shipping tomorrow?", "14:32", 3, Color.FromRgb(0xFF, 0x6B, 0x35)),
        new Message("Design team", "Latest mockups for the flip clock are in Figma.", "13:58", 2, Color.FromRgb(0xBF, 0x5A, 0xF2)),
        new Message("Sam Rivera", "Can you send the payout schedule?", "12:04", 0, Color.FromRgb(0x0A, 0x84, 0xFF)),
        new Message("Mum", "Call me when you're free ❤", "11:20", 0, Color.FromRgb(0x30, 0xD1, 0x58)),
        new Message("Ops alerts", "Deploy #482 completed in 1m 12s.", "09:47", 0, Color.FromRgb(0x64, 0xD2, 0xFF))
    };
}

/// <summary>WhatsApp card: the unread conversation list.</summary>
public sealed class WhatsAppCard : Border
{
    private readonly StackPanel _list;
    private readonly TextBlock _summary;

    public WhatsAppCard()
    {
        Padding = new Thickness(14);
        Width = 360;
        var root = new StackPanel();

        var header = new Grid();
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var titleRow = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        titleRow.Children.Add(WhatsAppTile.WhatsAppIcon(18));
        var title = ProdKit.CardTitle("WhatsApp");
        title.Margin = new Thickness(8, 0, 0, 0);
        titleRow.Children.Add(title);
        header.Children.Add(titleRow);
        _summary = ProdKit.T("", 11, Theme.Brush("Lb.Text2"), FontWeights.Medium, TextAlignment.Right);
        Grid.SetColumn(_summary, 1);
        header.Children.Add(_summary);
        root.Children.Add(header);

        root.Children.Add(ProdKit.Line());
        _list = new StackPanel();
        root.Children.Add(_list);

        var foot = ProdKit.T("Read from Windows notifications · placeholder data", 9.5, Theme.Brush("Lb.Text3"));
        foot.Margin = new Thickness(0, 10, 0, 0);
        root.Children.Add(foot);

        Child = root;
        Rebuild();
    }

    private void Rebuild()
    {
        var store = WhatsAppStore.I;
        _summary.Text = store.Unread == 0 ? "All caught up" : $"{store.Unread} unread";
        _list.Children.Clear();
        foreach (var m in store.Messages)
        {
            var row = new Grid { Height = 52, Cursor = System.Windows.Input.Cursors.Hand };
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var avatar = new Border
            {
                Width = 30,
                Height = 30,
                CornerRadius = new CornerRadius(15),
                Background = new SolidColorBrush(m.Color),
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 10, 0),
                Child = ProdKit.T(m.Sender.Length > 0 ? m.Sender[..1] : "?", 12, Brushes.White, FontWeights.SemiBold, TextAlignment.Center)
            };
            ((TextBlock)avatar.Child).HorizontalAlignment = HorizontalAlignment.Center;
            row.Children.Add(avatar);

            var mid = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            mid.Children.Add(ProdKit.T(m.Sender, 12.5, Theme.Brush("Lb.Text"), FontWeights.SemiBold));
            var preview = ProdKit.T(m.Preview, 10.5, Theme.Brush("Lb.Text3"));
            preview.Margin = new Thickness(0, 1, 0, 0);
            mid.Children.Add(preview);
            Grid.SetColumn(mid, 1);
            row.Children.Add(mid);

            var right = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 0, 0) };
            var time = ProdKit.T(m.Time, 10, Theme.Brush("Lb.Text3"), null, TextAlignment.Right);
            time.HorizontalAlignment = HorizontalAlignment.Right;
            right.Children.Add(time);
            if (m.Unread > 0)
            {
                var badge = new Border
                {
                    CornerRadius = new CornerRadius(8),
                    Background = new SolidColorBrush(Color.FromRgb(0x25, 0xD3, 0x66)),
                    Padding = new Thickness(5, 1, 5, 1),
                    HorizontalAlignment = HorizontalAlignment.Right,
                    Margin = new Thickness(0, 4, 0, 0),
                    Child = ProdKit.T(m.Unread.ToString(), 9.5, Brushes.White, FontWeights.Bold, TextAlignment.Center)
                };
                right.Children.Add(badge);
            }
            Grid.SetColumn(right, 2);
            row.Children.Add(right);

            _list.Children.Add(row);
        }
    }
}
