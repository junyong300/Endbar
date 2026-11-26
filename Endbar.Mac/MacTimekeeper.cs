namespace Endbar.Mac;

/// <summary>Countdown timer. Pure state so it can be tested without a UI.</summary>
public sealed class CountdownState
{
    public TimeSpan Duration { get; private set; } = TimeSpan.FromMinutes(5);
    public TimeSpan Remaining { get; private set; } = TimeSpan.FromMinutes(5);
    public bool Running { get; private set; }
    public bool Finished => Remaining <= TimeSpan.Zero;

    public void Set(TimeSpan duration)
    {
        Duration = duration < TimeSpan.Zero ? TimeSpan.Zero : duration;
        Remaining = Duration;
        Running = false;
    }

    public void Start() { if (!Finished) Running = true; }
    public void Pause() => Running = false;

    public void Reset()
    {
        Remaining = Duration;
        Running = false;
    }

    /// <summary>Advance by one tick; returns true when this call completed the countdown.</summary>
    public bool Tick(TimeSpan delta)
    {
        if (!Running || delta <= TimeSpan.Zero) return false;
        var wasRunning = !Finished;
        Remaining -= delta;
        if (Remaining <= TimeSpan.Zero)
        {
            Remaining = TimeSpan.Zero;
            Running = false;
            return wasRunning;
        }
        return false;
    }

    public double Progress => Duration <= TimeSpan.Zero ? 0 : Math.Clamp(1 - Remaining / Duration, 0, 1) * 100;
}

/// <summary>Stopwatch that accumulates while running.</summary>
public sealed class StopwatchState
{
    public TimeSpan Elapsed { get; private set; }
    public bool Running { get; private set; }
    public readonly List<TimeSpan> Laps = new();

    public void Start() => Running = true;
    public void Stop() => Running = false;
    public void Toggle() => Running = !Running;

    public void Reset()
    {
        Elapsed = TimeSpan.Zero;
        Running = false;
        Laps.Clear();
    }

    public void Tick(TimeSpan delta)
    {
        if (!Running || delta <= TimeSpan.Zero) return;
        Elapsed += delta;
    }

    public void Lap()
    {
        if (Elapsed <= TimeSpan.Zero) return;
        Laps.Add(Elapsed);
        if (Laps.Count > 20) Laps.RemoveAt(0);
    }

    public static string Format(TimeSpan value) =>
        value.TotalHours >= 1
            ? ((int)value.TotalHours) + value.ToString(@"\:mm\:ss")
            : value.ToString(@"mm\:ss\.ff");
}

/// <summary>25/5 focus cycles with a completed-session count.</summary>
public sealed class PomodoroState
{
    public TimeSpan Focus { get; set; } = TimeSpan.FromMinutes(25);
    public TimeSpan Break { get; set; } = TimeSpan.FromMinutes(5);
    public TimeSpan Remaining { get; private set; }
    public bool OnBreak { get; private set; }
    public bool Running { get; private set; }
    public int Completed { get; private set; }

    public PomodoroState() => Remaining = Focus;

    public TimeSpan PhaseLength => OnBreak ? Break : Focus;
    public double Progress => PhaseLength <= TimeSpan.Zero ? 0 : Math.Clamp(1 - Remaining / PhaseLength, 0, 1) * 100;

    public void Start() { if (!Running && Remaining > TimeSpan.Zero) Running = true; }
    public void Pause() => Running = false;

    public void Reset()
    {
        Running = false;
        OnBreak = false;
        Remaining = Focus;
    }

    /// <summary>Advance one tick; returns true when a phase change happened.</summary>
    public bool Tick(TimeSpan delta)
    {
        if (!Running || delta <= TimeSpan.Zero) return false;
        Remaining -= delta;
        if (Remaining > TimeSpan.Zero) return false;

        if (OnBreak)
        {
            OnBreak = false;
            Remaining = Focus;
        }
        else
        {
            Completed++;
            OnBreak = true;
            Remaining = Break;
        }
        return true;
    }
}
