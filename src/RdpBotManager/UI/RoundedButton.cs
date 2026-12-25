using System.Drawing;
using System.Drawing.Drawing2D;

namespace RdpBotManager.UI;

/// <summary>
/// Rounded button with hover color tween and squash-and-stretch press
/// (principles 4, 7, 8, 14). Implements IButtonControl so it works as AcceptButton.
/// </summary>
internal sealed class RoundedButton : Control, IButtonControl
{
    private readonly bool _primary;
    private double _hoverT;
    private double _scale = 1;
    private bool _pressed;
    private Tween? _tween;

    public int Radius { get; set; } = 10;

    public RoundedButton(string text, bool primary)
    {
        _primary = primary;
        Text = text;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                 ControlStyles.SupportsTransparentBackColor | ControlStyles.Selectable, true);
        BackColor = Color.Transparent;
        Cursor = Cursors.Hand;
        TabStop = false;
    }

    public DialogResult DialogResult { get; set; } = DialogResult.None;

    public void NotifyDefault(bool value) { /* visual default state is already the primary style */ }

    public void PerformClick() => OnClick(EventArgs.Empty);

    protected override void Dispose(bool disposing)
    {
        if (disposing) _tween?.Dispose();
        base.Dispose(disposing);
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
        if (Enabled) RunHover(0);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left && Enabled)
        {
            _pressed = true;
            RunScale(0.965); // squash
        }
        base.OnMouseDown(e);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left && _pressed)
        {
            _pressed = false;
            RunRelease();
        }
        base.OnMouseUp(e);
    }

    protected override void OnEnabledChanged(EventArgs e)
    {
        base.OnEnabledChanged(e);
        Invalidate();
    }

    private void RunHover(double target) =>
        RunTween(v => { _hoverT = v; Invalidate(); }, _hoverT, target, Motion.Fast, Ease.Out);

    private void RunScale(double target) =>
        RunTween(v => { _scale = v; Invalidate(); }, _scale, target, Motion.Instant, Ease.Out);

    private void RunRelease()
    {
        // stretch back to 1.0, then a tiny follow-through overshoot
        RunTween(v => { _scale = v; Invalidate(); }, _scale, 1.0, Motion.Base, Ease.Out, () =>
        {
            if (Motion.Reduced) return;
            RunTween(v => { _scale = v; Invalidate(); }, _scale, 1.014, 70, Ease.Out, () =>
                RunTween(v => { _scale = v; Invalidate(); }, _scale, 1.0, 120, Ease.Out));
        });
    }

    private void RunTween(Action<double> step, double from, double to, int duration, Ease easing, Action? done = null)
    {
        _tween?.Dispose();
        _tween = Motion.Tween(from, to, duration, easing, step, done);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;

        var cx = Width / 2f;
        var cy = Height / 2f;
        g.TranslateTransform(cx, cy);
        g.ScaleTransform((float)_scale, (float)_scale);
        g.TranslateTransform(-cx, -cy);

        var rect = new RectangleF(1, 1, Width - 2f, Height - 2f);
        using var path = Theme.RoundedPath(rect, Radius);

        Color fill;
        if (!Enabled)
            fill = Theme.SurfaceDown;
        else if (_pressed)
            fill = _primary ? Theme.AccentDown : Theme.SurfaceDown;
        else if (_primary)
            fill = Theme.Lerp(Theme.Accent, Theme.AccentHover, _hoverT);
        else
            fill = Theme.Lerp(Theme.SurfaceAlt, Theme.SurfaceHover, _hoverT);

        using (var b = new SolidBrush(fill)) g.FillPath(b, path);

        if (!_primary || !Enabled)
        {
            using var pen = new Pen(Enabled ? Theme.Lerp(Theme.Border, Theme.BorderStrong, _hoverT) : Theme.Border, 1f);
            g.DrawPath(pen, path);
        }

        using (var tb = new SolidBrush(!Enabled ? Theme.Muted : _primary ? Color.White : ForeColor))
        using (var fmt = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
        {
            g.DrawString(Text, Font, tb, rect, fmt);
        }

        if (Focused && ShowFocusCues)
        {
            using var pen = new Pen(Theme.Accent, 2f);
            using var inner = Theme.RoundedPath(new RectangleF(2.5f, 2.5f, Width - 5f, Height - 5f), Math.Max(4, Radius - 2));
            g.DrawPath(pen, inner);
        }

        g.ResetTransform();
    }
}
