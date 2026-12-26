using System.Drawing;
using System.Drawing.Drawing2D;

namespace RdpBotManager.UI;

internal enum TrafficKind { Close, Minimize, Maximize }

/// <summary>macOS-style traffic light button (red/yellow/green circle with hover glyph).</summary>
internal sealed class TrafficLightButton : Control
{
    private readonly TrafficKind _kind;
    private bool _hover;
    private bool _maximized;
    private double _scale = 1;
    private Tween? _tween;

    public bool Maximized
    {
        get => _maximized;
        set
        {
            if (_maximized == value) return;
            _maximized = value;
            Invalidate();
        }
    }

    public TrafficLightButton(TrafficKind kind)
    {
        _kind = kind;
        AccessibleRole = AccessibleRole.PushButton;
        AccessibleName = kind switch
        {
            TrafficKind.Close => "Close",
            TrafficKind.Minimize => "Minimize",
            _ => "Maximize"
        };
        Size = Ui.Size(24, 40);
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                 ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Color.Transparent;
        Cursor = Cursors.Hand;
        TabStop = false;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _tween?.Dispose();
        base.Dispose(disposing);
    }

    private Color CircleColor => _kind switch
    {
        TrafficKind.Close => Theme.TrafficRed,
        TrafficKind.Minimize => Theme.TrafficYellow,
        _ => Theme.TrafficGreen
    };

    protected override void OnMouseEnter(EventArgs e)
    {
        base.OnMouseEnter(e);
        _hover = true;
        ScaleTo(1.14);
        Invalidate();
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _hover = false;
        ScaleTo(1);
        Invalidate();
    }

    private void ScaleTo(double target)
    {
        if (Motion.Reduced) { _scale = target; Invalidate(); return; }
        _tween?.Dispose();
        _tween = Motion.Tween(_scale, target, Motion.Fast, Ease.Out, v => { _scale = v; Invalidate(); });
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        var cx = Width / 2f;
        var cy = Height / 2f;
        g.TranslateTransform(cx, cy);
        g.ScaleTransform((float)_scale, (float)_scale);
        g.TranslateTransform(-cx, -cy);

        var d = Math.Min(Ui.S(12f), Math.Min(Width, Height) - 2f);
        var rect = new RectangleF(cx - d / 2f, cy - d / 2f, d, d);
        var color = _hover ? Theme.Lerp(CircleColor, Color.White, 0.2) : CircleColor;
        using (var b = new SolidBrush(color))
            g.FillEllipse(b, rect);

        if (_hover)
            DrawGlyph(g, rect);

        g.ResetTransform();
    }

    private void DrawGlyph(Graphics g, RectangleF r)
    {
        var d = r.Width;
        using var pen = new Pen(Color.FromArgb(160, 0, 0, 0), Math.Max(1f, d * 0.088f));
        pen.StartCap = LineCap.Round;
        pen.EndCap = LineCap.Round;
        switch (_kind)
        {
            case TrafficKind.Close:
                g.DrawLine(pen, r.Left + d * 0.31f, r.Top + d * 0.31f, r.Right - d * 0.31f, r.Bottom - d * 0.31f);
                g.DrawLine(pen, r.Right - d * 0.31f, r.Top + d * 0.31f, r.Left + d * 0.31f, r.Bottom - d * 0.31f);
                break;
            case TrafficKind.Minimize:
                g.DrawLine(pen, r.Left + d * 0.31f, r.Top + d * 0.5f, r.Right - d * 0.31f, r.Top + d * 0.5f);
                break;
            case TrafficKind.Maximize:
                if (!_maximized)
                {
                    var o = new RectangleF(r.Left + d * 0.30f, r.Top + d * 0.30f, d * 0.40f, d * 0.40f);
                    g.DrawRectangle(pen, o.X, o.Y, o.Width, o.Height);
                }
                else
                {
                    var a = new RectangleF(r.Left + d * 0.25f, r.Top + d * 0.38f, d * 0.43f, d * 0.43f);
                    g.DrawRectangle(pen, a.X, a.Y, a.Width, a.Height);
                    var b = new RectangleF(r.Left + d * 0.42f, r.Top + d * 0.23f, d * 0.43f, d * 0.43f);
                    g.DrawRectangle(pen, b.X, b.Y, b.Width, b.Height);
                }
                break;
        }
    }
}

/// <summary>
/// Custom application header (instead of the standard Windows caption):
/// macOS traffic lights on the left, centered title, optional right content, draggable.
/// Drag and double-click handlers are attached to every non-interactive child so the
/// whole header works as a caption, not just the exposed strip around the controls.
/// </summary>
internal sealed class CustomTitleBar : Panel
{
    private readonly Form _owner;
    private readonly TrafficLightButton _close;
    private readonly TrafficLightButton? _min;
    private readonly TrafficLightButton? _max;
    private readonly Label _title;
    private Control? _rightContent;

    private const int TitleLeft = 86;

    public bool ShowMinimize { get; }
    public bool ShowMaximize { get; }

