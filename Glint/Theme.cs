namespace Glint;

static class Theme
{
    public static readonly Color Accent = Color.FromArgb(88, 101, 242);  // Discord blurple #5865F2
    public static readonly Color Danger = Color.FromArgb(237, 66, 69);   // Discord red #ED4245
    public static readonly Color Panel = Color.Black;                    // OLED black
    public static readonly Color PanelEdge = Color.FromArgb(46, 47, 54);
    public static readonly Color HoverFill = Color.FromArgb(32, 33, 38);
    public static readonly Color Separator = Color.FromArgb(38, 39, 45);
    public static readonly Color Icon = Color.FromArgb(222, 224, 228);
    public static readonly Color Muted = Color.FromArgb(148, 155, 164);
    public static readonly Color Dim = Color.FromArgb(115, 0, 0, 0);

    public static Color Fade(Color c, float alpha) => Color.FromArgb((int)Math.Clamp(c.A * alpha, 0, 255), c);

    public static Color Mix(Color a, Color b, float t) => Color.FromArgb(
        (int)(a.A + (b.A - a.A) * t), (int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));
}
