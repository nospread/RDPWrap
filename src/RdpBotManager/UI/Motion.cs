using System.Drawing;
using System.Runtime.InteropServices;

namespace RdpBotManager.UI;

/// <summary>Easing curves (slow in / slow out).</summary>
internal enum Ease
{
    Out,
    In,
    InOut
}

/// <summary>
/// Motion tokens and a tiny tween engine (see SKILL.md, ux-motion-principles).
/// Same kind of motion always uses the same duration and easing.
/// </summary>
internal static class Motion
{
    // ---- Motion tokens ----
    public const int Instant = 80;   // frequent actions, hover color
    public const int Fast = 150;     // micro-interactions: press, toggle
    public const int Base = 220;     // dropdowns, tooltips, small transitions
    public const int Slow = 320;     // modals, drawers, larger panels
    public const int Stagger = 40;   // list entrance delay between items

    private static readonly bool ReducedMotion = DetectReducedMotion();

    /// <summary>True when Windows "Show animations" is off (or RDPBM_REDUCED_MOTION=1).</summary>
    public static bool Reduced => ReducedMotion;

    /// <summary>Create a tween; cancel with Dispose() on the returned object.</summary>
    public static Tween Tween(double from, double to, int durationMs, Ease easing, Action<double> step, Action? done = null, int delayMs = 0)
        => new(from, to, durationMs, easing, step, done, delayMs);

    /// <summary>cubic-bezier easing; linear is not offered because it is only for loops.</summary>
    public static double Evaluate(double t, Ease easing) => easing switch
    {
        Ease.Out => Bezier(t, 0.22, 1.0, 0.36, 1.0),      // entering
        Ease.In => Bezier(t, 0.55, 0.0, 1.0, 0.45),       // exiting
        Ease.InOut => Bezier(t, 0.65, 0.0, 0.35, 1.0),    // moving on screen
        _ => t
    };

    /// <summary>
    /// Horizontal shake used for validation errors (Exaggeration), ~350ms.
    /// Only leaf fields (absolutely positioned in a plain panel) are shaken, so the
    /// offset is a visual translateX with no sibling reflow.
    /// </summary>
    public static void Shake(Control c)
    {
        if (Reduced || c is null) return;
        var original = c.Location;
        var amplitude = Ui.S(8f);
        Tween(0, 1, 350, Ease.Out, v =>
        {
            if (c.IsDisposed) return;
            var dx = amplitude * Math.Sin(v * Math.PI * 4) * (1 - v);
            c.Location = new Point(original.X + (int)Math.Round(dx), original.Y);
        }, () =>
        {
            if (!c.IsDisposed) c.Location = original;
        });
    }

    private static double Bezier(double x, double p1x, double p1y, double p2x, double p2y)
    {
        if (x <= 0) return 0;
        if (x >= 1) return 1;
        var t = x;
        for (var i = 0; i < 12; i++)
        {
            var cx = 3 * p1x * t * (1 - t) * (1 - t) + 3 * p2x * t * t * (1 - t) + t * t * t - x;
            if (Math.Abs(cx) < 1e-5) break;
            var dx = 3 * p1x * (1 - t) * (1 - t) + 6 * t * (1 - t) * (p2x - p1x) + 3 * p2x * t * t;
            if (Math.Abs(dx) < 1e-5) break;
            t -= cx / dx;
            if (t <= 0) { t = 0; break; }
            if (t >= 1) { t = 1; break; }
        }
        return 3 * p1y * t * (1 - t) * (1 - t) + 3 * p2y * t * t * (1 - t) + t * t * t;
    }

    private static bool DetectReducedMotion()
    {
        try
        {
            if (Environment.GetEnvironmentVariable("RDPBM_REDUCED_MOTION") == "1") return true;
            // SPI_GETCLIENTAREAANIMATION: 1 = animations enabled, 0 = reduced motion requested.
            const uint spiGetClientAreaAnimation = 0x1042;
            var value = 0;
            if (SystemParametersInfo(spiGetClientAreaAnimation, 0, ref value, 0))
                return value == 0;
        }
        catch { /* fall through */ }
        return false;
    }

    [DllImport("user32.dll")]
    private static extern bool SystemParametersInfo(uint uiAction, uint uiParam, ref int pvParam, uint fWinIni);
}

/// <summary>One eased value animation. Cancel via Dispose().</summary>
internal sealed class Tween : IDisposable
{
    private readonly System.Windows.Forms.Timer _timer;
    private readonly long _start;
    private readonly int _delayMs;
    private readonly int _durationMs;
    private readonly double _from;
    private readonly double _to;
    private readonly Ease _ease;
    private readonly Action<double> _step;
    private readonly Action? _done;
    private bool _finished;

    public Tween(double from, double to, int durationMs, Ease ease, Action<double> step, Action? done = null, int delayMs = 0)
    {
        _from = from;
        _to = to;
        _durationMs = durationMs;
        _ease = ease;
        _step = step;
        _done = done;
        _delayMs = delayMs;
        _start = Environment.TickCount64;

        if (Motion.Reduced)
        {
            // Reduced motion: snap, do not animate.
            _finished = true;
            step(to);
            done?.Invoke();
            _timer = new System.Windows.Forms.Timer(); // never started, disposed with the tween
            return;
        }

        _timer = new System.Windows.Forms.Timer { Interval = 16 };
        _timer.Tick += OnTick;
        _timer.Start();
    }

    private void OnTick(object? sender, EventArgs e)
    {
        if (_finished) return;
        var elapsed = Environment.TickCount64 - _start;
        if (elapsed < _delayMs)
        {
            _step(_from);
            return;
        }
        var t = (elapsed - _delayMs) / (double)_durationMs;
        if (t >= 1.0)
        {
            _finished = true;
            _timer.Stop();
            _timer.Dispose();
            _step(_to);
            _done?.Invoke();
        }
        else
        {
            _step(_from + (_to - _from) * Motion.Evaluate(t, _ease));
        }
    }

    public void Dispose()
    {
        _finished = true;
        _timer.Stop();
        _timer.Dispose();
    }
}
