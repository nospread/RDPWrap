using System.Drawing;
using System.Drawing.Drawing2D;

namespace RdpBotManager.UI;

/// <summary>
/// Apple-style dark theme (iOS / macOS colors) with rounded corners everywhere.
/// No external libraries.
/// </summary>
internal static class Theme
{
    public const int WindowRadius = 12;

    // ---- Surfaces (iOS dark) ----
    public static readonly Color Bg = Rgb(0x1C, 0x1C, 0x1E);            // window background
    public static readonly Color Header = Rgb(0x21, 0x21, 0x24);        // custom title bar
    public static readonly Color Surface = Rgb(0x2C, 0x2C, 0x2E);       // cards
    public static readonly Color SurfaceAlt = Rgb(0x38, 0x38, 0x3C);    // buttons / fields
    public static readonly Color SurfaceHover = Rgb(0x40, 0x40, 0x44);
    public static readonly Color SurfaceDown = Rgb(0x26, 0x26, 0x29);
    public static readonly Color Border = Rgb(0x3A, 0x3A, 0x3C);
    public static readonly Color BorderStrong = Rgb(0x4A, 0x4A, 0x4E);

    // ---- Text ----
    public static readonly Color Text = Rgb(0xF2, 0xF2, 0xF7);
    public static readonly Color Muted = Rgb(0x9C, 0x9C, 0xA2);

    // ---- Accents (iOS) ----
    public static readonly Color Accent = Rgb(0x0A, 0x84, 0xFF);
    public static readonly Color AccentHover = Rgb(0x40, 0x9D, 0xFF);
    public static readonly Color AccentDown = Rgb(0x00, 0x66, 0xE8);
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

    // ---- Typography (prefer Segoe UI Variable on Win11, fall back to Segoe UI) ----
    public static readonly Font H1 = PickFont(17f, FontStyle.Regular, "Segoe UI Variable Display", "Segoe UI Semibold", "Segoe UI");
    public static readonly Font H2 = PickFont(10.5f, FontStyle.Regular, "Segoe UI Variable Text", "Segoe UI Semibold", "Segoe UI");
    public static readonly Font Body = PickFont(9.25f, FontStyle.Regular, "Segoe UI Variable Text", "Segoe UI", "Segoe UI");
    public static readonly Font Small = PickFont(8.5f, FontStyle.Regular, "Segoe UI Variable Text", "Segoe UI", "Segoe UI");
    public static readonly Font SmallBold = PickFont(8.5f, FontStyle.Regular, "Segoe UI Variable Text", "Segoe UI Semibold", "Segoe UI");
    public static readonly Font Mono = PickFont(8.5f, FontStyle.Regular, "Cascadia Mono", "Consolas");
    public static readonly Font AvatarFont = PickFont(15f, FontStyle.Bold, "Segoe UI Variable Text", "Segoe UI Semibold", "Segoe UI");

    private static Color Rgb(int r, int g, int b) => Color.FromArgb(r, g, b);

    private static bool FamilyExists(string name)
    {
        foreach (var f in FontFamily.Families)
        {
            if (f.Name.Equals(name, StringComparison.OrdinalIgnoreCase)) return true;
        }
        return false;
    }

    private static Font PickFont(float size, FontStyle style, params string[] families)
    {
        foreach (var name in families)
        {
            if (FamilyExists(name)) return new Font(name, size, style, GraphicsUnit.Point);
        }
        return new Font(FontFamily.GenericSansSerif, size, style, GraphicsUnit.Point);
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

    public static RoundedButton Button(string text, bool primary = false, int width = 110, int height = 34)
    {
        return new RoundedButton(text, primary)
        {
            Width = width,
            Height = height,
            Font = primary ? SmallBold : Body,
            Margin = new Padding(6, 0, 0, 0)
        };
    }
}
