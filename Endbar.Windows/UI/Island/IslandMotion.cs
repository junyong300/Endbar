using System.Diagnostics;
using System.IO;
using System.Windows.Media;

namespace Endbar.UI.Island;

/// <summary>
/// Semi-implicit spring used for every island transition. Integrates in fixed sub-steps so the
/// motion is identical at 60, 120 and 144 Hz, and snaps exactly onto the target when it settles
/// (which lets the frame loop stop - an idle island burns no frames).
/// </summary>
public sealed class Spring
{
    public double Value;
    public double Target;
    public double Velocity;

    /// <summary>Higher = snappier. 260-420 feels like a phone-class island.</summary>
    public double Stiffness = 340;

    /// <summary>Critical damping is 2*sqrt(Stiffness); slightly below gives a soft overshoot.</summary>
    public double Damping = 30;

    public Spring(double value = 0) { Value = Target = value; }

    public bool AtRest => Math.Abs(Target - Value) < 0.05 && Math.Abs(Velocity) < 0.7;

    public void To(double target) => Target = target;

    public void Jump(double value)
    {
        Value = Target = value;
        Velocity = 0;
    }

    /// <summary>Advance by <paramref name="dt"/> seconds. Returns true while still moving.</summary>
    public bool Step(double dt)
    {
        if (AtRest) { Value = Target; Velocity = 0; return false; }
        double remaining = Math.Clamp(dt, 0, 1.0 / 20);
        const double h = 1.0 / 480.0;
        while (remaining > 1e-9)
        {
            double step = Math.Min(h, remaining);
            double accel = -Stiffness * (Value - Target) - Damping * Velocity;
            Velocity += accel * step;
            Value += Velocity * step;
            remaining -= step;
        }
        if (AtRest) { Value = Target; Velocity = 0; return false; }
        return true;
    }
}

/// <summary>A tiny critically-damped follower for values that ease towards a moving goal.</summary>
public sealed class Follower
{
    public double Value;
    public double Target;
    public double Rate = 0.22;

    public Follower(double value = 0) => Value = Target = value;

    public bool Step()
    {
        double delta = Target - Value;
        if (Math.Abs(delta) < 0.0005) { Value = Target; return false; }
        Value += delta * Rate;
        return true;
    }
}

/// <summary>Frame pump for island animation. One shared <see cref="CompositionTarget.Rendering"/>
/// subscription, started only while something is actually moving.</summary>
public sealed class IslandFrameLoop
{
    private readonly Stopwatch _clock = new();
    private TimeSpan _last;
    private bool _running;

    // Frame-time sampling for animation tuning (set ENDBAR_ANIM_LOG=1 to collect).
    private static readonly bool LogEnabled = Environment.GetEnvironmentVariable("ENDBAR_ANIM_LOG") == "1";
    private static readonly List<double> FrameTimes = new();

    /// <summary>Raised once per composed frame with the delta time in seconds.</summary>
    public event Action<double>? Frame;

    public bool Running => _running;

    public void Start()
    {
        if (_running) return;
        _running = true;
        _clock.Restart();
        _last = TimeSpan.Zero;
        CompositionTarget.Rendering += OnRendering;
    }

    public void Stop()
    {
        if (!_running) return;
        _running = false;
        CompositionTarget.Rendering -= OnRendering;
        _clock.Stop();
        if (LogEnabled && FrameTimes.Count > 3) DumpStats();
    }

    private static void DumpStats()
    {
        try
        {
            var ordered = FrameTimes.OrderBy(x => x).ToArray();
            double avg = ordered.Average() * 1000;
            double p95 = ordered[(int)(ordered.Length * 0.95)] * 1000;
            double max = ordered[^1] * 1000;
            int over20 = ordered.Count(x => x > 0.020);
            var line = $"{DateTime.Now:HH:mm:ss.fff} frames={ordered.Length} avg={avg:0.0}ms p95={p95:0.0}ms max={max:0.0}ms over20ms={over20}";
            File.AppendAllText(Path.Combine(Endbar.Core.AppPaths.DataDir, "anim.log"), line + Environment.NewLine);
            FrameTimes.Clear();
        }
        catch { }
    }

    private void OnRendering(object? sender, EventArgs e)
    {
        if (!_running) return;
        var now = _clock.Elapsed;
        double dt = (now - _last).TotalSeconds;
        _last = now;
        // A paused compositor can hand us a huge delta; clamp so springs never explode.
        if (dt <= 0 || dt > 0.25) dt = 1.0 / 60.0;
        if (LogEnabled) FrameTimes.Add(dt);
        Frame?.Invoke(dt);
    }
}

/// <summary>Easing helpers that all island transitions share.</summary>
public static class Ease
{
    // A soft "settle" curve: quick out, gentle tail. Matches spring motion when used for
    // one-shot value animation (opacity fades, colour ramps).
    public static double OutSmooth(double t) => 1 - Math.Pow(1 - t, 3);
    public static double OutBack(double t, double overshoot = 1.28)
    {
        t -= 1;
        return 1 + t * t * ((overshoot + 1) * t + overshoot);
    }
    public static double InOut(double t) => t < 0.5 ? 4 * t * t * t : 1 - Math.Pow(-2 * t + 2, 3) / 2;
    public static double Clamp01(double v) => v < 0 ? 0 : v > 1 ? 1 : v;
}
