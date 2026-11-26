using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Endbar.Core;
using Endbar.UI.Controls;

namespace Endbar.UI.Widgets;

/// <summary>Todos: next open task with a progress ring; tick it off from the dock.</summary>
public sealed class TodosTile : WidgetBase
{
    private readonly TextBlock _count;
    private readonly TextBlock _task;
    private readonly Border _radio;
    private readonly FrameworkElement _done;
    private readonly Ring _ring;
    private TodoItem? _next;
    private bool _doneState;

    public override string Id => "todos";
    public override string Category => "productivity";
    public override string DisplayName => "Todos";
    public override double Aspect => 3.57;
    public override Color? Tint => Theme.ColorOf("Lb.Blue");
    public override double CardWidth => 360;

    public TodosTile()
    {
        var root = new Grid();
        root.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        root.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        var ringHost = new Grid { Width = 23, Height = 23, Margin = new Thickness(12.5, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
        var inner = new Grid();
        inner.Children.Add(new Ring
        {
            Value = 30,
            Thickness = 2.4,
            RingBrush = Theme.Brush("Lb.Blue"),
            TrackBrush = Ui.A(Colors.White, 0.13),
            Margin = new Thickness(0)
        });
        _count = ProdKit.Num("1", 9.5, Theme.Brush("Lb.Text"));
        _count.FontFamily = Ui.NumFont;
        _count.HorizontalAlignment = HorizontalAlignment.Center;
        _count.VerticalAlignment = VerticalAlignment.Center;
        inner.Children.Add(_count);
        _ring = (Ring)inner.Children[0];
        ringHost.Children.Add(inner);
        Grid.SetColumn(ringHost, 0);
        root.Children.Add(ringHost);

        _radio = new Border
        {
            Width = 9.2,
            Height = 9.2,
            CornerRadius = new CornerRadius(4.6),
            BorderBrush = Ui.A(Colors.White, 0.42),
            BorderThickness = new Thickness(1.1),
            Background = Brushes.Transparent,
            Margin = new Thickness(9.5, 0, 0, 0),
            VerticalAlignment = VerticalAlignment.Center
        };
        _done = ProdKit.Shape(ProdKit.CheckData, 6.2, 6.2, Brushes.White);
        ProdKit.Tap(_radio, ToggleNext);
        Grid.SetColumn(_radio, 1);
        root.Children.Add(_radio);

        var col = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(6.6, 0, 4, 0) };
        _task = ProdKit.T("Ship the 0.1.11 update", 8.2, Theme.Brush("Lb.Text"), FontWeights.SemiBold);
        col.Children.Add(_task);
        Grid.SetColumn(col, 2);
        root.Children.Add(col);

        Content = root;
    }

    private void ToggleNext()
    {
        try
        {
            var item = AppRuntime.I.Todos.Next;
            if (item != null) AppRuntime.I.Todos.Toggle(item.Id);
        }
        catch { }
    }

    public override void OnTick(AppRuntime rt)
    {
        try
        {
            var todos = rt.Todos;
            var next = todos.Next;
            if (!ReferenceEquals(next, _next))
            {
                _next = next;
                _task.Text = next?.Text ?? "All done";
                _task.Foreground = next == null ? Theme.Brush("Lb.Text2") : Theme.Brush("Lb.Text");
            }
            int open = todos.OpenCount;
            _count.Text = open.ToString();
            _ring.Value = todos.Progress;

            bool done = next == null;
            if (done != _doneState)
            {
                _doneState = done;
                _radio.Child = done ? _done : null;
                _radio.Background = done ? Theme.Brush("Lb.Blue") : Brushes.Transparent;
                _radio.BorderBrush = done ? Theme.Brush("Lb.Blue") : Ui.A(Colors.White, 0.42);
            }
        }
        catch { }
    }

    public override FrameworkElement? CreateCard() => new TodosCard();
}

/// <summary>Todos card: full list with checkboxes, add box and clear-done.</summary>
public sealed class TodosCard : Border
{
    private readonly StackPanel _list;
    private readonly TextBox _input;
    private readonly TextBlock _summary;

