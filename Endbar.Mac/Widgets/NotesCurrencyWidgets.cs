using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Endbar.UI.Widgets; // shared NotesStore + CurrencyStore

namespace Endbar.Mac.Widgets;

/// <summary>Latest note, with a popover that lists and edits every note.</summary>
public sealed class NotesWidget : MacWidget
{
    private readonly TextBlock _title;
    private readonly TextBlock _preview;

    public override string Id => "notes";
    public override string Category => "productivity";
    public override string DisplayName => "Notes";
    public override double Aspect => 2.55;

    public NotesWidget()
    {
        _title = MacUi.Text("No notes", 10.5, Res("Lb.Text"), FontWeight.Medium);
        _title.MaxWidth = 150;
        _preview = MacUi.Text("", 8.6, Res("Lb.Text3"));
        _preview.MaxWidth = 150;

        var stack = new StackPanel { Orientation = Orientation.Vertical, Spacing = 1, VerticalAlignment = VerticalAlignment.Center };
        stack.Children.Add(_title);
        stack.Children.Add(_preview);
        Content = new Border { Child = stack, Padding = new Thickness(7, 0, 7, 0) };
        Update();
    }

    public override void OnTick(MacRuntime rt) => Update();

    private void Update()
    {
        var latest = NotesStore.I.Latest;
        _title.Text = latest?.Title ?? "No notes";
        _preview.Text = latest?.Preview ?? "";
    }

    public override Control CreateCard()
    {
        var root = new StackPanel { Spacing = 10, Width = 320 };
        root.Children.Add(MacUi.Text("Notes", 14, Res("Lb.Text"), FontWeight.SemiBold));

        var list = new StackPanel { Spacing = 4 };
        var editor = new TextBox
        {
            AcceptsReturn = true,
            TextWrapping = TextWrapping.Wrap,
            Height = 96,
            FontSize = 11.5,
            Watermark = "Write here…"
        };
        Note? selected = NotesStore.I.Latest;
        Button? remove = null;

        void BuildList()
        {
            list.Children.Clear();
            editor.IsEnabled = selected is not null;
            if (remove is not null) remove.IsEnabled = selected is not null;
            if (NotesStore.I.Notes.Count == 0)
            {
                list.Children.Add(MacUi.Text("No notes yet — press New note to start one.", 11, Res("Lb.Text3")));
                return;
            }
            foreach (var note in NotesStore.I.Notes.ToList())
            {
                var isSelected = ReferenceEquals(note, selected);
                var label = MacUi.Text(note.Title, 11.5, isSelected ? Res("Lb.Text") : Res("Lb.Text2"),
                    isSelected ? FontWeight.SemiBold : FontWeight.Normal);
                var row = new Border
                {
                    Padding = new Thickness(8, 5, 8, 5),
                    CornerRadius = new CornerRadius(7),
                    Background = isSelected ? Res("Lb.Hover") : Brushes.Transparent,
                    Child = label,
                    Cursor = new Avalonia.Input.Cursor(Avalonia.Input.StandardCursorType.Hand)
                };
                row.PointerPressed += (_, _) =>
                {
                    selected = note;
                    editor.Text = note.Body;
                    BuildList();
                };
                list.Children.Add(row);
            }
        }

        editor.Text = selected?.Body ?? "";
        editor.TextChanged += (_, _) =>
        {
            if (selected is null) return;
            selected.Body = editor.Text ?? "";
            NotesStore.I.Touch(selected);
            BuildList();
        };

        var add = MacUi.Flat("New note", () =>
        {
            selected = NotesStore.I.Create();
            editor.Text = "";
            BuildList();
        });
        var removeButton = MacUi.Flat("Delete", () =>
        {
            if (selected is null) return;
            NotesStore.I.Delete(selected);
            selected = NotesStore.I.Latest;
            editor.Text = selected?.Body ?? "";
            BuildList();
        });
        remove = removeButton;

        BuildList();
        root.Children.Add(new ScrollViewer { Content = list, MaxHeight = 120 });
        root.Children.Add(MacUi.Row(8, add, removeButton));
        root.Children.Add(editor);

        return new Border
        {
            Padding = new Thickness(16),
            CornerRadius = new CornerRadius(14),
            Background = Res("Lb.Panel"),
            BorderBrush = Res("Lb.Line"),
            BorderThickness = new Thickness(1),
            Child = root
        };
    }
}

