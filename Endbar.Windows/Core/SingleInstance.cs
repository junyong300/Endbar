using System.Threading;

namespace Endbar;

/// <summary>
/// Keeps a single dock per user. The second process signals the first through a named event,
/// and the first re-shows its window, so "launch Endbar" always ends with a visible dock.
/// </summary>
public static class SingleInstance
{
    private const string MutexName = @"Local\Endbar.Dock.SingleInstance";
    private const string EventName = @"Local\Endbar.Dock.Show";

    private static Mutex? _mutex;
    private static EventWaitHandle? _activation;
    private static RegisteredWaitHandle? _registration;

    /// <summary>True when this process owns the dock; false means another one already does.</summary>
    public static bool TryClaim()
    {
        try
        {
            _mutex = new Mutex(initiallyOwned: true, MutexName, out var createdNew);
            if (!createdNew)
            {
                _mutex.Dispose();
                _mutex = null;
                return false;
            }

            _activation = new EventWaitHandle(false, EventResetMode.AutoReset, EventName);
            _registration = ThreadPool.RegisterWaitForSingleObject(
                _activation,
                (_, _) => System.Windows.Application.Current?.Dispatcher.BeginInvoke(
                    new Action(OnActivateRequested)),
                null,
                Timeout.Infinite,
                executeOnlyOnce: false);
            return true;
        }
        catch
        {
            // Never let the guard stop the app from starting.
            return true;
        }
    }

    /// <summary>Called in the second process: tells the running one to come forward.</summary>
    public static void ActivateRunning()
    {
        try
        {
            if (EventWaitHandle.TryOpenExisting(EventName, out var handle))
            {
                handle.Set();
                handle.Dispose();
            }
        }
        catch { }
    }

    /// <summary>Raised on the UI thread when another launch asked this instance to show itself.</summary>
    public static event Action? ActivationRequested;

    private static void OnActivateRequested()
    {
        try { ActivationRequested?.Invoke(); } catch { }
    }
}
