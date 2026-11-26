namespace Endbar.UI.Widgets;

public static partial class WidgetCatalog
{
    static partial void RegisterFiles(WidgetRegistry r)
    {
        r.Register(() => new AppsTile());
        r.Register(() => new RecentlyOpenedWidget());
        r.Register(() => new RecycleBinWidget());
        r.Register(() => new SearchWidget());
        r.Register(() => new CommandsWidget());
        r.Register(() => new ScreenshotCaptureWidget());
        r.Register(() => new DownloadsWidget());
        r.Register(() => new WallpaperGalleryWidget());
    }
}
