using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Endbar.Core;
using Endbar.UI.Widgets;

namespace Endbar.UI.Island;

/// <summary>Clipboard history: search, copy, pin, delete.</summary>
public sealed class ClipboardPage : IIslandPage
{
    private readonly Grid _view;
    private readonly TextBox _search;
    private readonly StackPanel _list;
    private readonly ScrollViewer _scroll;
    private string _signature = "";

    public string Id => "clipboard";
    public string Title => "Clipboard";
    public string Glyph => IslandGlyphs.Clipboard;
    public double PreferredHeight => 402;
    public FrameworkElement View => _view;

    public ClipboardPage()
    {
        _view = new Grid();
        _view.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        _view.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

        var head = new Grid { Margin = new Thickness(0, 0, 0, 8) };
        head.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        _search = new TextBox
        {
            FontSize = 12,
            Foreground = IslandPalette.Text,
            CaretBrush = IslandPalette.Text,
            Background = Brushes.Transparent,
            BorderThickness = new Thickness(0),
            Padding = new Thickness(0),
            VerticalContentAlignment = VerticalAlignment.Center,
            Height = 30,
            ToolTip = "Filter history"
        };
        _search.TextChanged += (_, _) => Rebuild(force: true);
        var searchHost = new Grid { Margin = new Thickness(0, 0, 10, 0) };
        searchHost.Children.Add(new Border
        {
            CornerRadius = new CornerRadius(10),
            Background = IslandPalette.Card,
            BorderBrush = IslandPalette.Line,
            BorderThickness = new Thickness(0.7),
            Padding = new Thickness(30, 0, 10, 0)
        });
        var searchIcon = IslandGlyphs.Icon(IslandGlyphs.Search, 13, IslandPalette.Text3, 1.4);
        searchIcon.HorizontalAlignment = HorizontalAlignment.Left;
        searchIcon.Margin = new Thickness(10, 0, 0, 0);
        searchHost.Children.Add(searchIcon);
        searchHost.Children.Add(_search);
        Grid.SetColumn(searchHost, 0);
        head.Children.Add(searchHost);

        var clear = IslandUi.RoundButton("Clear", IslandPalette.Alpha(Colors.White, 0.07), IslandPalette.Text2,
            () => { ClipboardHistory.I.Clear(); Rebuild(force: true); }, 26, 12);
        Grid.SetColumn(clear, 1);
        head.Children.Add(clear);
        Grid.SetRow(head, 0);
        _view.Children.Add(head);

        _list = new StackPanel();
        _scroll = IslandUi.Scroll(_list);
        Grid.SetRow(_scroll, 1);
        _view.Children.Add(_scroll);

        _search.GotKeyboardFocus += (_, _) => { _search.Text = ""; };
    }

    public void Activate() => Rebuild(force: true);
    public void Deactivate() { }
    public void Refresh(AppRuntime rt) => Rebuild(force: false);

    private void Rebuild(bool force)
    {
        var items = ClipboardHistory.I.Search(_search.Text).Take(40).ToList();
        var signature = string.Join("|", items.Select(i => i.Text.GetHashCode() + (i.Pinned ? "p" : "")));
        if (!force && signature == _signature) return;
        _signature = signature;

        _list.Children.Clear();
        if (items.Count == 0)
        {
            var empty = new StackPanel { Margin = new Thickness(0, 40, 0, 0) };
            var glyph = IslandGlyphs.Icon(IslandGlyphs.Clipboard, 26, IslandPalette.Text3, 1.2);
            glyph.HorizontalAlignment = HorizontalAlignment.Center;
            empty.Children.Add(glyph);
            var text = IslandPalette.Txt("Copy something and it lands here", 12.5, IslandPalette.Text2, FontWeights.Medium);
            text.HorizontalAlignment = HorizontalAlignment.Center;
            text.Margin = new Thickness(0, 10, 0, 0);
            empty.Children.Add(text);
            _list.Children.Add(empty);
            return;
        }

        foreach (var item in items)
            _list.Children.Add(Row(item));
    }

