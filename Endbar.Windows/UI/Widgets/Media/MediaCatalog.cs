namespace Endbar.UI.Widgets;

public static partial class WidgetCatalog
{
    static partial void RegisterMedia(WidgetRegistry r)
    {
        r.Register(() => new NowPlayingLarge());
        r.Register(() => new NowPlayingCompact());
        r.Register(() => new NowPlayingMini());
        r.Register(() => new NowPlayingBar());
        r.Register(() => new AudioOutputWidget());
        r.Register(() => new MicrophoneWidget());
    }
}