    public CustomTitleBar(Form owner, string title, bool showMinimize = true, bool showMaximize = true)
    {
        _owner = owner;
        ShowMinimize = showMinimize;
        ShowMaximize = showMaximize;

        BackColor = Theme.Header;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);

        Height = Ui.S(40);
        Dock = DockStyle.Top;

        _title = new Label
        {
            Text = title,
            Font = Theme.BodyStrong,
            ForeColor = Theme.Muted,
            BackColor = Color.Transparent,
            TextAlign = ContentAlignment.MiddleCenter,
            AutoEllipsis = true,
            UseMnemonic = false
        };
        Controls.Add(_title);
        AttachDrag(_title);

        var buttonSize = Ui.Size(24, 40);
        var lightStep = Ui.S(20);
        var lightStart = Ui.S(14);

        _close = new TrafficLightButton(TrafficKind.Close)
        {
            Location = new Point(lightStart, 0),
            Size = buttonSize
        };
        _close.Click += (_, _) => _owner.Close();
        Controls.Add(_close);

        if (ShowMinimize)
        {
            _min = new TrafficLightButton(TrafficKind.Minimize)
            {
                Location = new Point(lightStart + lightStep, 0),
                Size = buttonSize
            };
            _min.Click += (_, _) => _owner.WindowState = FormWindowState.Minimized;
            Controls.Add(_min);
        }

        if (ShowMaximize)
        {
            _max = new TrafficLightButton(TrafficKind.Maximize)
            {
                Location = new Point(lightStart + lightStep * 2, 0),
                Size = buttonSize
            };
            _max.Click += (_, _) =>
                _owner.WindowState = _owner.WindowState == FormWindowState.Maximized
                    ? FormWindowState.Normal
                    : FormWindowState.Maximized;
            Controls.Add(_max);
        }

        MouseDown += OnBarMouseDown;
        DoubleClick += OnBarDoubleClick;
    }

    public void SetRightContent(Control control)
    {
        _rightContent = control;
        if (control != null)
        {
            control.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            Controls.Add(control);
            control.BringToFront();
            AttachDrag(control);
        }
        LayoutBar();
    }

    public void RefreshMaxState()
    {
        if (_max != null) _max.Maximized = _owner.WindowState == FormWindowState.Maximized;
    }

    /// <summary>Attach caption drag/double-click to a control and all of its non-interactive descendants.</summary>
    private void AttachDrag(Control control)
    {
        if (control is RoundedButton or ButtonBase or TrafficLightButton) return;
        control.MouseDown += OnBarMouseDown;
        control.DoubleClick += OnBarDoubleClick;
        foreach (Control child in control.Controls) AttachDrag(child);
    }

    private void OnBarMouseDown(object? sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left) return;

        if (_owner.WindowState == FormWindowState.Maximized)
        {
            // Restore and keep the cursor on the same relative spot of the title bar.
            var cursor = Cursor.Position;
            var old = _owner.Bounds;
            var ratio = old.Width > 0 ? (cursor.X - old.Left) / (double)old.Width : 0.5;
            ratio = Math.Clamp(ratio, 0.05, 0.95);

            _owner.WindowState = FormWindowState.Normal;
            var newWidth = _owner.Width;
            var target = new Point(
                cursor.X - (int)Math.Round(newWidth * ratio),
                cursor.Y - Ui.S(20));
            var area = Screen.FromPoint(cursor).WorkingArea;
            target.X = Math.Clamp(target.X, area.Left, Math.Max(area.Left, area.Right - newWidth));
            target.Y = Math.Clamp(target.Y, area.Top, Math.Max(area.Top, area.Bottom - _owner.Height));
            _owner.Location = target;
        }

        ReleaseCapture();
        SendMessage(_owner.Handle, WM_NCLBUTTONDOWN, (IntPtr)HTCAPTION, IntPtr.Zero);
    }

    private void OnBarDoubleClick(object? sender, EventArgs e)
    {
        if (!ShowMaximize) return;
        _owner.WindowState = _owner.WindowState == FormWindowState.Maximized
            ? FormWindowState.Normal
            : FormWindowState.Maximized;
    }

    private void LayoutBar()
    {
        if (_title is null) return;
        var left = Ui.S(TitleLeft);
        _title.SetBounds(left, 0, Math.Max(Ui.S(60), Width - left * 2), Height);
        if (_rightContent != null)
            _rightContent.Location = new Point(
                Width - _rightContent.Width - Ui.S(14),
                (Height - _rightContent.Height) / 2);
    }

    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);
        LayoutBar();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var penWidth = Math.Max(1f, Ui.S(1f));
        using var pen = new Pen(Theme.Border, penWidth);
        var y = Height - penWidth / 2f;
        e.Graphics.DrawLine(pen, 0, y, Width, y);
    }

    private const int WM_NCLBUTTONDOWN = 0xA1;
    private const int HTCAPTION = 0x2;

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern bool ReleaseCapture();

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);
}
