using System.Drawing;
using System.Drawing.Drawing2D;

namespace RdpBotManager.UI;

/// <summary>
/// Apple-inspired dark theme (macOS semantic surfaces, restrained accent, soft depth).
/// Tokens follow the apple-design-skill reference: 10/14/pill radii, 4/8/12/16 spacing,
/// one accent used for focus rings and the single prominent action per group.
/// </summary>
internal static class Theme
{
    public const int WindowRadius = 14;
    public const int CardRadius = 14;
    public const int ControlRadius = 10;

    // ---- Surfaces (macOS dark, semantic system grays) ----
    public static readonly Color Bg = Rgb(0x1C, 0x1C, 0x1E);            // window background
    public static readonly Color Header = Rgb(0x20, 0x20, 0x22);        // custom title bar
    public static readonly Color Surface = Rgb(0x2C, 0x2C, 0x2E);       // cards
    public static readonly Color SurfaceAlt = Rgb(0x38, 0x38, 0x3A);    // fields / secondary buttons
    public static readonly Color SurfaceHover = Rgb(0x48, 0x48, 0x4A);
    public static readonly Color SurfaceDown = Rgb(0x2A, 0x2A, 0x2D);
    public static readonly Color RowHover = Rgb(0x34, 0x34, 0x37);
    public static readonly Color Border = Rgb(0x3A, 0x3A, 0x3C);
    public static readonly Color BorderStrong = Rgb(0x5A, 0x5A, 0x5E);
    public static readonly Color Separator = Rgb(0x3A, 0x3A, 0x3C);
    public static readonly Color FieldBorder = Rgb(0x48, 0x48, 0x4A);

    // ---- Text ----
    public static readonly Color Text = Rgb(0xF2, 0xF2, 0xF7);
    public static readonly Color Muted = Rgb(0xA1, 0xA1, 0xA8);

    // ---- Accents ----
    /// <summary>Focus rings and accents; not used as a fill behind small white text.</summary>
    public static readonly Color Accent = Rgb(0x0A, 0x84, 0xFF);
    /// <summary>Prominent button fill; white text reaches at least 4.5:1.</summary>
    public static readonly Color AccentFill = Rgb(0x09, 0x74, 0xDF);
    public static readonly Color AccentFillHover = Rgb(0x1B, 0x84, 0xEC);
    public static readonly Color AccentFillDown = Rgb(0x07, 0x62, 0xBE);
    public static readonly Color Green = Rgb(0x30, 0xD1, 0x58);
    public static readonly Color Amber = Rgb(0xFF, 0xD6, 0x0A);
    public static readonly Color Red = Rgb(0xFF, 0x45, 0x3A);

    // ---- macOS traffic lights ----
    public static readonly Color TrafficRed = Rgb(0xFF, 0x5F, 0x57);
    public static readonly Color TrafficYellow = Rgb(0xFE, 0xBC, 0x2E);
    public static readonly Color TrafficGreen = Rgb(0x28, 0xC8, 0x40);

    // ---- Misc ----
    public static readonly Color AvatarBg = Rgb(0x5E, 0x5C, 0xE6);
    public static readonly Color AvatarFg = Rgb(0xEA, 0xE9, 0xFF);
    public static readonly Color TrackOff = Rgb(0x39, 0x39, 0x3D);
    public static readonly Color Knob = Rgb(0xFF, 0xFF, 0xFF);

    // ---- Typography (Segoe UI Variable on Win11, Segoe UI fallback) ----
    // Sizes are chosen in whole pixels at 100%: 20 / 15 / 13 / 12 / 11 px.
    public static readonly Font H1 = PickFont(15f, FontStyle.Regular, "Segoe UI Semibold", "Segoe UI");
    public static readonly Font H2 = PickFont(11.25f, FontStyle.Regular, "Segoe UI Semibold", "Segoe UI");
    public static readonly Font Body = PickFont(9.75f, FontStyle.Regular, "Segoe UI Variable Text", "Segoe UI");
    public static readonly Font BodyStrong = PickFont(9.75f, FontStyle.Regular, "Segoe UI Semibold", "Segoe UI");
    public static readonly Font ButtonFont = BodyStrong;
    public static readonly Font Small = PickFont(9f, FontStyle.Regular, "Segoe UI Variable Text", "Segoe UI");
    public static readonly Font SmallBold = PickFont(9f, FontStyle.Regular, "Segoe UI Semibold", "Segoe UI");
    public static readonly Font Mono = PickFont(8.25f, FontStyle.Regular, "Cascadia Mono", "Consolas");
    public static readonly Font AvatarFont = PickFont(11.25f, FontStyle.Regular, "Segoe UI Semibold", "Segoe UI");