    private FrameworkElement Row(ClipItem item)
    {
        var border = new Border
        {
            CornerRadius = new CornerRadius(11),
            Background = IslandPalette.Card,
            BorderBrush = IslandPalette.Line,
            BorderThickness = new Thickness(0.7),
            Padding = new Thickness(11, 7, 8, 7),
            Margin = new Thickness(0, 0, 0, 5)
        };
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var text = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        var preview = IslandPalette.Txt(item.Preview, 11.5, IslandPalette.Text, FontWeights.Medium);
        preview.MaxHeight = 32;
        preview.TextWrapping = TextWrapping.Wrap;
        text.Children.Add(preview);
        var meta = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 2, 0, 0) };
        meta.Children.Add(IslandPalette.Txt(item.Subtitle, 9.5, IslandPalette.Text3, FontWeights.Medium));
        var when = IslandPalette.Txt("· " + Ago(item.At), 9.5, IslandPalette.Text3);
        when.Margin = new Thickness(5, 0, 0, 0);
        meta.Children.Add(when);
        text.Children.Add(meta);
        Grid.SetColumn(text, 0);
        grid.Children.Add(text);

        var buttons = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        var pin = IslandUi.IconButton(IslandGlyphs.Pin, () => { ClipboardHistory.I.TogglePin(item); Rebuild(force: true); }, 24, 12,
            item.Pinned ? IslandPalette.Alpha(Theme.Accent, 0.22) : null);
        var del = IslandUi.IconButton(IslandGlyphs.Close, () => { ClipboardHistory.I.Delete(item); Rebuild(force: true); }, 24, 11);
        buttons.Children.Add(pin);
        buttons.Children.Add(del);
        Grid.SetColumn(buttons, 1);
        grid.Children.Add(buttons);

        border.Child = grid;
        border.Cursor = Cursors.Hand;
        border.MouseLeftButtonUp += (_, e) =>
        {
            if (e.OriginalSource is DependencyObject source && FindAncestor<IslandButton>(source) != null) return;
            ClipboardHistory.I.Copy(item);
            IslandActions.Current?.Toast("Copied", item.Preview.Length > 42 ? item.Preview[..42] + "…" : item.Preview);
            e.Handled = true;
        };
        return border;
    }

    private static T? FindAncestor<T>(DependencyObject node) where T : DependencyObject
    {
        while (node != null)
        {
            if (node is T match) return match;
            node = VisualTreeHelper.GetParent(node);
        }
        return null;
    }

    private static string Ago(DateTime at)
    {
        var span = DateTime.Now - at;
        if (span.TotalMinutes < 1) return "now";
        if (span.TotalHours < 1) return (int)span.TotalMinutes + "m";
        if (span.TotalDays < 1) return (int)span.TotalHours + "h";
        return (int)span.TotalDays + "d";
    }
}

/// <summary>Quick notes: list on the left, editor on the right.</summary>
public sealed class NotesPage : IIslandPage
{
    private readonly Grid _view;
    private readonly StackPanel _list;
    private readonly TextBox _title;
    private readonly TextBox _body;
    private readonly TextBlock _stamp;
    private Note? _current;
    private string _signature = "";

    public string Id => "notes";
    public string Title => "Notes";
    public string Glyph => IslandGlyphs.Note;
    public double PreferredHeight => 402;
    public FrameworkElement View => _view;

