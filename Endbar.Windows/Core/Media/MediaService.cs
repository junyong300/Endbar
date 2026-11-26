using System.Windows.Media;

namespace Endbar.Core.Media;

public sealed class MediaTrack
{
    public bool Ok { get; set; }
    public string Title { get; set; } = "";
    public string Artist { get; set; } = "";
    public string Album { get; set; } = "";
    public string App { get; set; } = "";
    public bool Playing { get; set; }
    public TimeSpan Position { get; set; }
    public TimeSpan Duration { get; set; }
    public bool CanSeek { get; set; }
    public ImageSource? Art { get; set; }
    public Color? ArtColor { get; set; }
    public bool HasTrack => !string.IsNullOrWhiteSpace(Title);
}

/// <summary>Reads the Windows media session (whatever app is playing).</summary>
public sealed partial class MediaService
{
    private DateTime _lastPoll = DateTime.MinValue;
    private readonly TimeSpan _interval = TimeSpan.FromMilliseconds(900);

    public MediaTrack Current { get; private set; } = new();
    public event Action? Changed;

    private int _ticks;

    public void Poll()
    {
        if (DateTime.UtcNow - _lastPoll < _interval) return;
        _lastPoll = DateTime.UtcNow;
        _ = PollAsync();
    }

    private async Task PollAsync()
    {
        try
        {
            var next = await ReadAsync();
            bool changed = next.Title != Current.Title || next.Playing != Current.Playing ||
                           next.Position.TotalSeconds - Current.Position.TotalSeconds > 2 ||
                           next.Ok != Current.Ok || next.Artist != Current.Artist;
            Current = next;
            if (changed) Changed?.Invoke();
        }
        catch { }
    }

    public Task PlayPauseAsync() => ControlAsync("toggle");
    public Task NextAsync() => ControlAsync("next");
    public Task PreviousAsync() => ControlAsync("previous");
    public Task SeekAsync(TimeSpan to) => SeekCoreAsync(to);

    // implemented in MediaService.WinRT.cs
    partial void ConfigureCore();
}
