using System.Drawing;
using System.Drawing.Drawing2D;

namespace RdpBotManager.UI;

/// <summary>
/// iOS-style switch: rounded track with a sliding knob.
/// The knob stretches while travelling and settles back (squash & stretch, slow in/out).
/// </summary>
internal sealed class ToggleSwitch : Control
{
    private bool _checked;
    private double _pos;
    private Tween? _tween;

    public event EventHandler? CheckedChanged;

    public ToggleSwitch()
    {
        Size = new Size(46, 26);
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                 ControlStyles.SupportsTransparentBackColor | ControlStyles.Selectable, true);
        BackColor = Color.Transparent;
        Cursor = Cursors.Hand;
        TabStop = false;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _tween?.Dispose();
        base.Dispose(disposing);
    }

    public bool Checked
    {
        get => _checked;
        set => SetChecked(value, true);
    }

    public void SetChecked(bool value, bool animate = true)
    {
        if (_checked == value) return;
        _checked = value;
        AnimateTo(value ? 1 : 0, animate);
        CheckedChanged?.Invoke(this, EventArgs.Empty);
    }

    private void AnimateTo(double target, bool animate)
    {
        if (!animate || Motion.Reduced)
        {
            _pos = target;
            Invalidate();
            return;
        }
        _tween?.Dispose();
        _tween = Motion.Tween(_pos, target, Motion.Fast, Ease.Out,
            v => { _pos = v; Invalidate(); },
            () => { _pos = target; Invalidate(); });
    }

    protected override void OnClick(EventArgs e)
    {
        SetChecked(!_checked, true);
        base.OnClick(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        var track = new RectangleF(0, 0, Width, Height);
        var trackColor = Theme.Lerp(Theme.TrackOff, Theme.Accent, _pos);
        using (var path = Theme.RoundedPath(track, Height / 2f))
        using (var b = new SolidBrush(trackColor))
        {
            g.FillPath(b, path);
        }

        var pad = 3f;
        var d = Height - pad * 2f;
        var stretch = 1f + 0.16f * (float)Math.Sin(Math.PI * _pos); // squash & stretch while travelling
        var knobW = d * stretch;
        var travel = Width - pad * 2f - d;
        var x = pad + travel * (float)_pos - (knobW - d) / 2f;
        var knobRect = new RectangleF(x, pad, knobW, d);

        using (var sh = new SolidBrush(Color.FromArgb(45, 0, 0, 0)))
            g.FillEllipse(sh, knobRect.X, knobRect.Y + 1.5f, knobRect.Width, knobRect.Height);
        using (var kb = new SolidBrush(Theme.Knob))
            g.FillEllipse(kb, knobRect);
    }
}