    public NotesPage()
    {
        _view = new Grid();
        _view.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(168) });
        _view.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        var left = new Grid { Margin = new Thickness(0, 0, 12, 0) };
        left.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        left.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        var newNote = IslandUi.RoundButton("+ New note", IslandPalette.Alpha(Colors.White, 0.07), IslandPalette.Text,
            () => { var note = NotesStore.I.Create(); NotesStore.I.Save(); Show(note); Rebuild(force: true); }, 27, 10);
        newNote.HorizontalAlignment = HorizontalAlignment.Stretch;
        Grid.SetRow(newNote, 0);
        left.Children.Add(newNote);
        _list = new StackPanel { Margin = new Thickness(0, 8, 0, 0) };
        var listScroll = IslandUi.Scroll(_list);
        Grid.SetRow(listScroll, 1);
        left.Children.Add(listScroll);
        Grid.SetColumn(left, 0);
        _view.Children.Add(left);

        var editor = new Grid { Margin = new Thickness(0, 2, 0, 0) };
        editor.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        editor.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        editor.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        _title = TextInput("Title", 15, FontWeights.SemiBold, singleLine: true);
        _title.TextChanged += (_, _) => Flush();
        Grid.SetRow(_title, 0);
        editor.Children.Add(_title);

        _body = TextInput("Write something…", 12, FontWeights.Normal, singleLine: false);
        _body.Margin = new Thickness(0, 8, 0, 0);
        _body.AcceptsReturn = true;
        _body.TextWrapping = TextWrapping.Wrap;
        _body.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
        _body.TextChanged += (_, _) => Flush();
        Grid.SetRow(_body, 1);
        editor.Children.Add(_body);

        _stamp = IslandPalette.Txt("", 9.5, IslandPalette.Text3);
        _stamp.Margin = new Thickness(0, 6, 0, 0);
        Grid.SetRow(_stamp, 2);
        editor.Children.Add(_stamp);

        Grid.SetColumn(editor, 1);
        _view.Children.Add(editor);
    }

    private TextBox TextInput(string placeholder, double size, FontWeight weight, bool singleLine)
    {
        var box = new TextBox
        {
            FontSize = size,
            FontWeight = weight,
            FontFamily = IslandPalette.TxtFont,
            Foreground = IslandPalette.Text,
            CaretBrush = IslandPalette.Text,
            Background = Brushes.Transparent,
            BorderThickness = new Thickness(0),
            Padding = new Thickness(0),
            VerticalContentAlignment = VerticalAlignment.Top,
            SelectionBrush = IslandPalette.Alpha(Theme.Accent, 0.5)
        };
        if (!singleLine) box.MinHeight = 120;
        return box;
    }

    public void Activate()
    {
        Rebuild(force: true);
        var latest = NotesStore.I.Latest;
        if (latest != null) Show(latest);
    }

    public void Deactivate() { Flush(); }

    public void Refresh(AppRuntime rt) => Rebuild(force: false);

    private void Rebuild(bool force)
    {
        var notes = NotesStore.I.Notes.OrderByDescending(n => n.UpdatedAt).ToList();
        var signature = string.Join("|", notes.Select(n => n.Id + n.UpdatedAt.Ticks));
        if (!force && signature == _signature) return;
        _signature = signature;
        _list.Children.Clear();
        foreach (var note in notes.Take(20))
        {
            var button = new Border
            {
                CornerRadius = new CornerRadius(9),
                Padding = new Thickness(9, 6, 9, 6),
                Margin = new Thickness(0, 0, 0, 4),
                Background = ReferenceEquals(note, _current) ? IslandPalette.Alpha(Theme.Accent, 0.2) : IslandPalette.Card,
                Cursor = Cursors.Hand
            };
            var stack = new StackPanel();
            stack.Children.Add(IslandPalette.Txt(note.Title, 11.5, IslandPalette.Text, FontWeights.SemiBold));
            var snippet = note.Body.Replace('\n', ' ');
            stack.Children.Add(IslandPalette.Txt(string.IsNullOrWhiteSpace(snippet) ? "empty" : snippet, 9.5, IslandPalette.Text3));
            button.Child = stack;
            button.MouseLeftButtonUp += (_, e) => { e.Handled = true; Flush(); Show(note); Rebuild(force: true); };
            _list.Children.Add(button);
        }
    }

    private void Show(Note note)
    {
        _current = note;
        _suppress = true;
        _title.Text = note.Title;
        _body.Text = note.Body;
        _stamp.Text = "edited " + note.UpdatedAt.ToString("h:mm tt");
        _suppress = false;
    }

    private bool _suppress;

    private void Flush()
    {
        if (_suppress || _current == null) return;
        _current.Title = string.IsNullOrWhiteSpace(_title.Text) ? "Untitled note" : _title.Text;
        _current.Body = _body.Text;
        _current.UpdatedAt = DateTime.Now;
        NotesStore.I.Touch(_current);
        _stamp.Text = "edited " + _current.UpdatedAt.ToString("h:mm tt");
    }
}

/// <summary>Agenda: today and tomorrow.</summary>
public sealed class CalendarPage : IIslandPage
{
    private readonly ScrollViewer _view;
    private readonly StackPanel _list;
    private string _signature = "";

