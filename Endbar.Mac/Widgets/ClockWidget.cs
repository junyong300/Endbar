using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace Endbar.Mac.Widgets;

/// <summary>Time and date, honouring the 12/24-hour and seconds preferences.</summary>
public sealed class ClockWidget : MacWidget
{
    private readonly TextBlock _time;
    private readonly TextBlock _date;

    public override string Id => "clock";
    public override string Category => "time";
    public override string DisplayName => "Clock";
    public override double Aspect => 2.24;
    public override double VerticalAspect => 1.75;
    public override bool HasVerticalLayout => true;

    public ClockWidget()
    {
        _time = MacUi.Number("--:--", 16.5, Res("Eb.Text"));
        _time.FontWeight = FontWeight.SemiBold;
        _date = MacUi.Text("", 9.4, Res("Eb.Text3"));

        var stack = new StackPanel
        {
            Orientation = Orientation.Vertical,
            Spacing = 1,
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Center
        };
        stack.Children.Add(_time);
        stack.Children.Add(_date);

        Content = new Border { Child = stack, Padding = new Avalonia.Thickness(6, 0, 6, 0) };
        Update(MacRuntime.I);
    }

    public override void OnTick(MacRuntime rt) => Update(rt);

    public override Avalonia.Controls.Control? CreateCompact()
    {
        var time = Compact.Value("--:--", 11.5);
        var date = Compact.Caption("");
        var column = Compact.Column();
        column.Children.Add(time);
        column.Children.Add(date);
        return Live(Compact.Wrap(column), () =>
        {
            var s = MacRuntime.I.Settings;
            var now = MacRuntime.I.Now;
            time.Text = now.ToString(s.Hour12 ? "h:mm" : "HH:mm", System.Globalization.CultureInfo.InvariantCulture);
            date.Text = now.ToString("ddd", System.Globalization.CultureInfo.InvariantCulture);
        });
    }

    private void Update(MacRuntime rt)
    {
        var s = rt.Settings;
        var now = rt.Now;
        var format = s.Hour12 ? (s.ShowSeconds ? "h:mm:ss tt" : "h:mm tt") : (s.ShowSeconds ? "HH:mm:ss" : "HH:mm");
        _time.Text = now.ToString(format, System.Globalization.CultureInfo.InvariantCulture);
        _date.Text = now.ToString("ddd d MMM", System.Globalization.CultureInfo.InvariantCulture);
    }
}



