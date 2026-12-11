using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;

namespace Endbar.Mac.Widgets;

/// <summary>Newest file in Downloads / Desktop / Documents, with a clickable list.</summary>
public sealed class FilesWidget : MacWidget
{
    private readonly TextBlock _name;
    private readonly TextBlock _meta;
    private IReadOnlyList<RecentFile> _files = Array.Empty<RecentFile>();
    private DateTime _scanned = DateTime.MinValue;

    public override string Id => "recent-files";
    public override string Category => "files";
    public override string DisplayName => "Recent Files";
    public override double Aspect => 3.0;

    public FilesWidget()
    {
        _name = MacUi.Text("No recent files", 10.5, Res("Eb.Text"), FontWeight.Medium);
        _name.MaxWidth = 150;
        _meta = MacUi.Text("", 8.4, Res("Eb.Text3"));
        var stack = new StackPanel { Orientation = Orientation.Vertical, Spacing = 1, VerticalAlignment = VerticalAlignment.Center };
        stack.Children.Add(_name);
        stack.Children.Add(_meta);
        var glyph = MacUi.Text("📄", 14, Res("Eb.Text3"));
        Content = new Border { Child = MacUi.Row(7, glyph, stack), Padding = new Thickness(7, 0, 7, 0) };
        _files = MacRecents.Scan();
        _scanned = DateTime.UtcNow;
        Update();
    }

    public override void OnTick(MacRuntime rt)
    {
        if ((DateTime.UtcNow - _scanned).TotalSeconds < 20) return;
        _scanned = DateTime.UtcNow;
        _files = MacRecents.Scan();
        Update();
    }

    private void Update()
    {
        var latest = _files.FirstOrDefault();
        if (latest is null)
        {
            _name.Text = "No recent files";
            _meta.Text = "";
            return;
        }
        _name.Text = latest.Name;
        _meta.Text = latest.Folder + " · " + MacRecents.Age(latest.Modified, DateTime.Now);
    }

    public override Control CreateCard()
    {
        var root = new StackPanel { Spacing = 8, Width = 340 };
        root.Children.Add(MacUi.Text("Recent files", 14, Res("Eb.Text"), FontWeight.SemiBold));
        var list = new StackPanel { Spacing = 2 };
        root.Children.Add(new ScrollViewer { Content = list, MaxHeight = 280 });

        void Build()
        {
            list.Children.Clear();
            _files = MacRecents.Scan(10);
            if (_files.Count == 0)
            {
                list.Children.Add(MacUi.Text("Nothing changed recently in Downloads, Desktop or Documents.", 11, Res("Eb.Text3")));
                return;
            }

            foreach (var file in _files)
            {
                var title = MacUi.Text(file.Name, 11.5, Res("Eb.Text"));
                title.TextTrimming = TextTrimming.CharacterEllipsis;
                var meta = MacUi.Text($"{file.Folder} · {MacRecents.Age(file.Modified, DateTime.Now)}", 9.5, Res("Eb.Text3"));
                var row = new Border
                {
                    Padding = new Thickness(8, 5, 8, 5),
                    CornerRadius = new CornerRadius(7),
                    Cursor = new Cursor(StandardCursorType.Hand),
                    Child = new StackPanel { Spacing = 1, Children = { title, meta } }
                };
                row.PointerEntered += (_, _) => row.Background = Res("Eb.Hover");
                row.PointerExited += (_, _) => row.Background = Brushes.Transparent;
                row.PointerPressed += (_, _) => MacRecents.Open(file.Path);
                list.Children.Add(row);
            }
        }

        Build();
        var refresh = MacUi.Flat("Rescan", () =>
        {
            _scanned = DateTime.MinValue;
            Build();
        });
        root.Children.Add(MacUi.Row(8, refresh, MacUi.Text("Click a file to open it", 9.5, Res("Eb.Text3"))));

        return new Border
        {
            Padding = new Thickness(16),
            CornerRadius = new CornerRadius(14),
            Background = Res("Eb.Panel"),
            BorderBrush = Res("Eb.Line"),
            BorderThickness = new Thickness(1),
            Child = root
        };
    }
}

