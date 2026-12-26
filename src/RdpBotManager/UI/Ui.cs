namespace RdpBotManager.UI;

/// <summary>
/// Single layout unit. The interface is always rendered at 100% (1 logical unit = 1 pixel):
/// no automatic DPI scaling is applied, so metrics stay identical on every display.
/// The helpers below are kept so layout code reads in logical units.
/// </summary>
internal static class Ui
{
    public const float Scale = 1f;

    public static int S(int value) => value;

    public static float S(float value) => value;

    public static Size Size(int width, int height) => new(S(width), S(height));

    public static Point Point(int x, int y) => new(S(x), S(y));

    public static Padding Pad(int left, int top, int right, int bottom) =>
        new(S(left), S(top), S(right), S(bottom));

    public static Rectangle Rect(int x, int y, int width, int height) =>
        new(S(x), S(y), S(width), S(height));

    public static RectangleF RectF(float x, float y, float width, float height) =>
        new(S(x), S(y), S(width), S(height));
}
