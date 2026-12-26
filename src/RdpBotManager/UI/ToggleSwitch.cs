using System.Drawing;
using System.Drawing.Drawing2D;

namespace RdpBotManager.UI;

/// <summary>
/// Compact macOS-style switch: 38×22 track inside a 44×30 hit target.
/// The knob stretches slightly while travelling, hover eases the track tint,
/// and Space toggles when focused.
/// </summary>
internal sealed class ToggleSwitch : Control
{
    private const float TrackWidth = 38f;
    private const float TrackHeight = 22f;
    private const float HitWidth = 44f;
    private const float HitHeight = 30f;

    private bool _checked;
    private double _pos;
    private double _hoverT;
    private bool _pressed;
    private Tween? _tween;
    private Tween? _hoverTween;

    public event EventHandler? CheckedChanged;

    public ToggleSwitch()
    {
        Size = Ui.Size((int)HitWidth, (int)HitHeight);
        AccessibleRole = AccessibleRole.CheckButton;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                 ControlStyles.SupportsTransparentBackColor | ControlStyles.Selectable, true);
        BackColor = Color.Transparent;
        Cursor = Cursors.Hand;
        TabStop = true;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _tween?.Dispose();
            _hoverTween?.Dispose();
        }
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
        AccessibleDescription = _checked ? "On" : "Off";
        AnimateTo(value ? 1 : 0, animate);
        CheckedChanged?.Invoke(this, EventArgs.Empty);
    }

    private void AnimateTo(double target, bool animate)
    {
        if (!animate || Motion.Reduced)
        {
            _tween?.Dispose();
            _tween = null;
            _pos = target;
            Invalidate();
            return;
        }
        _tween?.Dispose();
        _tween = Motion.Tween(_pos, target, Motion.Fast, Ease.Out,
            v => { _pos = v; Invalidate(); },
            () => { _pos = target; Invalidate(); });
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        base.OnMouseEnter(e);
        if (Enabled) RunHover(1);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _pressed = false;
        Invalidate();
        if (Enabled) RunHover(0);
    }

    private void RunHover(double target)
    {
        _hoverTween?.Dispose();
        if (Motion.Reduced)
        {
            _hoverT = target;
            Invalidate();
            return;
        }
        if (Math.Abs(_hoverT - target) < 0.001) return;
        _hoverTween = Motion.Tween(_hoverT, target, Motion.Fast, Ease.Out, v =>
        {
            _hoverT = v;
            Invalidate();
        });
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left && Enabled)
        {
            if (CanFocus) Focus();
            _pressed = true;
            Invalidate();
        }
        base.OnMouseDown(e);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        if (_pressed)
        {
            _pressed = false;
            Invalidate();
        }
        base.OnMouseUp(e);
    }

    protected override void OnClick(EventArgs e)
    {
        if (Enabled)
        {
            SetChecked(!_checked, true);
            base.OnClick(e);
        }
    }

    protected override bool IsInputKey(Keys keyData) =>
        keyData == Keys.Space || base.IsInputKey(keyData);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Space && Enabled)
        {
            e.Handled = true;
            e.SuppressKeyPress = true;
            OnClick(EventArgs.Empty);
            return;
        }
        base.OnKeyDown(e);
    }

    protected override void OnGotFocus(EventArgs e)
    {
        base.OnGotFocus(e);
        Invalidate();
    }

    protected override void OnLostFocus(EventArgs e)
    {
        base.OnLostFocus(e);
        Invalidate();
    }

    protected override void OnEnabledChanged(EventArgs e)
    {
        base.OnEnabledChanged(e);
        _hoverTween?.Dispose();
        _hoverTween = null;
        _hoverT = 0;
        _pressed = false;
        Cursor = Enabled ? Cursors.Hand : Cursors.Default;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        var trackWidth = Math.Min(Width, Ui.S(TrackWidth));
        var trackHeight = Math.Min(Height, Ui.S(TrackHeight));
        var track = new RectangleF(
            (Width - trackWidth) / 2f,
            (Height - trackHeight) / 2f,
            trackWidth,
            trackHeight);

        var off = Theme.Lerp(Theme.TrackOff, Theme.SurfaceHover, _hoverT * 0.6);
        var on = Theme.Lerp(Theme.AccentFill, Theme.AccentFillHover, _hoverT);
        var trackColor = Enabled ? Theme.Lerp(off, on, _pos) : Theme.Lerp(Theme.TrackOff, Theme.TrackOff, _pos);
        if (Enabled && _pressed) trackColor = Theme.Lerp(trackColor, Color.Black, 0.10);

        using (var path = Theme.RoundedPath(track, trackHeight / 2f))
        using (var b = new SolidBrush(trackColor))
        {
            g.FillPath(b, path);
            using var edge = new Pen(Color.FromArgb(Enabled ? 34 : 16, 255, 255, 255), Math.Max(1f, Ui.S(1f)));
            g.DrawPath(edge, path);
        }

        var pad = Ui.S(2f);
        var d = trackHeight - pad * 2f;
        var stretch = 1f + 0.14f * (float)Math.Sin(Math.PI * _pos);
        var knobW = d * stretch;
        var travel = trackWidth - pad * 2f - d;
        var x = track.X + pad + travel * (float)_pos - (knobW - d) / 2f;
        var knobRect = new RectangleF(x, track.Y + pad, knobW, d);

        using (var sh = new SolidBrush(Color.FromArgb(52, 0, 0, 0)))
            g.FillEllipse(sh, knobRect.X, knobRect.Y + Ui.S(1f), knobRect.Width, knobRect.Height);
        using (var kb = new SolidBrush(Enabled ? Theme.Knob : Theme.Muted))
            g.FillEllipse(kb, knobRect);

        if (Focused && ShowFocusCues)
        {
            var ringPad = Ui.S(2f);
            var ringWidth = Math.Max(1.5f, Ui.S(2f));
            var ring = new RectangleF(
                track.X - ringPad,
                track.Y - ringPad,
                track.Width + ringPad * 2f,
                track.Height + ringPad * 2f);
            using var path = Theme.RoundedPath(ring, ring.Height / 2f);
            using var pen = new Pen(Theme.Accent, ringWidth);
            g.DrawPath(pen, path);
        }
    }
}
