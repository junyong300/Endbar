using Avalonia;

namespace Endbar.Mac;

internal static class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        // Headless self-report: run this on a new Mac to check every data source at once.
        if (args.Contains("--diagnose", StringComparer.OrdinalIgnoreCase))
        {
            try
            {
                Environment.ExitCode = MacDiagnostics.Run();
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("diagnostics failed: " + ex);
                Environment.ExitCode = 1;
            }
            return;
        }

        BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
    }

    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<MacApp>()
            .UsePlatformDetect()
            .LogToTrace();
}