/// <summary>Currency conversion using the bundled rate table.</summary>
public sealed class CurrencyWidget : MacWidget
{
    private readonly TextBlock _amount;
    private readonly TextBlock _pairs;
    private readonly TextBlock _result;

    public override string Id => "currency";
    public override string Category => "finance";
    public override string DisplayName => "Currency";
    public override double Aspect => 2.35;

    public CurrencyWidget()
    {
        _amount = MacUi.Number("", 12, Res("Lb.Text"));
        _pairs = MacUi.Text("", 8.4, Res("Lb.Text3"));
        _result = MacUi.Number("", 12, Res("Lb.Text2"));

        var stack = new StackPanel { Orientation = Orientation.Vertical, Spacing = 0, VerticalAlignment = VerticalAlignment.Center };
        stack.Children.Add(_amount);
        stack.Children.Add(_pairs);
        var right = new StackPanel { Orientation = Orientation.Vertical, Spacing = 0, VerticalAlignment = VerticalAlignment.Center };
        right.Children.Add(_result);

        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(1, GridUnitType.Star)));
        grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
        Grid.SetColumn(stack, 0);
        Grid.SetColumn(right, 1);
        grid.Children.Add(stack);
        grid.Children.Add(right);
        Content = new Border { Child = grid, Padding = new Thickness(7, 0, 7, 0) };

        CurrencyStore.I.Changed += Update;
        Update();
    }

    public override void OnTick(MacRuntime rt) => Update();

    private void Update()
    {
        var store = CurrencyStore.I;
        var from = store.FromCurrency;
        var to = store.ToCurrency;
        _amount.Text = from.Symbol + store.Format(store.From, store.Amount);
        _pairs.Text = store.From + " → " + store.To;
        _result.Text = to.Symbol + store.ResultText;
    }

    public override Control CreateCard()
    {
        var store = CurrencyStore.I;
        var root = new StackPanel { Spacing = 10, Width = 300 };
        root.Children.Add(MacUi.Text("Currency", 14, Res("Lb.Text"), FontWeight.SemiBold));

        var amountBox = new TextBox { Text = store.Amount.ToString("0.##"), Width = 120, FontSize = 12.5 };
        var fromBox = CurrencyCombo(store.From);
        var toBox = CurrencyCombo(store.To);

        var result = MacUi.Number("", 20, Res("Lb.Text"));
        var rateLine = MacUi.Text("", 10, Res("Lb.Text3"));

        void Apply()
        {
            double.TryParse(amountBox.Text, out var amount);
            store.Set(fromBox.SelectedItem as string ?? store.From, toBox.SelectedItem as string ?? store.To, amount);
            result.Text = (CurrencyStore.Find(store.To)?.Symbol ?? "") + store.ResultText;
            rateLine.Text = $"1 {store.From} = {store.Rate(store.From, store.To):0.####} {store.To}";
            Update();
        }

        amountBox.TextChanged += (_, _) => Apply();
        fromBox.SelectionChanged += (_, _) => Apply();
        toBox.SelectionChanged += (_, _) => Apply();

        root.Children.Add(MacUi.Row(8, amountBox, MacUi.Flat("Swap", () =>
        {
            store.Swap();
            fromBox.SelectedItem = store.From;
            toBox.SelectedItem = store.To;
            Apply();
        })));
        root.Children.Add(MacUi.Row(8, fromBox, MacUi.Text("to", 10.5, Res("Lb.Text3")), toBox));
        root.Children.Add(result);
        root.Children.Add(rateLine);
        root.Children.Add(MacUi.Text("Bundled rate table, updated with Endbar releases.", 9.5, Res("Lb.Text3")));
        Apply();

        return new Border
        {
            Padding = new Thickness(16),
            CornerRadius = new CornerRadius(14),
            Background = Res("Lb.Panel"),
            BorderBrush = Res("Lb.Line"),
            BorderThickness = new Thickness(1),
            Child = root
        };
    }

    private static ComboBox CurrencyCombo(string selected)
    {
        var box = new ComboBox
        {
            ItemsSource = CurrencyStore.Currencies.Select(c => c.Code).ToList(),
            SelectedItem = selected,
            Width = 96,
            FontSize = 12
        };
        return box;
    }
}

