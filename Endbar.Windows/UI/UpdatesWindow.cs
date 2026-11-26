using System.Windows;
using System.Windows.Controls;
using Endbar.Core.Updates;
using Endbar.UI.Windows;

namespace Endbar.UI;

/// <summary>
/// "Update and restart" prompt and the patch notes for each version. Shown when a newer
/// release is published, and once after Endbar itself has been updated.
/// </summary>
public sealed class UpdateWindow : LbWindow
{
    private static UpdateWindow? _open;
    private readonly StackPanel _bodyPanel = new();
    private readonly Border _primary;

    public static void ShowSingleton()
    {
        if (_open is { IsVisible: true })
        {
            _open.Activate();
            return;
        }
        _open = new UpdateWindow();
        _open.Closed += (_, _) => _open = null;
        _open.Show();
    }

    private UpdateWindow() : base("Updates", 460, 520)
    {
        var updates = UpdateService.I;
        var current = Lb.Text($"Endbar {updates.Current}", 12.5, Lb.Txt2);

        _primary = Lb.AccentButton("Check for updates", () => _primaryAction?.Invoke());

        var header = new StackPanel();
        header.Children.Add(Lb.Text("Endbar updates", 16, Lb.Txt, FontWeights.SemiBold));
        header.Children.Add(current);
        header.Margin = new Thickness(0, 0, 0, 10);

        var root = new StackPanel();
        root.Margin = new Thickness(18);
        root.Children.Add(header);
        root.Children.Add(_bodyPanel);
        root.Children.Add(new Border { Height = 12 });
        root.Children.Add(_primary);

        SetContent(new ScrollViewer { Content = root, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });

        UpdateService.I.Changed += Render;
        Closed += (_, _) => UpdateService.I.Changed -= Render;
        Render();
        if (UpdateService.I.State is UpdateState.Unknown) UpdateService.I.Check();
    }

    private void Render()
    {
        var updates = UpdateService.I;
        _bodyPanel.Children.Clear();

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

        var statusText = Lb.Text(status, 12, Lb.Txt2);
        statusText.TextWrapping = TextWrapping.Wrap;
        _bodyPanel.Children.Add(statusText);

        var release = updates.Available ?? updates.Latest;
        if (release is not null && release.Notes.Count > 0)
        {
            _bodyPanel.Children.Add(new Border { Height = 10 });
            _bodyPanel.Children.Add(Lb.Text($"What's new in {release.Version}", 13, Lb.Txt, FontWeights.SemiBold));
            foreach (var note in release.Notes)
            {
                var bullet = Lb.Text("•  " + note, 11.5, Lb.Txt2);
                bullet.TextWrapping = TextWrapping.Wrap;
                bullet.Margin = new Thickness(0, 4, 0, 0);
                _bodyPanel.Children.Add(bullet);
            }
        }

        // Primary button follows the state: check → download → restart.
        switch (updates.State)
        {
            case UpdateState.Available:
                SetPrimary("Download update", () => { _ = UpdateService.I.DownloadAsync(); });
                break;
            case UpdateState.ReadyToInstall:
                SetPrimary("Update and restart", () =>
                {
                    if (!UpdateService.I.ApplyAndRestart()) return;
                    Application.Current?.Shutdown();
                });
                break;
            case UpdateState.Downloading:
                SetPrimary("Downloading…", null);
                break;
            default:
                SetPrimary("Check for updates", () => UpdateService.I.Check(force: true));
                break;
        }
    }

    private Action? _primaryAction;

    private void SetPrimary(string text, Action? action)
    {
        _primary.Child = Lb.Text(text, 12, Lb.Txt, FontWeights.SemiBold);
        _primary.IsEnabled = action is not null;
        _primary.Opacity = action is null ? 0.6 : 1;
        _primary.Cursor = action is null ? Cursors.Arrow : Cursors.Hand;
        _primaryAction = action;
    }
}


