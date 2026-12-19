using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;

namespace Glint;

// Toolbar icons. Each has its own hover, press, hold and click animation, all driven by the button's Fx.
static class Icons
{
    // One frame of one icon. U is the size unit (1 at 100% scaling); H/P are the hover/press tweens (0..1);
    // Hold is seconds held past the threshold (0 when not held); Click is 0..1 through a click, or -1.
    readonly record struct Ctx(Graphics G, RectangleF Box, float U, float H, float P, float Hold, float Click,
        double T, Color Ink, Color PenColor, float Alpha)
    {
        public float Cx => Box.X + Box.Width / 2;
        public float Cy => Box.Y + Box.Height / 2;
        public float Squash => 1 - 0.14f * P;
        public bool Held => Hold > 0;
        public bool Clicking => Click >= 0;
    }

    static readonly FontFamily Family = PickFamily();
    static readonly Dictionary<(char, int), GraphicsPath> Paths = [];

    // Codepoints shared by Segoe Fluent Icons (Windows 11) and Segoe MDL2 Assets (Windows 10).
    static readonly Dictionary<Glyph, char> Chars = new()
    {
        [Glyph.Pen] = '\uE70F', [Glyph.Marker] = '\uE7E6', [Glyph.Line] = '\uE738', [Glyph.Arrow] = '\uE72A',
        [Glyph.Rect] = '\uE739', [Glyph.Text] = '\uE8D2', [Glyph.Pixelate] = '\uE8A9', [Glyph.Undo] = '\uE7A7',
        [Glyph.Ocr] = '\uE8C1', [Glyph.Save] = '\uE74E', [Glyph.Copy] = '\uE8C8', [Glyph.Close] = '\uE711',
    };

    static FontFamily PickFamily()
    {
        using var installed = new InstalledFontCollection();
        var names = installed.Families.Select(f => f.Name).ToHashSet();
        return new FontFamily(names.Contains("Segoe Fluent Icons") ? "Segoe Fluent Icons" : "Segoe MDL2 Assets");
    }

    public static void Draw(Graphics g, Glyph icon, RectangleF box, Fx fx, double now, Color ink, Color penColor, float alpha)
    {
        var x = new Ctx(g, box, box.Width / 34f, fx.Hover, fx.Press, fx.Hold(now), fx.Click(now), now, ink, penColor, alpha);
        switch (icon)
        {
            case Glyph.Pen: Pen(x); break;
            case Glyph.Marker: Marker(x); break;
            case Glyph.Line: Line(x); break;
            case Glyph.Arrow: Arrow(x); break;
            case Glyph.Rect: Rect(x); break;
            case Glyph.Text: Text(x); break;
            case Glyph.Pixelate: Pixelate(x); break;
            case Glyph.Color: Swatch(x); break;
            case Glyph.Undo: Undo(x); break;
            case Glyph.Ocr: Ocr(x); break;
            case Glyph.Save: Save(x); break;
            case Glyph.Copy: Copy(x); break;
            case Glyph.Close: Close(x); break;
        }
    }

    // ---- per-icon motion ----

    // Hover: tilts and circles like it is writing. Hold: writes a wave in the current color. Click: flicks.
    static void Pen(in Ctx x)
    {
        if (x.Held) Squiggle(x, x.Hold % 1.1f / 1.1f);
        float kick = x.Clicking ? -24 * MathF.Sin(MathF.PI * x.Click) : 0;
        float wob = x.H * x.U;
        Stamp(x, Glyph.Pen, dx: Sin(x.T * 13) * 1.2f * wob, dy: Sin(x.T * 13 + 1.6) * 0.8f * wob,
            rot: -12 * x.H + kick, sx: x.Squash, sy: x.Squash);
    }

    // Hover: a highlight streak slides in under it. Hold: swipes back and forth. Click: the streak flashes.
    static void Marker(in Ctx x)
    {
        float swipe = x.Held ? Sin(x.Hold * 9) * 3 * x.U : 0;
        float streak = x.Held ? 1 : MathF.Max(x.H, x.Clicking ? 1 - x.Click : 0);
        if (streak > 0)
        {
            using var b = new SolidBrush(Theme.Fade(Visible(x.PenColor), 0.6f * x.Alpha));
            var r = new RectangleF(x.Cx - 10 * x.U + swipe * 0.5f, x.Box.Bottom - 9.5f * x.U, 20 * x.U * streak, 4 * x.U);
            x.G.FillRoundedRectangle(b, r, new SizeF(4 * x.U, 4 * x.U));
        }
        Stamp(x, Glyph.Marker, dx: swipe, dy: -1.5f * x.U * x.H, rot: 16 * x.H, sx: x.Squash, sy: x.Squash);
    }

