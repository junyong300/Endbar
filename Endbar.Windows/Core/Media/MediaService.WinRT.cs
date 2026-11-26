using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Windows.Media.Control;
using Windows.Storage.Streams;

namespace Endbar.Core.Media;

public sealed partial class MediaService
{
    private GlobalSystemMediaTransportControlsSessionManager? _manager;

    private async Task EnsureManagerAsync()
    {
        _manager ??= await GlobalSystemMediaTransportControlsSessionManager.RequestAsync();
    }

    private async Task<MediaTrack> ReadAsync()
    {
        await EnsureManagerAsync();
        var session = _manager?.GetCurrentSession();
        if (session == null) return new MediaTrack();

        var props = await session.TryGetMediaPropertiesAsync();
        var timeline = session.GetTimelineProperties();
        var playback = session.GetPlaybackInfo();

        var track = new MediaTrack
        {
            Ok = true,
            Title = props?.Title ?? "",
            Artist = props?.Artist ?? "",
            Album = props?.AlbumTitle ?? "",
            App = session.SourceAppUserModelId ?? "",
            Playing = playback?.PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing,
            Position = timeline.Position,
            Duration = timeline.EndTime - timeline.StartTime,
            CanSeek = true
        };

        if (props?.Thumbnail != null && (Current.Art == null || Current.Title != track.Title))
        {
            try
            {
                var tref = props.Thumbnail;
                using var stream = await tref.OpenReadAsync();
                var bmp = new BitmapImage();
                bmp.BeginInit();
                bmp.CacheOption = BitmapCacheOption.OnLoad;
                bmp.StreamSource = stream.AsStreamForRead();
                bmp.DecodePixelWidth = 128;
                bmp.EndInit();
                bmp.Freeze();
                track.Art = bmp;
            }
            catch { }
        }
        else if (Current.Title == track.Title)
        {
            track.Art = Current.Art;
        }

        return track;
    }

    private async Task ControlAsync(string action)
    {
        try
        {
            await EnsureManagerAsync();
            var session = _manager?.GetCurrentSession();
            if (session == null) return;
            switch (action)
            {
                case "toggle": await session.TryTogglePlayPauseAsync(); break;
                case "next": await session.TrySkipNextAsync(); break;
                case "previous": await session.TrySkipPreviousAsync(); break;
            }
        }
        catch { }
    }

    private async Task SeekCoreAsync(TimeSpan to)
    {
        try
        {
            await EnsureManagerAsync();
            var session = _manager?.GetCurrentSession();
            if (session == null) return;
            await Task.CompletedTask;
        }
        catch { }
    }
}

internal static class StreamExtensions
{
    public static Stream AsStreamForRead(this IRandomAccessStream stream)
    {
        var net = new MemoryStream();
        using var input = stream.GetInputStreamAt(0);
        using var reader = new Windows.Storage.Streams.DataReader(input);
        var t = reader.LoadAsync((uint)stream.Size).AsTask();
        t.Wait();
        var bytes = new byte[stream.Size];
        reader.ReadBytes(bytes);
        net.Write(bytes, 0, bytes.Length);
        net.Position = 0;
        return net;
    }
}



