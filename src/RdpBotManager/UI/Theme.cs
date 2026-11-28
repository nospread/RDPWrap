using System.Drawing;

namespace RdpBotManager.UI;

/// <summary>Minimal dark theme without external libraries.</summary>
internal static class Theme
{
    public static readonly Color Bg = Color.FromArgb(22, 23, 27);
    public static readonly Color Surface = Color.FromArgb(32, 34, 39);
    public static readonly Color SurfaceAlt = Color.FromArgb(45, 48, 55);
    public static readonly Color SurfaceHover = Color.FromArgb(56, 60, 69);
    public static readonly Color SurfaceDown = Color.FromArgb(38, 41, 47);
    public static readonly Color Border = Color.FromArgb(58, 62, 70);
    public static readonly Color Text = Color.FromArgb(236, 238, 242);
    public static readonly Color Muted = Color.FromArgb(148, 154, 166);
    public static readonly Color Accent = Color.FromArgb(88, 101, 242);
    public static readonly Color AccentHover = Color.FromArgb(104, 116, 246);
    public static readonly Color AccentDown = Color.FromArgb(73, 84, 214);
    public static readonly Color Green = Color.FromArgb(67, 181, 129);
    public static readonly Color Amber = Color.FromArgb(240, 177, 74);
    public static readonly Color Red = Color.FromArgb(237, 95, 95);
    public static readonly Color AvatarBg = Color.FromArgb(52, 58, 110);
    public static readonly Color AvatarFg = Color.FromArgb(196, 203, 255);

    public static readonly Font H1 = new("Segoe UI Semibold", 16f, FontStyle.Regular, GraphicsUnit.Point);
    public static readonly Font H2 = new("Segoe UI Semibold", 10.5f, FontStyle.Regular, GraphicsUnit.Point);
    public static readonly Font Body = new("Segoe UI", 9.25f, FontStyle.Regular, GraphicsUnit.Point);
    public static readonly Font Small = new("Segoe UI", 8.25f, FontStyle.Regular, GraphicsUnit.Point);
    public static readonly Font SmallBold = new("Segoe UI Semibold", 8.25f, FontStyle.Regular, GraphicsUnit.Point);
    public static readonly Font Mono = new("Consolas", 8.25f, FontStyle.Regular, GraphicsUnit.Point);

    public static Button Button(string text, bool primary = false, int width = 110, int height = 34)
    {
        var button = new Button
        {
            Text = text,
            Width = width,
            Height = height,
            AutoSize = false,
            FlatStyle = FlatStyle.Flat,
            BackColor = primary ? Accent : SurfaceAlt,
            ForeColor = primary ? Color.White : Text,
            Font = primary ? SmallBold : Body,
            Cursor = Cursors.Hand,
            TabStop = false,
            UseVisualStyleBackColor = false,
            Margin = new Padding(6, 0, 0, 0)
        };

        button.FlatAppearance.BorderSize = primary ? 0 : 1;
        button.FlatAppearance.BorderColor = Border;
        button.FlatAppearance.MouseOverBackColor = primary ? AccentHover : SurfaceHover;
        button.FlatAppearance.MouseDownBackColor = primary ? AccentDown : SurfaceDown;
        return button;
    }
}
