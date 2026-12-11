using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Endbar.Core;

namespace Endbar.UI.Widgets;

/// <summary>Currency: converts between currencies using a fixed, offline rate table.</summary>
public sealed class CurrencyTile : WidgetBase
{
    private readonly TextBlock _amount;
    private readonly TextBlock _result;
    private readonly TextBlock _fromCode;
    private readonly TextBlock _toCode;
    private string _from = "", _to = "";

    public override string Id => "currency";
    public override string Category => "productivity";
    public override string DisplayName => "Currency";
    public override double Aspect => 3.57;
    public override Color? Tint => Theme.ColorOf("Eb.Green");
    public override double CardWidth => 380;

    public CurrencyTile()
    {
        var root = new Grid();
        root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        root.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var left = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(5.5, 2, 4, 0) };
        _amount = ProdKit.T("500", 9.6, Theme.Brush("Eb.Text2"), FontWeights.Medium);
        _result = ProdKit.Num("74.44", 14, Theme.Brush("Eb.Text"));
        _result.FontFamily = Ui.NumFont;
        _result.Margin = new Thickness(0, -1, 0, 0);
        left.Children.Add(_amount);
        left.Children.Add(_result);
        Grid.SetColumn(left, 0);
        root.Children.Add(left);

        var right = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 14, 0) };
        var fromPill = CodePill("CNY", out _fromCode);
        var swap = new Grid { Height = 5.5, Width = 20 };
        var up = ProdKit.T("↑", 5.6, Theme.Brush("Eb.Text3"), FontWeights.Bold, TextAlignment.Center);
        var down = ProdKit.T("↓", 5.6, Theme.Brush("Eb.Text3"), FontWeights.Bold, TextAlignment.Center);
        up.HorizontalAlignment = HorizontalAlignment.Left;
        down.HorizontalAlignment = HorizontalAlignment.Right;
        up.Margin = new Thickness(4, 0, 0, 0);
        down.Margin = new Thickness(0, 0, 4, 0);
        swap.Children.Add(up);
        swap.Children.Add(down);
        var swapHost = new Border { Child = swap, Background = Brushes.Transparent, Cursor = System.Windows.Input.Cursors.Hand, Height = 7 };
        ProdKit.Tap(swapHost, () => CurrencyStore.I.Swap());
        var toPill = CodePill("USD", out _toCode);
        right.Children.Add(fromPill);
        right.Children.Add(swapHost);
        right.Children.Add(toPill);
        Grid.SetColumn(right, 1);
        root.Children.Add(right);

        Content = root;
    }

    private static Border CodePill(string code, out TextBlock label)
    {
        label = ProdKit.T(code, 8.0, Theme.Brush("Eb.Text"), FontWeights.SemiBold, TextAlignment.Center);
        label.HorizontalAlignment = HorizontalAlignment.Center;
        return new Border
        {
            MinWidth = 26,
            CornerRadius = new CornerRadius(6),
            Background = Ui.A(Colors.White, 0.09),
            Padding = new Thickness(5, 2.6, 5, 2.6),
            Child = label
        };
    }

    public override void OnTick(AppRuntime rt)
    {
        try
        {
            var c = CurrencyStore.I;
            _amount.Text = Trim(c.Amount);
            _result.Text = c.ResultText;
            if (c.From != _from) { _from = c.From; _fromCode.Text = c.From; }
            if (c.To != _to) { _to = c.To; _toCode.Text = c.To; }
        }
        catch { }
    }

    public static string Trim(double v) =>
        v == Math.Floor(v) ? ((long)v).ToString() : v.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);

    public override FrameworkElement? CreateCard() => new CurrencyCard();
}

/// <summary>Currency card: amount, two currency pickers with search, swap and the rate.</summary>
public sealed class CurrencyCard : Border
{
    private readonly TextBox _amount;
    private readonly TextBlock _result;
    private readonly TextBlock _rate;
    private readonly Border _fromPill;
    private readonly Border _toPill;
    private readonly TextBlock _fromLabel;
    private readonly TextBlock _toLabel;
    private readonly StackPanel _list;
    private readonly TextBox _search;
    private int _side; // 0 = from, 1 = to