    // Hover: stretches. Hold: spins. Click: springs.
    static void Line(in Ctx x)
    {
        float spring = x.Clicking ? 18 * MathF.Sin(x.Click * MathF.PI * 3) * (1 - x.Click) : 0;
        Stamp(x, Glyph.Line, rot: -45 - 12 * x.H + x.Hold * 300 + spring, sx: (1 + 0.3f * x.H) * x.Squash, sy: 1.4f);
    }

    // Hover: darts forward with a motion trail. Press: pulls back. Hold: charges up. Click: fires off and comes back round.
    static void Arrow(in Ctx x)
    {
        const float Diag = 0.7071f; // the arrow points up-right
        float shoot = !x.Clicking ? 0
            : x.Click < 0.5f ? 12 * Anim.InCubic(x.Click * 2)
            : -12 * (1 - Anim.OutCubic((x.Click - 0.5f) * 2));
        float d = (2.6f * x.H - 2.2f * x.P + shoot) * x.U;
        float buzz = x.Held ? Sin(x.T * 70) * 0.9f * x.U : 0;
        float trail = x.H * (x.Held ? 1.5f : 1);
        for (int i = 2; i >= 1 && trail > 0; i--)
        {
            float back = d - i * 3.2f * x.U * trail;
            Stamp(x, Glyph.Arrow, dx: back * Diag, dy: -back * Diag, rot: -45, alpha: 0.22f * trail / i);
        }
        float fade = x.Clicking ? 1 - MathF.Sin(MathF.PI * x.Click) : 1;
        Stamp(x, Glyph.Arrow, dx: d * Diag + buzz, dy: -d * Diag + buzz * 0.5f, rot: -45, sx: x.Squash, sy: x.Squash, alpha: fade);
    }

    // Hover: leans and grows. Hold: breathes. Click: quarter turn with overshoot.
    static void Rect(in Ctx x)
    {
        float breathe = x.Held ? 1 + 0.12f * Sin(x.Hold * 8) : 1;
        float spin = x.Clicking ? 90 * Anim.OutBack(x.Click) : 0;
        float s = (1 + 0.08f * x.H) * x.Squash * breathe;
        Stamp(x, Glyph.Rect, rot: 10 * x.H + spin, sx: s, sy: s);
    }

    // Hover: hops up and a text caret blinks beside it. Press: squashes. Hold: the caret blinks fast. Click: jumps.
    static void Text(in Ctx x)
    {
        float lift = (-2.4f * Anim.OutBack(x.H) - (x.Clicking ? 5 * MathF.Sin(MathF.PI * x.Click) : 0)) * x.U;
        Stamp(x, Glyph.Text, dx: -2 * x.U * x.H, dy: lift, sx: 1 + 0.1f * x.P, sy: 1 - 0.16f * x.P);
        float caret = x.Held ? 1 : x.H;
        bool blink = x.Held ? Sin(x.T * 24) > -0.3f : Sin(x.T * 9) > 0;
        if (caret <= 0 || !blink) return;
        using var pen = new Pen(Theme.Fade(x.Ink, x.Alpha * caret), 1.6f * x.U);
        float cx = x.Cx + 7.5f * x.U;
        x.G.DrawLine(pen, cx, x.Cy - 6 * x.U + lift, cx, x.Cy + 6 * x.U + lift);
    }

    // Hover: twitches in whole-pixel steps and goes blocky. Hold: the blocks pulse bigger. Click: un-pixelates.
    static void Pixelate(in Ctx x)
    {
        float block = 1 + 2.2f * x.H;
        if (x.Held) block = 3 + 4 * (0.5f - 0.5f * MathF.Cos(x.Hold * 5));
        if (x.Clicking) block = MathF.Max(block, 1 + 6 * (1 - x.Click));
        double step = Math.Floor(x.T * 10);
        float jx = MathF.Round(Sin(step * 2.3) * 1.5f) * x.H * x.U, jy = MathF.Round(Sin(step * 1.7 + 1) * 1.2f) * x.H * x.U;
        if (block * x.U < 1.6f) Stamp(x, Glyph.Pixelate, dx: jx, dy: jy, sx: x.Squash, sy: x.Squash);
        else Mosaic(x, Glyph.Pixelate, block * x.U, jx, jy);
    }

