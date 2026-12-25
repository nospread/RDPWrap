using System.Drawing;
using System.Drawing.Drawing2D;

namespace RdpBotManager.UI;

/// <summary>
/// Rounded surface container: fill, optional 1px border and a soft bottom shadow (depth).
/// The fill is painted in OnPaintBackground so transparent children blend in correctly.
/// </summary>
internal class RoundedPanel : Panel
{
    public int Radius { get; set; } = 12;
    public int BorderThickness { get; set; } = 1;
    public Color BorderColor { get; set; } = Theme.Border;
    public int ShadowDepth { get; set; }
    public Color? HoverColor { get; set; }
    public double HoverAmount { get; set; }

    public RoundedPanel()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
    }

    private Color EffectiveFill => HoverColor is null
        ? BackColor
        : Theme.Lerp(BackColor, HoverColor.Value, HoverAmount);

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using var bg = new SolidBrush(Parent?.BackColor ?? Theme.Bg);
        g.FillRectangle(bg, 0, 0, Width, Height);
        using var path = Theme.RoundedPath(new RectangleF(0, 0, Width, Height - ShadowDepth), Radius);
        using var fill = new SolidBrush(EffectiveFill);
        g.FillPath(fill, path);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var rect = new RectangleF(0, 0, Width, Height - ShadowDepth);

        if (ShadowDepth > 0)
        {
            for (var i = 0; i < ShadowDepth; i++)
            {
                var alpha = (int)(14 * (1 - (double)i / ShadowDepth));
                if (alpha <= 0) continue;
                using var sb = new SolidBrush(Color.FromArgb(alpha, 0, 0, 0));
                var r = new RectangleF(2f, rect.Bottom + i, Math.Max(1f, rect.Width - 4f), Math.Max(1f, ShadowDepth - i));
                using var sp = Theme.RoundedPath(r, Radius);
                g.FillPath(sb, sp);
            }
        }

        if (BorderThickness > 0)
        {
            using var path = Theme.RoundedPath(rect, Radius);
            using var pen = new Pen(BorderColor, BorderThickness);
            g.DrawPath(pen, path);
        }
    }
}
