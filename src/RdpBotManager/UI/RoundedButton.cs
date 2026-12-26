using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace RdpBotManager.UI;

/// <summary>
/// Compact Apple-style push button: rounded 10 px shape, restrained hover tint,
/// subtle press lift (squash) and a keyboard focus ring. Hover and scale use
/// independent interruptible tweens, so retargeting never freezes the other.
/// </summary>
internal sealed class RoundedButton : Control, IButtonControl
{
    private readonly bool _primary;
    private double _hoverT;
    private double _scale = 1;
    private bool _pressed;
    private bool _keyPressed;
    private Tween? _hoverTween;
    private Tween? _scaleTween;

    /// <summary>Corner radius at 100% scale.</summary>
    public int Radius { get; set; } = Theme.ControlRadius;

    public RoundedButton(string text, bool primary)
    {
        _primary = primary;
        Text = text;
        AccessibleRole = AccessibleRole.PushButton;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                 ControlStyles.SupportsTransparentBackColor | ControlStyles.Selectable, true);
        BackColor = Color.Transparent;
        Cursor = Cursors.Hand;
        TabStop = true;
    }

    public DialogResult DialogResult { get; set; } = DialogResult.None;

    public void NotifyDefault(bool value) { /* the primary style already marks the default action */ }

    public void PerformClick()
    {
        if (Enabled && CanSelect) OnClick(EventArgs.Empty);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _hoverTween?.Dispose();
            _scaleTween?.Dispose();
        }
        base.Dispose(disposing);
    }

    protected override void OnClick(EventArgs e)
    {
        base.OnClick(e);
        // Custom controls do not inherit Button's dialog-closing behavior.
        if (!IsDisposed && DialogResult != DialogResult.None && FindForm() is Form form)
            form.DialogResult = DialogResult;
    }

    protected override void OnTextChanged(EventArgs e)
    {
        base.OnTextChanged(e);
        Invalidate();
    }

    protected override void OnFontChanged(EventArgs e)
    {
        base.OnFontChanged(e);
        Invalidate();
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        base.OnMouseEnter(e);
        if (Enabled) RunHover(1);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (_pressed)
        {
            _pressed = false;
            RunRelease();
        }
        if (Enabled) RunHover(0);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left && Enabled)
        {
            if (CanFocus) Focus();
            _pressed = true;
            Invalidate();
            RunPressScale();
        }
        base.OnMouseDown(e);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left && _pressed)
        {
            _pressed = false;
            Invalidate();
            RunRelease();
        }
        base.OnMouseUp(e);
    }

    protected override bool IsInputKey(Keys keyData) =>
        keyData == Keys.Space || base.IsInputKey(keyData);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Space && Enabled && !_keyPressed)
        {
            _keyPressed = true;
            _pressed = true;
            Invalidate();
            RunPressScale();
            e.Handled = true;
            e.SuppressKeyPress = true;
        }
        base.OnKeyDown(e);
    }

    protected override void OnKeyUp(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Space && _keyPressed)
        {
            _keyPressed = false;
            _pressed = false;
            Invalidate();
            RunRelease();
            e.Handled = true;
            e.SuppressKeyPress = true;
            PerformClick();
        }
        base.OnKeyUp(e);
    }

    protected override void OnGotFocus(EventArgs e)
    {
        base.OnGotFocus(e);
        Invalidate();
    }

    protected override void OnLostFocus(EventArgs e)
    {
        if (_keyPressed)
        {
            _keyPressed = false;
            _pressed = false;
            RunRelease();
        }
        base.OnLostFocus(e);
        Invalidate();
    }

    protected override void OnEnabledChanged(EventArgs e)
    {
        base.OnEnabledChanged(e);
        if (!Enabled)
        {
            _pressed = false;
            _keyPressed = false;
            _hoverTween?.Dispose();
            _hoverTween = null;
            _scaleTween?.Dispose();
            _scaleTween = null;
            _hoverT = 0;
            _scale = 1;
            Cursor = Cursors.Default;
        }
        else
        {
            Cursor = Cursors.Hand;
        }
        Invalidate();
    }

    private void RunHover(double target)
    {
        _hoverTween?.Dispose();
        if (Math.Abs(_hoverT - target) < 0.001) return;
        _hoverTween = Motion.Tween(_hoverT, target, Motion.Fast, Ease.Out, v =>
        {
            _hoverT = v;
            Invalidate();
        });
    }

    private void RunPressScale()
    {
        _scaleTween?.Dispose();
        _scaleTween = Motion.Tween(_scale, 0.97, Motion.Fast, Ease.Out, v =>
        {
            _scale = v;
            Invalidate();
        });
    }

    private void RunRelease()
    {
        _scaleTween?.Dispose();
        if (Motion.Reduced || !Enabled)
        {
            _scale = 1;
            Invalidate();
            return;
        }

        // The visual settles with a tiny follow-through after the press.
        _scaleTween = Motion.Tween(_scale, 1.0, Motion.Fast, Ease.Out, v =>
        {
            _scale = v;
            Invalidate();
        }, () =>
        {
            if (IsDisposed || !Enabled) return;
            _scaleTween = Motion.Tween(_scale, 1.012, 70, Ease.Out, v =>
            {
                _scale = v;
                Invalidate();
            }, () =>
            {
                if (IsDisposed || !Enabled) return;
                _scaleTween = Motion.Tween(_scale, 1.0, 100, Ease.Out, v =>
                {
                    _scale = v;
                    Invalidate();
                });
            });
        });
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.AntiAlias;

        var cx = Width / 2f;
        var cy = Height / 2f;
        g.TranslateTransform(cx, cy);
        g.ScaleTransform((float)_scale, (float)_scale);
        g.TranslateTransform(-cx, -cy);

        var border = Math.Max(1f, Ui.S(1f));
        var inset = border / 2f;
        var rect = new RectangleF(inset, inset, Math.Max(1f, Width - border), Math.Max(1f, Height - border));
        var radius = Math.Max(1f, Ui.S(Radius) - inset);
        using var path = Theme.RoundedPath(rect, radius);

        Color fill;
        Color stroke;
        if (!Enabled)
        {
            fill = _primary ? Theme.SurfaceDown : Theme.SurfaceDown;
            stroke = Theme.Border;
        }
        else if (_primary)
        {
            fill = _pressed
                ? Theme.AccentFillDown
                : Theme.Lerp(Theme.AccentFill, Theme.AccentFillHover, _hoverT);
            stroke = Theme.Lerp(Theme.AccentFill, Theme.AccentFillHover, _hoverT);
        }
        else
        {
            fill = _pressed
                ? Theme.SurfaceDown
                : Theme.Lerp(Theme.SurfaceAlt, Theme.SurfaceHover, _hoverT);
            stroke = _pressed
                ? Theme.SurfaceDown
                : Theme.Lerp(Theme.Border, Theme.BorderStrong, _hoverT);
        }

        using (var b = new SolidBrush(fill)) g.FillPath(b, path);
        using (var pen = new Pen(stroke, border)) g.DrawPath(pen, path);

        var padX = Ui.S(10);
        var textRect = new RectangleF(rect.X + padX, rect.Y, Math.Max(1f, rect.Width - padX * 2f), rect.Height);
        using (var tb = new SolidBrush(!Enabled ? Theme.Muted : _primary ? Color.White : ForeColor))
        using (var fmt = new StringFormat
        {
            Alignment = StringAlignment.Center,
            LineAlignment = StringAlignment.Center,
            FormatFlags = StringFormatFlags.NoWrap,
            Trimming = StringTrimming.EllipsisCharacter,
            HotkeyPrefix = HotkeyPrefix.None
        })
        {
            g.DrawString(Text, Font, tb, textRect, fmt);
        }

        if (Focused && ShowFocusCues)
        {
            var ringInset = Math.Max(2f, Ui.S(2.5f));
            var ringRect = new RectangleF(
                ringInset,
                ringInset,
                Math.Max(1f, Width - ringInset * 2f),
                Math.Max(1f, Height - ringInset * 2f));
            using var path2 = Theme.RoundedPath(ringRect, Math.Max(2f, Ui.S(Radius) - ringInset));
            var ringColor = _primary && Enabled ? Color.FromArgb(225, 255, 255, 255) : Theme.Accent;
            using var pen = new Pen(ringColor, Math.Max(1.5f, Ui.S(2)));
            g.DrawPath(pen, path2);
        }

        g.ResetTransform();
    }
}