    // Hover: grows a halo in the current color. Hold: the halo pulses. Click: a ripple.
    static void Swatch(in Ctx x)
    {
        float r = 8.5f * x.U * (1 + 0.12f * x.H) * x.Squash;
        float glow = x.Held ? 1 : x.H;
        if (glow > 0)
        {
            float halo = r + (x.Held ? 3 + 2 * Sin(x.Hold * 7) : 3 * x.H) * x.U;
            using var hb = new SolidBrush(Theme.Fade(Visible(x.PenColor), 0.3f * glow * x.Alpha));
            Circle(x.G, hb, x.Cx, x.Cy, halo);
        }
        using var fill = new SolidBrush(Theme.Fade(x.PenColor, x.Alpha));
        using var rim = new Pen(Theme.Fade(Color.White, 0.85f * x.Alpha), 1.6f * x.U);
        Circle(x.G, fill, x.Cx, x.Cy, r);
        x.G.DrawEllipse(rim, x.Cx - r, x.Cy - r, 2 * r, 2 * r);
        if (!x.Clicking) return;
        float ripple = r + 9 * x.U * Anim.OutCubic(x.Click);
        using var wave = new Pen(Theme.Fade(Visible(x.PenColor), x.Alpha * (1 - x.Click)), 1.8f * x.U);
        x.G.DrawEllipse(wave, x.Cx - ripple, x.Cy - ripple, 2 * ripple, 2 * ripple);
    }

    // Hover: winds back. Hold: keeps rewinding. Click: one full turn backwards.
    static void Undo(in Ctx x)
    {
        float rot = -30 * Anim.OutBack(x.H) - 20 * x.P - x.Hold * 360 - (x.Clicking ? 360 * Anim.OutCubic(x.Click) : 0);
        Stamp(x, Glyph.Undo, rot: rot, sx: x.Squash, sy: x.Squash);
    }

    // Hover: a scan line sweeps over it. Hold: scans fast and turns blurple.
    static void Ocr(in Ctx x)
    {
        Stamp(x, Glyph.Ocr, sx: x.Squash, sy: x.Squash, color: x.Held ? Theme.Mix(x.Ink, Theme.Accent, 0.6f) : x.Ink);
        float level = x.Held ? 1 : x.H;
        if (level <= 0) return;
        float k = (float)(x.T * (x.Held ? 3.2 : 1.3) % 1);
        float y = x.Box.Y + x.Box.Height * (0.22f + 0.56f * k), half = 10 * x.U;
        using var glow = new Pen(Theme.Fade(Theme.Accent, 0.35f * level * x.Alpha), 4 * x.U);
        using var line = new Pen(Theme.Fade(Color.FromArgb(160, 170, 255), level * x.Alpha), 1.4f * x.U);
        x.G.DrawLine(glow, x.Cx - half, y, x.Cx + half, y);
        x.G.DrawLine(line, x.Cx - half, y, x.Cx + half, y);
    }

    // Hover: dips and a chevron drops into it. Hold: stamps up and down. Press: pushes in.
    static void Save(in Ctx x)
    {
        float bob = x.Held ? 2.6f * MathF.Abs(Sin(x.Hold * 7)) : (1.4f + 0.6f * Sin(x.T * 5)) * x.H;
        Stamp(x, Glyph.Save, dy: (bob + 1.6f * x.P) * x.U, sx: x.Squash * (1 + 0.05f * x.P), sy: x.Squash);
        if (x.H <= 0 || x.Held) return;
        float k = (float)(x.T * 1.6 % 1), cy = x.Box.Y + (4 + 6 * k) * x.U, w = 3 * x.U;
        using var pen = new Pen(Theme.Fade(Theme.Accent, x.H * (1 - k) * x.Alpha), 1.6f * x.U)
        {
            StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round,
        };
        x.G.DrawLines(pen, new PointF[] { new(x.Cx - w, cy - w * 0.6f), new(x.Cx, cy), new(x.Cx + w, cy - w * 0.6f) });
    }

    // Hover: a second sheet slides out from behind. Hold: the copies fan out. Press: they snap together.
    static void Copy(in Ctx x)
    {
        float spread = x.Held ? 1.6f : x.H * (1 - x.P);
        if (spread > 0)
        {
            float fan = x.Held ? 8 * Sin(x.Hold * 6) : 0;
            if (x.Held) Stamp(x, Glyph.Copy, dx: -6 * x.U, dy: -6 * x.U, rot: -2 * fan, alpha: 0.18f);
            Stamp(x, Glyph.Copy, dx: -3 * spread * x.U, dy: -3 * spread * x.U, rot: -fan, alpha: 0.35f);
        }
        Stamp(x, Glyph.Copy, dx: 1.2f * spread * x.U, dy: 1.2f * spread * x.U, sx: x.Squash, sy: x.Squash);
    }

