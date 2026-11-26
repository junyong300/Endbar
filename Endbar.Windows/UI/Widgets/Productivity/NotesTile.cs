using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Endbar.Core;

namespace Endbar.UI.Widgets;

/// <summary>Notes: your latest note, one click from editing.</summary>
public sealed class NotesTile : WidgetBase
{
    private readonly TextBlock _title;
    private readonly TextBlock _preview;
    private readonly Note? _unused;

    public override string Id => "notes";
    public override string Category => "productivity";
    public override string DisplayName => "Notes";
    public override double Aspect => 3.57;
    public override Color? Tint => Theme.ColorOf("Lb.Yellow");
    public override double CardWidth => 440;

    public NotesTile()
    {
        var root = new Grid();
        root.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        root.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var icon = NoteIcon();
        icon.Margin = new Thickness(8, 0, 0, 0);
        icon.VerticalAlignment = VerticalAlignment.Center;
        Grid.SetColumn(icon, 0);
        root.Children.Add(icon);

        var col = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 4, 0) };
        _title = ProdKit.T("Meeting notes", 8.4, Theme.Brush("Lb.Text"), FontWeights.SemiBold);
        _preview = ProdKit.T("Discuss launch timeline and assign…", 6.2, Theme.Brush("Lb.Text2"));
        _preview.TextWrapping = TextWrapping.Wrap;
        _preview.LineHeight = 7.4;
        _preview.LineStackingStrategy = LineStackingStrategy.BlockLineHeight;
        _preview.MaxHeight = 15.2;
        _preview.MaxWidth = 74;
        _preview.Margin = new Thickness(0, 1, 0, 0);
        col.Children.Add(_title);
        col.Children.Add(_preview);
        Grid.SetColumn(col, 1);
        root.Children.Add(col);

        var edit = ProdKit.RoundButton(15, Ui.A(Colors.White, 0.10), ProdKit.Shape(ProdKit.PencilData, 6.6, 6.6, Theme.Brush("Lb.Text")));
        edit.Margin = new Thickness(0, 0, 6, 0);
        Grid.SetColumn(edit, 2);
        root.Children.Add(edit);

        Content = root;
    }

    /// <summary>The little yellow page glyph from the reference tile.</summary>
    public static FrameworkElement NoteIcon()
    {
        var page = new Border
        {
            Width = 29,
            Height = 27,
            CornerRadius = new CornerRadius(4.5),
            Background = new SolidColorBrush(Color.FromRgb(0xF1, 0xEC, 0xE3)),
            ClipToBounds = true,
            Margin = new Thickness(0, 0, 0, 0)
        };
        var g = new Grid();
        var header = new Border
        {
            Height = 8.5,
            CornerRadius = new CornerRadius(4, 4, 0, 0),
            Background = new SolidColorBrush(Color.FromRgb(0xFF, 0xD6, 0x0A)),
            VerticalAlignment = VerticalAlignment.Top
        };
        g.Children.Add(header);
        var lines = new StackPanel { VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(4, 0, 4, 4) };
        for (int i = 0; i < 4; i++)
        {
            lines.Children.Add(new Border
            {
                Height = 0.9,
                Background = new SolidColorBrush(Color.FromRgb(0xBD, 0xB5, 0xA7)),
                Margin = new Thickness(0, 1.1, i % 2 == 0 ? 4 : 10, 0)
            });
        }
        g.Children.Add(lines);
        page.Child = g;
        return page;
    }

    public override void OnTick(AppRuntime rt)
    {
        try
        {
            var latest = NotesStore.I.Latest;
            _title.Text = latest?.Title ?? "No notes yet";
            var body = latest?.Body ?? "";
            _preview.Text = string.IsNullOrWhiteSpace(body) ? "Tap to write a note" : body.Replace("\r", " ").Replace("\n", " ");
        }
        catch { }
    }

    public override FrameworkElement? CreateCard() => new NotesCard();
}

/// <summary>Notes card: title + body editor with the list of notes underneath.</summary>
public sealed class NotesCard : Border
{
    private readonly TextBox _title;
    private readonly TextBox _body;
    private readonly StackPanel _list;
    private readonly TextBlock _status;
    private readonly TextBlock _date;
    private Note? _current;
    private bool _loading;

