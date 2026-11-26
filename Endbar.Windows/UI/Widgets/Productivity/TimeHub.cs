using System.Windows;

namespace Endbar.UI.Widgets;

/// <summary>
/// Shared, static state for the Pomodoro / Timer / Stopwatch tiles and their cards.
/// All timing is driven off <see cref="AppRuntime"/> ticks (1 Hz) from the widgets'
/// OnTick, so nothing here owns a timer or does any I/O.
/// </summary>
public static class TimeHub
{
    /// <summary>Raised when a control changes state (start / pause / phase / reset).</summary>
    public static event Action? Changed;

    private static void Fire() { try { Changed?.Invoke(); } catch { } }

    // ------------------------------------------------------------------ Pomodoro
    public static int Rounds = 4;
    public static int FocusMinutes = 25;
    public static int BreakMinutes = 5;
    public static int Round = 1;
    public static bool OnBreak;
    public static bool PomoRunning;
    private static double _pomoLeft = FocusMinutes * 60.0;
    private static DateTime _pomoEnd;

    private static double PhaseSeconds => (OnBreak ? BreakMinutes : FocusMinutes) * 60.0;

    public static double PomoLeft(DateTime now) =>
        PomoRunning ? Math.Max(0, (_pomoEnd - now).TotalSeconds) : _pomoLeft;

    public static double PomoProgress(DateTime now)
    {
        double total = PhaseSeconds;
        return total <= 0 ? 0 : Math.Clamp(PomoLeft(now) / total, 0, 1);
    }

    public static void PomoToggle(DateTime now)
    {
        if (PomoRunning) { _pomoLeft = PomoLeft(now); PomoRunning = false; }
        else
        {
            if (_pomoLeft <= 0.5) _pomoLeft = PhaseSeconds > 0 ? PhaseSeconds : 60;
            _pomoEnd = now.AddSeconds(_pomoLeft);
            PomoRunning = true;
        }
        Fire();
    }

    /// <summary>Skip the current phase (also used when a phase runs out).</summary>
    public static void PomoSkip(DateTime now)
    {
        if (!OnBreak)
        {
            if (Round >= Rounds)
            {
                // Finished a full set: back to round 1, ready again.
                Round = 1; OnBreak = false; PomoRunning = false; _pomoLeft = FocusMinutes * 60.0;
            }
            else
            {
                OnBreak = true;
                _pomoLeft = BreakMinutes * 60.0;
                if (PomoRunning) _pomoEnd = now.AddSeconds(_pomoLeft);
            }
        }
        else
        {
            OnBreak = false;
            if (Round < Rounds) Round++;
            _pomoLeft = FocusMinutes * 60.0;
            if (PomoRunning) _pomoEnd = now.AddSeconds(_pomoLeft);
        }
        Fire();
    }

    public static void PomoReset()
    {
        PomoRunning = false; OnBreak = false; Round = 1; _pomoLeft = FocusMinutes * 60.0; Fire();
    }

    public static void PomoSetLengths(int focusMinutes, int breakMinutes, int rounds)
    {
        FocusMinutes = Math.Clamp(focusMinutes, 1, 180);
        BreakMinutes = Math.Clamp(breakMinutes, 1, 60);
        Rounds = Math.Clamp(rounds, 1, 12);
        if (Round > Rounds) Round = Rounds;
        if (!PomoRunning) _pomoLeft = PhaseSeconds;
        Fire();
    }

    // --------------------------------------------------------------------- Timer
    public static int TimerLength = 60;
    public static bool TimerRunning;
    private static double _timerLeft = 60;
    private static DateTime _timerEnd;
    public static bool TimerFinished { get; private set; }

    public static double TimerLeft(DateTime now)
    {
        double left = TimerRunning ? Math.Max(0, (_timerEnd - now).TotalSeconds) : _timerLeft;
        return left;
    }

    public static void TimerToggle(DateTime now)
    {
        if (TimerRunning) { _timerLeft = TimerLeft(now); TimerRunning = false; }
        else
        {
            if (_timerLeft <= 0.5) _timerLeft = TimerLength;
            TimerFinished = false;
            _timerEnd = now.AddSeconds(_timerLeft);
            TimerRunning = true;
        }
        Fire();
    }

    public static void TimerSet(int seconds)
    {
        TimerLength = Math.Clamp(seconds, 1, 99 * 3600 + 59 * 60 + 59);
        TimerRunning = false; _timerLeft = TimerLength; TimerFinished = false; Fire();
    }

    public static void TimerReset() { TimerRunning = false; _timerLeft = TimerLength; TimerFinished = false; Fire(); }

    // ----------------------------------------------------------------- Stopwatch
    public static bool SwRunning;
    private static DateTime _swStart;
    private static TimeSpan _swAcc;
    public static readonly List<TimeSpan> Laps = new();

    public static TimeSpan SwElapsed(DateTime now) =>
        _swAcc + (SwRunning ? now - _swStart : TimeSpan.Zero);

    public static void SwToggle(DateTime now)
    {
        if (SwRunning) { _swAcc = SwElapsed(now); SwRunning = false; }
        else { _swStart = now; SwRunning = true; }
        Fire();
    }

    public static void SwLap(DateTime now)
    {
        if (!SwRunning && _swAcc.TotalSeconds < 0.05) return;
        Laps.Insert(0, SwElapsed(now));
        Fire();
    }

    public static void SwReset()
    {
        SwRunning = false; _swAcc = TimeSpan.Zero; Laps.Clear(); Fire();
    }

    // ------------------------------------------------------------------- Syncing
    /// <summary>Advance the clocks. Cheap and idempotent; called from each tile's OnTick.</summary>
    public static void Sync(DateTime now)
    {
        try
        {
            if (PomoRunning && now >= _pomoEnd) PomoSkip(now);
            if (TimerRunning && now >= _timerEnd)
            {
                TimerRunning = false; _timerLeft = 0; TimerFinished = true; Fire();
            }
        }
        catch { }
    }

    // ---------------------------------------------------------------- Formatting
    /// <summary>mm:ss (minutes always two digits).</summary>
    public static string MMSS(double seconds)
    {
        int s = (int)Math.Round(Math.Max(0, seconds), MidpointRounding.AwayFromZero);
        return $"{s / 60:00}:{s % 60:00}";
    }

    /// <summary>m:ss or h:mm:ss – no leading zero on the leading unit.</summary>
    public static string ShortClock(double seconds)
    {
        int s = (int)Math.Round(Math.Max(0, seconds), MidpointRounding.AwayFromZero);
        return s >= 3600 ? $"{s / 3600}:{s % 3600 / 60:00}:{s % 60:00}" : $"{s / 60}:{s % 60:00}";
    }

    public static string StopwatchText(double seconds, bool tenths)
    {
        int s = (int)Math.Floor(Math.Max(0, seconds));
        string core = s >= 3600 ? $"{s / 3600}:{s % 3600 / 60:00}:{s % 60:00}" : $"{s / 60}:{s % 60:00}";
        if (!tenths) return core;
        int tenth = (int)((seconds - s) * 10);
        return core + "." + tenth;
    }
}