    // Hover: turns red and rotates a quarter. Hold: a red disc fills in behind it.
    static void Close(in Ctx x)
    {
        if (x.Held)
        {
            using var disc = new SolidBrush(Theme.Fade(Theme.Danger, 0.9f * x.Alpha));
            Circle(x.G, disc, x.Cx, x.Cy, MathF.Min(1, x.Hold / 0.5f) * 14 * x.U);
        }
        var ink = x.Held ? Color.White : Theme.Mix(x.Ink, Theme.Danger, x.H);
        float s = x.Squash * (1 - 0.1f * x.P);
        Stamp(x, Glyph.Close, rot: 90 * Anim.OutCubic(x.H), sx: s, sy: s, color: ink);
    }

    // ---- drawing helpers ----

    static float Sin(double radians) => (float)Math.Sin(radians);

    // Black or near-black ink would vanish on the black bar.
    static Color Visible(Color c) => c.GetBrightness() < 0.2f ? Theme.Muted : c;

    static void Circle(Graphics g, Brush b, float cx, float cy, float r) => g.FillEllipse(b, cx - r, cy - r, 2 * r, 2 * r);

    static GraphicsPath GlyphPath(Glyph icon, float em)
    {
        var key = (Chars[icon], (int)MathF.Round(em * 4));
        if (Paths.TryGetValue(key, out var cached)) return cached;
        var path = new GraphicsPath();
        path.AddString(key.Item1.ToString(), Family, (int)FontStyle.Regular, em, PointF.Empty, StringFormat.GenericTypographic);
        var b = path.GetBounds();
        using var center = new Matrix();
        center.Translate(-(b.X + b.Width / 2), -(b.Y + b.Height / 2));
        path.Transform(center);
        return Paths[key] = path;
    }

    static void Stamp(in Ctx x, Glyph icon, float dx = 0, float dy = 0, float rot = 0, float sx = 1, float sy = 1,
        Color? color = null, float alpha = 1)
    {
        var state = x.G.Save();
        x.G.TranslateTransform(x.Cx + dx, x.Cy + dy);
        if (rot != 0) x.G.RotateTransform(rot);
        x.G.ScaleTransform(sx, sy);
        using var brush = new SolidBrush(Theme.Fade(color ?? x.Ink, x.Alpha * alpha));
        x.G.FillPath(brush, GlyphPath(icon, 16 * x.U));
        x.G.Restore(state);
    }

    // The pen writing a wave beneath itself in the current color.
    static void Squiggle(in Ctx x, float progress)
    {
        int n = Math.Max(2, (int)(progress * 24));
        var points = new PointF[n];
        float left = x.Box.X + 6 * x.U, y = x.Box.Bottom - 6 * x.U, length = 22 * x.U;
        for (int i = 0; i < n; i++)
        {
            float k = i / 23f;
            points[i] = new PointF(left + k * length, y + MathF.Sin(k * MathF.PI * 4) * 1.6f * x.U);
        }
        using var pen = new Pen(Theme.Fade(Visible(x.PenColor), x.Alpha), 1.6f * x.U)
        {
            StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round,
        };
        x.G.DrawLines(pen, points);
    }

    // Draws the glyph at low resolution and blows it up with hard pixel edges.
    static void Mosaic(in Ctx x, Glyph icon, float block, float dx, float dy)
    {
        int n = Math.Max(3, (int)(x.Box.Width / block));
        using var small = new Bitmap(n, n, PixelFormat.Format32bppPArgb);
        using (var sg = Graphics.FromImage(small))
        {
            sg.SmoothingMode = SmoothingMode.AntiAlias;
            sg.ScaleTransform(n / x.Box.Width, n / x.Box.Height);
            sg.TranslateTransform(x.Box.Width / 2, x.Box.Height / 2);
            sg.ScaleTransform(x.Squash, x.Squash);
            using var brush = new SolidBrush(Theme.Fade(x.Ink, x.Alpha));
            sg.FillPath(brush, GlyphPath(icon, 16 * x.U));
        }
        var (interpolation, offset) = (x.G.InterpolationMode, x.G.PixelOffsetMode);
        x.G.InterpolationMode = InterpolationMode.NearestNeighbor;
        x.G.PixelOffsetMode = PixelOffsetMode.Half;
        x.G.DrawImage(small, new RectangleF(x.Box.X + dx, x.Box.Y + dy, x.Box.Width, x.Box.Height));
        (x.G.InterpolationMode, x.G.PixelOffsetMode) = (interpolation, offset);
    }
}
