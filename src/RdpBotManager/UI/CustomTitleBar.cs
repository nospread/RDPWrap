using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;

namespace RdpBotManager.UI;

internal enum TrafficKind { Close, Minimize, Maximize }

/// <summary>macOS-style traffic light button (red/yellow/green circle with hover glyph).</summary>
internal sealed class TrafficLightButton : Control
{
    private readonly TrafficKind _kind;
    private bool _hover;
    private double _scale = 1;
    private Tween? _tween;

    public bool Maximized { get; set; }

    public TrafficLightButton(TrafficKind kind)
    {
        _kind = kind;
        Size = new Size(16, 16);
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

        const float d = 13f;
        var rect = new RectangleF((Width - d) / 2f, (Height - d) / 2f, d, d);
        var color = _hover ? Theme.Lerp(CircleColor, Color.White, 0.2) : CircleColor;
        using (var b = new SolidBrush(color))
            g.FillEllipse(b, rect);

        if (_hover)
            DrawGlyph(g, rect);

        g.ResetTransform();
    }

    private void DrawGlyph(Graphics g, RectangleF r)
    {
        using var pen = new Pen(Color.FromArgb(160, 0, 0, 0), 1.15f);
        pen.StartCap = LineCap.Round;
        pen.EndCap = LineCap.Round;
        switch (_kind)
        {
            case TrafficKind.Close:
                g.DrawLine(pen, r.Left + 4.6f, r.Top + 4.6f, r.Right - 4.6f, r.Bottom - 4.6f);
                g.DrawLine(pen, r.Right - 4.6f, r.Top + 4.6f, r.Left + 4.6f, r.Bottom - 4.6f);
                break;
            case TrafficKind.Minimize:
                g.DrawLine(pen, r.Left + 4.2f, r.Top + 6.5f, r.Right - 4.2f, r.Top + 6.5f);
                break;
            case TrafficKind.Maximize:
                if (!Maximized)
                {
                    var o = new RectangleF(r.Left + 4f, r.Top + 4f, r.Width - 8f, r.Height - 8f);
                    g.DrawRectangle(pen, o.X, o.Y, o.Width, o.Height);
                }
                else
                {
                    var a = new RectangleF(r.Left + 3.2f, r.Top + 5f, r.Width - 7.4f, r.Height - 7.4f);
                    g.DrawRectangle(pen, a.X, a.Y, a.Width, a.Height);
                    var b = new RectangleF(r.Left + 5.4f, r.Top + 3f, r.Width - 7.4f, r.Height - 7.4f);
                    g.DrawRectangle(pen, b.X, b.Y, b.Width, b.Height);
                }
                break;
        }
    }
}

/// <summary>
/// Custom application header (instead of the standard Windows caption):
/// macOS traffic lights on the left, centered title, optional right content, draggable.
/// </summary>
internal sealed class CustomTitleBar : Panel
{
    private readonly Form _owner;
    private readonly TrafficLightButton _close;
    private readonly TrafficLightButton? _min;
    private readonly TrafficLightButton? _max;
    private readonly Label _title;
    private Control? _rightContent;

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

        _title = new Label
        {
            Text = title,
            Font = Theme.SmallBold,
            ForeColor = Theme.Muted,
            BackColor = Color.Transparent,
            TextAlign = ContentAlignment.MiddleCenter,
            AutoEllipsis = true
        };
        Controls.Add(_title);

        Height = 46;
        Dock = DockStyle.Top;

        _close = new TrafficLightButton(TrafficKind.Close) { Location = new Point(16, 15) };
        _close.Click += (_, _) => _owner.Close();
        Controls.Add(_close);

        if (ShowMinimize)
        {
            _min = new TrafficLightButton(TrafficKind.Minimize) { Location = new Point(16 + 8 + 16, 15) };
            _min.Click += (_, _) => _owner.WindowState = FormWindowState.Minimized;
            Controls.Add(_min);
        }

        if (ShowMaximize)
        {
            _max = new TrafficLightButton(TrafficKind.Maximize) { Location = new Point(16 + 2 * (8 + 16), 15) };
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
        }
        LayoutBar();
    }

    public void RefreshMaxState()
    {
        if (_max != null) _max.Maximized = _owner.WindowState == FormWindowState.Maximized;
    }

    private void OnBarMouseDown(object? sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left) return;
        if (_owner.WindowState == FormWindowState.Maximized) return;
        ReleaseCapture();
        SendMessage(_owner.Handle, WM_NCLBUTTONDOWN, (IntPtr)HTCAPTION, IntPtr.Zero);
    }

    private void OnBarDoubleClick(object? sender, EventArgs e)
    {
        _owner.WindowState = _owner.WindowState == FormWindowState.Maximized
            ? FormWindowState.Normal
            : FormWindowState.Maximized;
    }

    private void LayoutBar()
    {
        if (_title is null) return;
        _title.SetBounds(90, 0, Math.Max(60, Width - 180), Height);
        if (_rightContent != null)
            _rightContent.Location = new Point(Width - _rightContent.Width - 16, (Height - _rightContent.Height) / 2);
    }

    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);
        LayoutBar();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        using var pen = new Pen(Theme.Border, 1f);
        e.Graphics.DrawLine(pen, 0, Height - 1, Width, Height - 1);
    }

    private const int WM_NCLBUTTONDOWN = 0xA1;
    private const int HTCAPTION = 0x2;

    [DllImport("user32.dll")]
    private static extern bool ReleaseCapture();

    [DllImport("user32.dll")]
    private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);
}