    public CurrencyCard()
    {
        Padding = new Thickness(14);
        Width = 380;
        var root = new StackPanel();

        var header = new Grid();
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        header.Children.Add(ProdKit.CardTitle("Currency"));
        var note = ProdKit.T("Fixed offline rates", 9.5, Theme.Brush("Eb.Text3"), null, TextAlignment.Right);
        Grid.SetColumn(note, 1);
        header.Children.Add(note);
        root.Children.Add(header);

        var amountRow = new Grid { Margin = new Thickness(0, 14, 0, 0) };
        amountRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        amountRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        _amount = new TextBox
        {
            FontSize = 28,
            FontWeight = FontWeights.SemiBold,
            Foreground = Theme.Brush("Eb.Text"),
            CaretBrush = Theme.Brush("Eb.Text"),
            Background = Brushes.Transparent,
            BorderThickness = new Thickness(0),
            Padding = new Thickness(0),
            VerticalContentAlignment = VerticalAlignment.Center,
            Text = "500"
        };
        _amount.TextChanged += (_, _) =>
        {
            var amount = ParseAmount(_amount.Text);
            CurrencyStore.I.Set(CurrencyStore.I.From, CurrencyStore.I.To, amount);
            Sync();
        };
        amountRow.Children.Add(_amount);
        _fromPill = SidePill("CNY", out _fromLabel);
        _fromPill.Margin = new Thickness(8, 0, 0, 0);
        Grid.SetColumn(_fromPill, 1);
        amountRow.Children.Add(_fromPill);
        root.Children.Add(amountRow);

        var divider = new Border { Height = 1, Background = Theme.Brush("Eb.Line"), Margin = new Thickness(0, 10, 0, 10) };
        root.Children.Add(divider);

        var resultRow = new Grid();
        resultRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        resultRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        _result = ProdKit.Num("74.44", 28, Theme.Brush("Eb.Text"));
        _result.FontFamily = Ui.NumFont;
        resultRow.Children.Add(_result);
        _toPill = SidePill("USD", out _toLabel);
        _toPill.Margin = new Thickness(8, 0, 0, 0);
        Grid.SetColumn(_toPill, 1);
        resultRow.Children.Add(_toPill);
        root.Children.Add(resultRow);

        var rateRow = new Grid { Margin = new Thickness(0, 2, 0, 0) };
        rateRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        rateRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        _rate = ProdKit.T("1 CNY = 0.138 USD", 11, Theme.Brush("Eb.Text3"));
        rateRow.Children.Add(_rate);
        var swap = ProdKit.PillButton("Swap", () => { CurrencyStore.I.Swap(); Sync(); });
        Grid.SetColumn(swap, 1);
        rateRow.Children.Add(swap);
        root.Children.Add(rateRow);

        root.Children.Add(ProdKit.Line());
        root.Children.Add(ProdKit.SectionLabel("Currencies"));

        _search = new TextBox
        {
            Height = 32,
            FontSize = 12,
            Foreground = Theme.Brush("Eb.Text"),
            CaretBrush = Theme.Brush("Eb.Text"),
            Background = Ui.A(Colors.White, 0.06),
            BorderThickness = new Thickness(0),
            Padding = new Thickness(10, 7, 10, 7),
            Text = ""
        };
        var hint = ProdKit.T("Search currency…", 11.5, Theme.Brush("Eb.Text3"));
        hint.Margin = new Thickness(12, 0, 0, 0);
        hint.VerticalAlignment = VerticalAlignment.Center;
        hint.IsHitTestVisible = false;
        _hint = hint;
        var searchGrid = new Grid();
        searchGrid.Children.Add(_search);
        searchGrid.Children.Add(hint);
        var searchHost = new Border { CornerRadius = new CornerRadius(8), Child = searchGrid };
        _search.TextChanged += (_, _) => { RebuildList(); PaintSearchHint(); };
        root.Children.Add(searchHost);

        var scroll = new ScrollViewer
        {
            Height = 190,
            VerticalScrollBarVisibility = ScrollBarVisibility.Hidden,
            Margin = new Thickness(0, 8, 0, 0)
        };
        _list = new StackPanel();
        scroll.Content = _list;
        root.Children.Add(scroll);

        Child = root;
        ProdKit.OnCardTick(this, _ => Sync());
        Sync();
        RebuildList();
        PaintSearchHint();
    }