    public string Id => "calendar";
    public string Title => "Calendar";
    public string Glyph => IslandGlyphs.Calendar;
    public double PreferredHeight => 402;
    public FrameworkElement View => _view;

    public CalendarPage()
    {
        _list = new StackPanel();
        _view = IslandUi.Scroll(_list);
    }

    public void Activate() => Refresh(AppRuntime.I);
    public void Deactivate() { }

    public void Refresh(AppRuntime rt)
    {
        var today = rt.Now.Date;
        var events = rt.Calendar.ForDay(today).Concat(rt.Calendar.ForDay(today.AddDays(1))).ToList();
        var signature = string.Join("|", events.Select(e => e.Id + e.Start.Ticks + e.Title));
        if (signature == _signature) return;
        _signature = signature;
        _list.Children.Clear();

        AddDay(rt, "Today", rt.Calendar.ForDay(today).Where(e => e.End >= rt.Now).OrderBy(e => e.Start));
        AddDay(rt, "Tomorrow", rt.Calendar.ForDay(today.AddDays(1)).OrderBy(e => e.Start));
    }

    private void AddDay(AppRuntime rt, string label, IEnumerable<CalendarEvent> events)
    {
        var list = events.ToList();
        var header = new Grid { Margin = new Thickness(0, _list.Children.Count == 0 ? 0 : 12, 0, 6) };
        header.Children.Add(IslandPalette.Section(label.ToUpperInvariant()));
        if (list.Count > 0)
        {
            var count = IslandPalette.Txt(list.Count + (list.Count == 1 ? " event" : " events"), 9.5, IslandPalette.Text3, FontWeights.Medium);
            count.HorizontalAlignment = HorizontalAlignment.Right;
            header.Children.Add(count);
        }
        _list.Children.Add(header);

        if (list.Count == 0)
        {
            _list.Children.Add(IslandPalette.Txt("Nothing scheduled", 11, IslandPalette.Text3));
            return;
        }

        foreach (var evt in list)
        {
            var border = new Border
            {
                CornerRadius = new CornerRadius(10),
                Background = IslandPalette.Card,
                Padding = new Thickness(10, 7, 11, 7),
                Margin = new Thickness(0, 0, 0, 5)
            };
            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(46) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(3) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var time = IslandPalette.Txt(evt.AllDay ? "All day" : evt.Start.ToString("HH:mm"), 11, IslandPalette.Text2, FontWeights.SemiBold);
            Grid.SetColumn(time, 0);
            grid.Children.Add(time);

            var stripe = new Border { CornerRadius = new CornerRadius(2), Background = new SolidColorBrush(evt.Color), Margin = new Thickness(0, 1, 8, 1) };
            Grid.SetColumn(stripe, 1);
            grid.Children.Add(stripe);

            var texts = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 0, 0) };
            texts.Children.Add(IslandPalette.Txt(evt.Title, 11.5, IslandPalette.Text, FontWeights.Medium));
            if (!string.IsNullOrWhiteSpace(evt.Location))
                texts.Children.Add(IslandPalette.Txt(evt.Location!, 9.5, IslandPalette.Text3));
            Grid.SetColumn(texts, 2);
            grid.Children.Add(texts);

            var when = IslandPalette.Txt(evt.End > evt.Start ? evt.Start.ToString("HH:mm") + "–" + evt.End.ToString("HH:mm") : evt.Source, 9.5, IslandPalette.Text3);
            Grid.SetColumn(when, 3);
            grid.Children.Add(when);

            border.Child = grid;
            _list.Children.Add(border);
        }
    }
}

/// <summary>File shelf: drop files, drag them back out.</summary>
public sealed class ShelfPage : IIslandPage
{
    private readonly Grid _view;
    private readonly WrapPanel _files;
    private readonly TextBlock _empty;
    private int _count = -1;

    public string Id => "shelf";
    public string Title => "Shelf";
    public string Glyph => IslandGlyphs.Folder;
    public double PreferredHeight => 300;
    public FrameworkElement View => _view;

