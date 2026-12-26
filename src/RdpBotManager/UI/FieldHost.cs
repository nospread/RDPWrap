using System.Drawing;

namespace RdpBotManager.UI;

/// <summary>
/// Rounded 32 px text-field host with animated hover fill and focus ring.
/// Inner controls keep their natural height and are vertically centered, so
/// text baselines sit in the middle of the rounded box at 100% scale.
/// </summary>
internal sealed class FieldHost : RoundedPanel
{
    private double _hoverT;
    private double _focusT;
    private Tween? _hoverTween;
    private Tween? _focusTween;

    public Control Inner { get; }

    public FieldHost(Control inner, int width = 300, int height = 32)
    {
        Inner = inner;
        Radius = Theme.ControlRadius;
        BorderThickness = 0; // custom chrome handles hover/focus border
        ShadowDepth = 0;
        BackColor = Theme.FieldFill(0);
        Width = Ui.S(width);
        Height = Ui.S(height);
        Padding = Ui.Pad(10, 0, 8, 0);

        inner.Dock = DockStyle.None;
        inner.BackColor = Theme.FieldFill(0);
        inner.ForeColor = Theme.Text;
        inner.Font = Theme.Body;
        switch (inner)
        {
            case TextBoxBase textBox:
                textBox.BorderStyle = BorderStyle.None;
                textBox.AutoSize = true;
                break;
            case UpDownBase upDown:
                upDown.BorderStyle = BorderStyle.None;
                upDown.AutoSize = true;
                break;
            case ComboBox comboBox:
                comboBox.FlatStyle = FlatStyle.Flat;
                comboBox.AutoSize = false;
                break;
        }
        inner.Margin = new Padding(0);
        inner.Resize += (_, _) => RoundInner();

        MouseEnter += (_, _) => { if (Enabled) RunHover(1); };
        MouseLeave += (_, _) => { if (Enabled && !ContainsCursor()) RunHover(0); };
        MouseDown += (_, _) => { if (Enabled && Inner.CanFocus) Inner.Focus(); };
        inner.MouseEnter += (_, _) => { if (Enabled) RunHover(1); };
        inner.MouseLeave += (_, _) => { if (Enabled && !ContainsCursor()) RunHover(0); };
        inner.GotFocus += (_, _) => { if (Enabled) RunFocus(1); };
        inner.LostFocus += (_, _) => RunFocus(0);

        Controls.Add(inner);
        RoundInner();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _hoverTween?.Dispose();
            _focusTween?.Dispose();
        }
        base.Dispose(disposing);
    }

    private bool ContainsCursor() => ClientRectangle.Contains(PointToClient(Cursor.Position));

    private void RunHover(double target)
    {
        _hoverTween?.Dispose();
        if (Motion.Reduced)
        {
            ApplyHover(target);
            return;
        }
        _hoverTween = Motion.Tween(_hoverT, target, Motion.Fast, Ease.Out, ApplyHover);
    }

    private void ApplyHover(double v)
    {
        _hoverT = v;
        var fill = Theme.FieldFill(v);
        BackColor = fill;
        if (Inner.BackColor != fill) Inner.BackColor = fill;
        Invalidate();
    }

    private void RunFocus(double target)
    {
        _focusTween?.Dispose();
        _focusTween = Motion.Tween(_focusT, target, Motion.Fast, Ease.Out, v =>
        {
            _focusT = v;
            Invalidate();
        });
    }

    protected override void OnLayout(LayoutEventArgs levent)
    {
        base.OnLayout(levent);
        var area = DisplayRectangle;
        var natural = Inner switch
        {
            TextBoxBase textBox => textBox.PreferredHeight,
            UpDownBase upDown => upDown.PreferredHeight,
            ComboBox comboBox => comboBox.PreferredHeight,
            _ => Inner.Height
        };
        var height = Math.Min(area.Height, Math.Max(1, natural));
        var target = new Rectangle(area.X, area.Y + (area.Height - height) / 2, area.Width, height);
        if (Inner.Bounds != target) Inner.Bounds = target;
        RoundInner();
    }

    /// <summary>Clip the inner field to a rounded shape so corners stay round.</summary>
    private void RoundInner()
    {
        if (Inner.Width <= 0 || Inner.Height <= 0) return;
        var old = Inner.Region;
        Inner.Region = Theme.RoundedRegion(
            new Rectangle(0, 0, Inner.Width, Inner.Height),
            Math.Max(1, Ui.S(Radius - 1)));
        old?.Dispose();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        Theme.DrawFieldChrome(
            e.Graphics,
            new RectangleF(0, 0, Width, Height),
            Ui.S(Radius),
            _hoverT,
            _focusT);
    }
}