    private TextBlock? _hint;

    private void PaintSearchHint()
    {
        if (_hint == null) return;
        _hint.Visibility = string.IsNullOrEmpty(_search.Text) ? Visibility.Visible : Visibility.Collapsed;
    }

    private Border SidePill(string code, out TextBlock label)
    {
        label = ProdKit.T(code, 12, Theme.Brush("Eb.Text"), FontWeights.SemiBold, TextAlignment.Center);
        label.HorizontalAlignment = HorizontalAlignment.Center;
        var b = new Border
        {
            CornerRadius = new CornerRadius(8),
            Background = Ui.A(Colors.White, 0.09),
            Padding = new Thickness(12, 7, 12, 7),
            Child = label,
            Cursor = System.Windows.Input.Cursors.Hand,
            VerticalAlignment = VerticalAlignment.Center
        };
        b.MouseLeftButtonUp += (_, e) =>
        {
            e.Handled = true;
            bool isFrom = ReferenceEquals(b, _fromPill);
            _side = isFrom ? 0 : 1;
            PaintSides();
            RebuildList();
            _search.Focus();
        };
        return b;
    }

    private void PaintSides()
    {
        _fromPill.Background = _side == 0 ? Theme.Brush("Eb.Accent") : Ui.A(Colors.White, 0.09);
        _toPill.Background = _side == 1 ? Theme.Brush("Eb.Accent") : Ui.A(Colors.White, 0.09);
        _fromLabel.Foreground = _side == 0 ? Brushes.White : Theme.Brush("Eb.Text");
        _toLabel.Foreground = _side == 1 ? Brushes.White : Theme.Brush("Eb.Text");
    }

    private static double ParseAmount(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return 0;
        var clean = text.Replace(",", "").Replace(" ", "");
        return double.TryParse(clean, System.Globalization.NumberStyles.Float,
            System.Globalization.CultureInfo.InvariantCulture, out var v) ? Math.Max(0, v) : 0;
    }

    private void RebuildList()
    {
        _list.Children.Clear();
        var store = CurrencyStore.I;
        foreach (var c in CurrencyStore.Search(_search.Text ?? "").Take(40))
        {
            var code = c.Code;
            var row = new Grid { Height = 34, Cursor = System.Windows.Input.Cursors.Hand, Background = Brushes.Transparent };
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var codeLabel = ProdKit.T(code, 12, Theme.Brush("Eb.Text"), FontWeights.SemiBold);
            codeLabel.MinWidth = 38;
            row.Children.Add(codeLabel);
            var name = ProdKit.T(c.Name, 11.5, Theme.Brush("Eb.Text2"));
            Grid.SetColumn(name, 1);
            row.Children.Add(name);
            var rateText = ProdKit.T(store.Format(code, store.Rate(store.From, code)), 10.5,
                Theme.Brush("Eb.Text3"), null, TextAlignment.Right);
            rateText.MinWidth = 62;
            Grid.SetColumn(rateText, 2);
            row.Children.Add(rateText);

            row.MouseLeftButtonUp += (_, e) =>
            {
                e.Handled = true;
                if (_side == 0) store.Set(code, store.To, ParseAmount(_amount.Text));
                else store.Set(store.From, code, ParseAmount(_amount.Text));
                Sync();
                RebuildList();
            };
            _list.Children.Add(row);
        }
        if (_list.Children.Count == 0)
            _list.Children.Add(ProdKit.T("No currency matches that search.", 11, Theme.Brush("Eb.Text3")));
    }

    private void Sync()
    {
        try
        {
            var store = CurrencyStore.I;
            var amount = ParseAmount(_amount.Text);
            if (Math.Abs(store.Amount - amount) > 0.0001) store.Set(store.From, store.To, amount);
            _fromLabel.Text = store.From;
            _toLabel.Text = store.To;
            _result.Text = store.ResultText;
            _rate.Text = $"1 {store.From} = {store.Format(store.To, store.Rate(store.From, store.To))} {store.To}";
            PaintSides();
        }
        catch { }
    }
}
