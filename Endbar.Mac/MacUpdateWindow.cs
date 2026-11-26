using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Endbar.Core.Updates;

namespace Endbar.Mac;

/// <summary>Update prompt: version, patch notes, then download and "Update and restart".</summary>
public sealed class MacUpdateWindow : Window
{
    private static MacUpdateWindow? _open;
    private readonly StackPanel _body = new() { Spacing = 8, Width = 420 };
    private Button? _primary;

    public static void ShowSingleton()
    {
        if (_open is { IsVisible: true })
        {
            _open.Activate();
            return;
        }
        _open = new MacUpdateWindow();
        _open.Closed += (_, _) => _open = null;
        _open.Show();
        _open.Activate();
    }

    private MacUpdateWindow()
    {
        Title = "Endbar Updates";
        Width = 500;
        Height = 560;
        CanResize = false;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Background = MacTheme.Brush("Lb.Panel");

        var root = new StackPanel { Spacing = 12, Margin = new Thickness(20) };
        root.Children.Add(MacUi.Text("Endbar updates", 16, MacTheme.Brush("Lb.Text"), FontWeight.SemiBold));
        root.Children.Add(MacUi.Text("Endbar " + UpdateService.I.Current, 11.5, MacTheme.Brush("Lb.Text3")));
        root.Children.Add(_body);

        Content = new ScrollViewer { Content = root };

        UpdateService.I.Changed += OnChanged;
        Closed += (_, _) => UpdateService.I.Changed -= OnChanged;
        Render();
        if (UpdateService.I.State is UpdateState.Unknown) UpdateService.I.Check();
    }

    private void OnChanged() => Dispatcher.UIThread.Post(Render);

    private void Render()
    {
        var updates = UpdateService.I;
        _body.Children.Clear();

        var status = updates.State switch
        {
            UpdateState.Checking => "Checking for updates…",
            UpdateState.UpToDate => $"Endbar {updates.Current} is the newest version.",
            UpdateState.Available => $"Version {updates.Available!.Version} is available.",
            UpdateState.Downloading => $"Downloading… {updates.DownloadProgress:0}%",
            UpdateState.ReadyToInstall => "Downloaded. Restart to finish installing.",
            UpdateState.Failed => "Update check failed: " + (updates.Error ?? "unknown error"),
            _ => updates.Error ?? "No update source configured yet."
        };
        var statusText = MacUi.Text(status, 11.5, MacTheme.Brush("Lb.Text2"));
        statusText.TextWrapping = TextWrapping.Wrap;
        _body.Children.Add(statusText);

        var release = updates.Available ?? updates.Latest;
        if (release is { Notes.Count: > 0 })
        {
            _body.Children.Add(MacUi.Text($"What's new in {release.Version}", 12.5,
                MacTheme.Brush("Lb.Text"), FontWeight.SemiBold));
            foreach (var note in release.Notes)
            {
                var line = MacUi.Text("•  " + note, 11, MacTheme.Brush("Lb.Text2"));
                line.TextWrapping = TextWrapping.Wrap;
                _body.Children.Add(line);
            }
        }

        _primary ??= CreatePrimary();
        switch (updates.State)
        {
            case UpdateState.Available:
                SetPrimary("Download update", () => _ = UpdateService.I.DownloadAsync());
                break;
            case UpdateState.ReadyToInstall:
                SetPrimary("Update and restart", () =>
                {
                    if (!UpdateService.I.ApplyAndRestart()) return;
                    MacTray.Quit();
                });
                break;
            case UpdateState.Downloading:
                SetPrimary("Downloading…", null);
                break;
            default:
                SetPrimary("Check for updates", () => UpdateService.I.Check(force: true));
                break;
        }

        if (!_body.Children.Contains(_primary))
        {
            _body.Children.Add(new Border { Height = 6 });
            _body.Children.Add(_primary);
            _body.Children.Add(MacUi.Text(
                OperatingSystem.IsMacOS()
                    ? "The app bundle is replaced after Endbar quits, then reopened."
                    : "Updates are installed by the Windows build.",
                10, MacTheme.Brush("Lb.Text3")));
        }
    }

    private Action? _action;

    private Button CreatePrimary()
    {
        var button = new Button
        {
            Padding = new Thickness(14, 7, 14, 7),
            BorderThickness = new Thickness(0),
            CornerRadius = new CornerRadius(8),
            Background = MacUi.Accent(0.9),
            HorizontalAlignment = HorizontalAlignment.Left
        };
        button.Click += (_, _) => _action?.Invoke();
        return button;
    }

    private void SetPrimary(string text, Action? action)
    {
        if (_primary is null) return;
        _primary.Content = MacUi.Text(text, 12, Brushes.White, FontWeight.SemiBold);
        _primary.IsEnabled = action is not null;
        _primary.Opacity = action is null ? 0.6 : 1;
        _action = action;
    }
}