    public ShelfPage()
    {
        _view = new Grid();
        _view.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        _view.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

        var head = new Grid { Margin = new Thickness(0, 0, 0, 8) };
        head.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        head.Children.Add(IslandPalette.Section("DROP FILES ON THE ISLAND"));
        var clear = IslandUi.RoundButton("Clear", IslandPalette.Alpha(Colors.White, 0.07), IslandPalette.Text2,
            () => { FileShelf.I.Clear(); _count = -1; Refresh(AppRuntime.I); }, 24, 10);
        Grid.SetColumn(clear, 1);
        head.Children.Add(clear);
        Grid.SetRow(head, 0);
        _view.Children.Add(head);

        var dropZone = new Border
        {
            CornerRadius = new CornerRadius(14),
            BorderBrush = IslandPalette.Alpha(Colors.White, 0.14),
            BorderThickness = new Thickness(1.2),
            Background = IslandPalette.Alpha(Colors.White, 0.02),
            Padding = new Thickness(10)
        };
        var dashed = new System.Windows.Shapes.Rectangle
        {
            Stroke = IslandPalette.Alpha(Colors.White, 0.12),
            StrokeThickness = 1,
            StrokeDashArray = new DoubleCollection { 4, 4 },
            RadiusX = 13,
            RadiusY = 13,
            IsHitTestVisible = false
        };
        var zone = new Grid();
        zone.Children.Add(dashed);
        _files = new WrapPanel { Margin = new Thickness(4) };
        zone.Children.Add(_files);
        _empty = IslandPalette.Txt("Drag files here to keep them handy", 11.5, IslandPalette.Text3);
        _empty.HorizontalAlignment = HorizontalAlignment.Center;
        _empty.VerticalAlignment = VerticalAlignment.Center;
        _empty.Margin = new Thickness(0, 30, 0, 30);
        zone.Children.Add(_empty);
        dropZone.Child = zone;
        Grid.SetRow(dropZone, 1);
        _view.Children.Add(dropZone);
    }

    public void Activate() => Refresh(AppRuntime.I);
    public void Deactivate() { }

    public void Refresh(AppRuntime rt)
    {
        var items = FileShelf.I.Items;
        if (items.Count == _count) return;
        _count = items.Count;
        _files.Children.Clear();
        _empty.Visibility = items.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        foreach (var item in items) _files.Children.Add(FileChip(item));
    }

    private FrameworkElement FileChip(ShelfItem item)
    {
        var stack = new StackPanel { Width = 96, Margin = new Thickness(4) };
        var icon = new Image
        {
            Source = item.Icon,
            Width = 34,
            Height = 34,
            Stretch = Stretch.Uniform,
            HorizontalAlignment = HorizontalAlignment.Center
        };
        stack.Children.Add(icon);
        var name = IslandPalette.Txt(item.Name, 9.5, IslandPalette.Text, FontWeights.Medium);
        name.TextAlignment = TextAlignment.Center;
        name.TextWrapping = TextWrapping.Wrap;
        name.MaxHeight = 26;
        name.Margin = new Thickness(0, 5, 0, 2);
        stack.Children.Add(name);
        var kind = IslandPalette.Txt(item.IsDir ? "folder" : "file", 8.5, IslandPalette.Text3);
        kind.TextAlignment = TextAlignment.Center;
        stack.Children.Add(kind);

        var border = new Border
        {
            CornerRadius = new CornerRadius(11),
            Background = IslandPalette.Card,
            Padding = new Thickness(6, 7, 6, 6),
            Child = stack,
            Cursor = Cursors.Hand,
            ToolTip = item.Path
        };
        border.MouseLeftButtonUp += (_, e) => { e.Handled = true; FileShelf.I.Open(item); };
        border.MouseMove += (_, e) =>
        {
            if (e.LeftButton == MouseButtonState.Pressed && e.GetPosition(border).X > 6 && e.GetPosition(border).Y > 6)
                FileShelf.I.BeginDrag(item, border);
        };
        var menu = new ContextMenuBuilder();
        menu.Item("Open", () => FileShelf.I.Open(item));
        menu.Item("Show in Explorer", () => FileShelf.I.Reveal(item));
        menu.Item("Remove from shelf", () => { FileShelf.I.Remove(item); _count = -1; Refresh(AppRuntime.I); });
        border.MouseRightButtonUp += (_, e) => { menu.ShowScreen(border.PointToScreen(e.GetPosition(border))); e.Handled = true; };
        return border;
    }
}