    public TodosCard()
    {
        Padding = new Thickness(14);
        Width = 360;
        var root = new StackPanel();

        var header = new Grid();
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        header.Children.Add(ProdKit.CardTitle("Todos"));
        _summary = ProdKit.T("", 11, Theme.Brush("Lb.Text2"), FontWeights.Medium, TextAlignment.Right);
        Grid.SetColumn(_summary, 1);
        header.Children.Add(_summary);
        root.Children.Add(header);

        _input = new TextBox
        {
            Margin = new Thickness(0, 12, 0, 0),
            Height = 34,
            FontSize = 12.5,
            Foreground = Theme.Brush("Lb.Text"),
            CaretBrush = Theme.Brush("Lb.Text"),
            Background = Ui.A(Colors.White, 0.06),
            BorderThickness = new Thickness(0),
            Padding = new Thickness(10, 8, 10, 8),
            VerticalContentAlignment = VerticalAlignment.Center
        };
        _input.KeyDown += (_, e) =>
        {
            if (e.Key != System.Windows.Input.Key.Enter) return;
            e.Handled = true;
            AddTask();
        };
        var inputHost = new Border
        {
            CornerRadius = new CornerRadius(8),
            Child = _input,
            Margin = new Thickness(0, 12, 0, 0)
        };
        root.Children.Add(inputHost);
        root.Children.Add(new TextBlock
        {
            Text = "Press Enter to add a task",
            FontSize = 9.5,
            Foreground = Theme.Brush("Lb.Text3"),
            Margin = new Thickness(2, 4, 0, 0)
        });

        root.Children.Add(ProdKit.Line());
        _list = new StackPanel();
        root.Children.Add(_list);

        Child = root;
        ProdKit.OnCardTick(this, _ => Rebuild());
        Rebuild();
        Loaded += (_, _) => _input.Focus();
    }

    private void AddTask()
    {
        var text = _input.Text?.Trim();
        if (string.IsNullOrEmpty(text)) return;
        try { AppRuntime.I.Todos.Add(text); } catch { }
        _input.Text = "";
        Rebuild();
    }

    private void Rebuild()
    {
        try
        {
            var todos = AppRuntime.I.Todos;
            _summary.Text = $"{todos.OpenCount} open";
            if (_list.Children.Count != todos.Items.Count)
            {
                _list.Children.Clear();
                foreach (var item in todos.Items) _list.Children.Add(Row(item));
            }
            else
            {
                for (int i = 0; i < todos.Items.Count; i++)
                {
                    if (_list.Children[i] is not Grid g || g.Children.Count < 2) continue;
                    if (g.Children[0] is Border box) PaintBox(box, todos.Items[i].Done);
                    if (g.Children[1] is TextBlock t)
                    {
                        t.Text = todos.Items[i].Text;
                        t.Foreground = todos.Items[i].Done ? Theme.Brush("Lb.Text3") : Theme.Brush("Lb.Text");
                        t.TextDecorations = todos.Items[i].Done ? TextDecorations.Strikethrough : null;
                    }
                }
            }
        }
        catch { }
    }

    private static void PaintBox(Border box, bool done)
    {
        box.Background = done ? Theme.Brush("Lb.Blue") : Brushes.Transparent;
        box.BorderBrush = done ? Theme.Brush("Lb.Blue") : Ui.A(Colors.White, 0.42);
        box.Child = done ? ProdKit.Shape(ProdKit.CheckData, 9, 9, Brushes.White) : null;
    }

    private Grid Row(TodoItem item)
    {
        var g = new Grid { Height = 36 };
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var box = new Border
        {
            Width = 16,
            Height = 16,
            CornerRadius = new CornerRadius(8),
            BorderThickness = new Thickness(1.2),
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 10, 0),
            Cursor = System.Windows.Input.Cursors.Hand
        };
        PaintBox(box, item.Done);
        var id = item.Id;
        box.MouseLeftButtonUp += (_, e) =>
        {
            e.Handled = true;
            try { AppRuntime.I.Todos.Toggle(id); } catch { }
            Rebuild();
        };
        g.Children.Add(box);

        var t = ProdKit.T(item.Text, 12.5, Theme.Brush("Lb.Text"));
        if (item.Done)
        {
            t.Foreground = Theme.Brush("Lb.Text3");
            t.TextDecorations = TextDecorations.Strikethrough;
        }
        Grid.SetColumn(t, 1);
        g.Children.Add(t);

        var del = new Border
        {
            Width = 22,
            Height = 22,
            CornerRadius = new CornerRadius(6),
            Background = Brushes.Transparent,
            Cursor = System.Windows.Input.Cursors.Hand,
            Child = ProdKit.T("✕", 11, Theme.Brush("Lb.Text3"), FontWeights.Medium, TextAlignment.Center)
        };
        ((TextBlock)del.Child).HorizontalAlignment = HorizontalAlignment.Center;
        del.MouseLeftButtonUp += (_, e) =>
        {
            e.Handled = true;
            try { AppRuntime.I.Todos.Remove(id); } catch { }
            Rebuild();
        };
        Grid.SetColumn(del, 2);
        g.Children.Add(del);
        return g;
    }
}