    public NotesCard()
    {
        Padding = new Thickness(14);
        Width = 440;
        var root = new StackPanel();

        var header = new Grid();
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        header.Children.Add(ProdKit.CardTitle("Notes"));
        var right = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        _status = ProdKit.T("Saved", 10, Theme.Brush("Lb.Text3"));
        _status.Margin = new Thickness(0, 0, 10, 0);
        right.Children.Add(_status);
        var add = ProdKit.PillButton("New note", () =>
        {
            Flush();
            _current = NotesStore.I.Create("Untitled note");
            Load(_current);
        }, accent: true);
        right.Children.Add(add);
        Grid.SetColumn(right, 1);
        header.Children.Add(right);
        root.Children.Add(header);

        _title = new TextBox
        {
            FontSize = 17,
            FontWeight = FontWeights.SemiBold,
            Foreground = Theme.Brush("Lb.Text"),
            CaretBrush = Theme.Brush("Lb.Text"),
            Background = Brushes.Transparent,
            BorderThickness = new Thickness(0),
            Padding = new Thickness(0),
            Margin = new Thickness(0, 12, 0, 0),
            Text = "Meeting notes"
        };
        root.Children.Add(_title);
        _date = ProdKit.T("", 10, Theme.Brush("Lb.Text3"));
        _date.Margin = new Thickness(0, 2, 0, 8);
        root.Children.Add(_date);

        _body = new TextBox
        {
            FontSize = 12.5,
            Foreground = Theme.Brush("Lb.Text2"),
            CaretBrush = Theme.Brush("Lb.Text"),
            Background = Ui.A(Colors.White, 0.05),
            BorderThickness = new Thickness(0),
            Padding = new Thickness(10),
            AcceptsReturn = true,
            TextWrapping = TextWrapping.Wrap,
            Height = 170,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto
        };
        var bodyHost = new Border { CornerRadius = new CornerRadius(9), Child = _body };
        root.Children.Add(bodyHost);

        var actions = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 10, 0, 0) };
        var save = ProdKit.PillButton("Save", () => { Flush(); _status.Text = "Saved"; }, accent: true);
        save.Margin = new Thickness(0, 0, 6, 0);
        var del = ProdKit.PillButton("Delete", () =>
        {
            if (_current == null) return;
            NotesStore.I.Delete(_current);
            _current = NotesStore.I.Latest;
            Load(_current);
        });
        actions.Children.Add(save);
        actions.Children.Add(del);
        root.Children.Add(actions);

        root.Children.Add(ProdKit.Line());
        root.Children.Add(ProdKit.SectionLabel("All notes"));
        _list = new StackPanel();
        root.Children.Add(_list);

        Child = root;
        Loaded += (_, _) => { if (_current == null) Load(NotesStore.I.Latest); };
        Unloaded += (_, _) => Flush();
        RebuildList();
        Load(NotesStore.I.Latest);
    }

    private void Load(Note? note)
    {
        _loading = true;
        _current = note;
        _title.Text = note?.Title ?? "";
        _body.Text = note?.Body ?? "";
        _date.Text = note == null ? "" : "Edited " + Human(note.UpdatedAt);
        _loading = false;
        RebuildList();
    }

    private static string Human(DateTime when)
    {
        var d = DateTime.Now - when;
        if (d.TotalMinutes < 1) return "just now";
        if (d.TotalMinutes < 60) return $"{(int)d.TotalMinutes} min ago";
        if (d.TotalHours < 24) return $"{(int)d.TotalHours} h ago";
        if (d.TotalDays < 7) return $"{(int)d.TotalDays} d ago";
        return when.ToString("d MMM yyyy");
    }

    private void Flush()
    {
        if (_loading || _current == null) return;
        var title = _title.Text?.Trim();
        var body = _body.Text ?? "";
        if (title == _current.Title && body == _current.Body) return;
        _current.Title = string.IsNullOrEmpty(title) ? "Untitled note" : title;
        _current.Body = body;
        NotesStore.I.Touch(_current);
        _date.Text = "Edited just now";
        _status.Text = "Saved";
        RebuildList();
    }

    private void RebuildList()
    {
        _list.Children.Clear();
        foreach (var note in NotesStore.I.Notes.Take(6))
        {
            var n = note;
            var row = new Grid { Height = 34, Cursor = System.Windows.Input.Cursors.Hand };
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var t = ProdKit.T(n.Title, 12, Theme.Brush("Lb.Text"), n == _current ? FontWeights.SemiBold : FontWeights.Normal);
            row.Children.Add(t);
            var when = ProdKit.T(Human(n.UpdatedAt), 10, Theme.Brush("Lb.Text3"), null, TextAlignment.Right);
            Grid.SetColumn(when, 1);
            row.Children.Add(when);
            row.MouseLeftButtonUp += (_, e) =>
            {
                e.Handled = true;
                Flush();
                Load(n);
            };
            _list.Children.Add(row);
        }
        if (_list.Children.Count == 0)
            _list.Children.Add(ProdKit.T("No notes yet.", 11, Theme.Brush("Lb.Text3")));
    }
}
