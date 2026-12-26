using System.Drawing;
using System.Drawing.Drawing2D;

namespace RdpBotManager.UI;

/// <summary>
/// Rounded surface container: fill, optional 1px border and a soft shadow.
/// The shadow reserves <see cref="ShadowDepth"/> pixels at the bottom of the
/// control and is built from stacked translucent rounded layers, producing a
/// smooth falloff without external libraries or layered windows.
/// </summary>
internal class RoundedPanel : Panel
{
    public int Radius { get; set; } = Theme.CardRadius;
    public int BorderThickness { get; set; } = 1;
    public Color BorderColor { get; set; } = Theme.Border;
    public Color? HoverBorderColor { get; set; }
    public int ShadowDepth { get; set; }
    public Color? HoverColor { get; set; }
    public double HoverAmount { get; set; }

    public RoundedPanel()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
    }

    /// <summary>Height of the painted card surface (total height minus reserved shadow).</summary>
    protected float SurfaceHeight => Math.Max(1f, Height - ShadowPixels);

    private int ShadowPixels =>
        ShadowDepth > 0 ? Math.Min(Ui.S(ShadowDepth), Math.Max(0, Height - 1)) : 0;

    protected Color EffectiveFill => HoverColor is null
        ? BackColor
        : Theme.Lerp(BackColor, HoverColor.Value, HoverAmount);

    protected Color EffectiveBorder => HoverBorderColor is null
        ? BorderColor
        : Theme.Lerp(BorderColor, HoverBorderColor.Value, HoverAmount);

    /// <summary>Docked children stay inside the visible card surface, above the shadow.</summary>
    public override Rectangle DisplayRectangle
    {
        get
        {
            var r = base.DisplayRectangle;
            var depth = ShadowPixels;
            if (depth > 0) r.Height = Math.Max(1, r.Height - depth);
            return r;
        }
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        using (var bg = new SolidBrush(Parent?.BackColor ?? Theme.Bg))
            g.FillRectangle(bg, ClientRectangle);

        var depth = ShadowPixels;
        var surfaceHeight = SurfaceHeight;
        var radius = Ui.S(Radius);

        if (depth > 0)
        {
            // Stacked layers: each layer is the card outline shifted down by k px.
            // Only the strip below the surface stays visible, so the alpha fades
            // naturally toward the bottom edge.
            var alpha = depth >= 8 ? 11 : 14;
            using var shadow = new SolidBrush(Color.FromArgb(alpha, 0, 0, 0));
            for (var k = depth; k >= 1; k--)
            {
                var layer = new RectangleF(0, k, Width, surfaceHeight);
                using var layerPath = Theme.RoundedPath(layer, radius);
                g.FillPath(shadow, layerPath);
            }
        }

        using var surface = Theme.RoundedPath(new RectangleF(0, 0, Width, surfaceHeight), radius);
        using var fill = new SolidBrush(EffectiveFill);
        g.FillPath(fill, surface);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        if (BorderThickness > 0)
        {
            var border = Math.Max(1f, Ui.S(BorderThickness));
            var rect = new RectangleF(
                border / 2f,
                border / 2f,
                Math.Max(1f, Width - border),
                Math.Max(1f, SurfaceHeight - border));
            using var path = Theme.RoundedPath(rect, Math.Max(1f, Ui.S(Radius) - border / 2f));
            using var pen = new Pen(EffectiveBorder, border);
            g.DrawPath(pen, path);
        }
    }
}