    /// <summary>Compact desktop control height (macOS push button / field).</summary>
    public const int ControlHeight = 32;

    private static Color Rgb(int r, int g, int b) => Color.FromArgb(r, g, b);

    private static bool FamilyExists(string name)
    {
        foreach (var f in FontFamily.Families)
        {
            if (f.Name.Equals(name, StringComparison.OrdinalIgnoreCase)) return true;
        }
        return false;
    }

    private static Font PickFont(float points, FontStyle style, params string[] families)
    {
        // Point sizes are converted to pixels. The UI is fixed at 100%, so text and
        // custom-painted controls always share the same pixel metrics.
        var pixelSize = points * 96f / 72f * Ui.Scale;
        foreach (var name in families)
        {
            if (FamilyExists(name)) return new Font(name, pixelSize, style, GraphicsUnit.Pixel);
        }
        return new Font(FontFamily.GenericSansSerif, pixelSize, style, GraphicsUnit.Pixel);
    }

    /// <summary>Rounded rectangle path; radius is clamped to the smaller dimension.</summary>
    public static GraphicsPath RoundedPath(RectangleF rect, float radius)
    {
        var path = new GraphicsPath();
        if (radius <= 0f)
        {
            path.AddRectangle(rect);
            return path;
        }
        var r = Math.Min(radius, Math.Min(rect.Width, rect.Height) / 2f);
        var d = r * 2f;
        path.AddArc(rect.X, rect.Y, d, d, 180, 90);
        path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
        path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
        path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    public static Region RoundedRegion(Rectangle r, int radius)
    {
        using var path = RoundedPath(r, radius);
        return new Region(path);
    }

    /// <summary>Linear color interpolation, t in [0,1].</summary>
    public static Color Lerp(Color a, Color b, double t)
    {
        t = Math.Clamp(t, 0, 1);
        return Color.FromArgb(
            (int)Math.Round(a.A + (b.A - a.A) * t),
            (int)Math.Round(a.R + (b.R - a.R) * t),
            (int)Math.Round(a.G + (b.G - a.G) * t),
            (int)Math.Round(a.B + (b.B - a.B) * t));
    }

    public static Color WithAlpha(Color color, int alpha) =>
        Color.FromArgb(Math.Clamp(alpha, 0, 255), color.R, color.G, color.B);

    /// <summary>Fill of text fields and steppers for the current hover amount.</summary>
    public static Color FieldFill(double hover) => Lerp(SurfaceAlt, SurfaceHover, hover * 0.42);

    /// <summary>
    /// Hover/focus border overlay for fields. The focus color fades in over 150 ms,
    /// and the ring grows from a hairline to a crisp 1.5 px accent stroke.
    /// </summary>
    public static void DrawFieldChrome(Graphics g, RectangleF bounds, float radius, double hover, double focus)
    {
        if (bounds.Width < 2f || bounds.Height < 2f) return;
        hover = Math.Clamp(hover, 0, 1);
        focus = Math.Clamp(focus, 0, 1);

        var color = Lerp(FieldBorder, BorderStrong, hover * 0.85);
        color = Lerp(color, Accent, focus);
        var width = 1f + 0.5f * (float)focus;
        var inset = width / 2f;

        var rect = new RectangleF(
            bounds.X + inset,
            bounds.Y + inset,
            Math.Max(1f, bounds.Width - width),
            Math.Max(1f, bounds.Height - width));
        using var path = RoundedPath(rect, Math.Max(1f, radius - inset));
        using var pen = new Pen(color, width);
        g.DrawPath(pen, path);

        if (focus > 0.02)
        {
            // Soft outer halo, clipped by the control bounds.
            var haloInset = 0.5f;
            var haloRect = new RectangleF(
                bounds.X + haloInset,
                bounds.Y + haloInset,
                Math.Max(1f, bounds.Width - 1f),
                Math.Max(1f, bounds.Height - 1f));
            using var haloPath = RoundedPath(haloRect, Math.Max(1f, radius - haloInset));
            using var halo = new Pen(WithAlpha(Accent, (int)Math.Round(70 * focus)), 2.4f);
            g.DrawPath(halo, haloPath);
        }
    }

    public static RoundedButton Button(string text, bool primary = false, int width = 96, int height = ControlHeight)
    {
        return new RoundedButton(text, primary)
        {
            Width = Ui.S(width),
            Height = Ui.S(height),
            Font = ButtonFont,
            Margin = Padding.Empty
        };
    }
}
