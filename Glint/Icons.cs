using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;

namespace Glint;

// Toolbar icons. Hovering plays one short motion of the icon's own as the pointer arrives, then it rests;
// press, hold and click have their own effects too. All driven by the button's Fx.
static class Icons
{
    // One frame of one icon. U is the size unit (1 at 100% scaling); H/P are the hover/press tweens (0..1);
    // Greet is 0..1 through the motion played when the pointer arrives, or -1; Hold is seconds held past the
    // threshold (0 when not held); Click is 0..1 through a click, or -1.
    readonly record struct Ctx(Graphics G, RectangleF Box, float U, float H, float P, float Greet, float Hold, float Click,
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
        var x = new Ctx(g, box, box.Width / 34f, fx.Hover, fx.Press, fx.Greet(now), fx.Hold(now), fx.Click(now), now,
            Theme.Mix(ink, Color.White, fx.Hover), penColor, alpha);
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

    // Hover: tilts to write, with a small scribble on arrival. Hold: writes a wave in the current color. Click: flicks.
    static void Pen(in Ctx x)
    {
        if (x.Held) Squiggle(x, x.Hold % 1.1f / 1.1f);
        float kick = x.Clicking ? -20 * MathF.Sin(MathF.PI * x.Click) : 0;
        Stamp(x, Glyph.Pen, dy: -x.H * x.U, rot: -12 * x.H + 10 * Wobble(x.Greet) + kick, sx: x.Squash, sy: x.Squash);
    }

    // Hover: leans the other way, with a small swipe on arrival. Hold: swipes over a highlight streak. Click: the streak flashes.
    static void Marker(in Ctx x)
    {
        float swipe = x.Held ? Sin(x.Hold * 9) * 3 * x.U : 0;
        float streak = x.Held ? 1 : x.Clicking ? 1 - x.Click : 0;
        if (streak > 0)
        {
            using var b = new SolidBrush(Theme.Fade(Visible(x.PenColor), 0.6f * x.Alpha));
            var r = new RectangleF(x.Cx - 10 * x.U + swipe * 0.5f, x.Box.Bottom - 9.5f * x.U, 20 * x.U * streak, 4 * x.U);
            x.G.FillRoundedRectangle(b, r, new SizeF(4 * x.U, 4 * x.U));
        }
        float arrive = 2.5f * Wobble(x.Greet) * x.U;
        Stamp(x, Glyph.Marker, dx: swipe + arrive, dy: -x.H * x.U, rot: 12 * x.H, sx: x.Squash, sy: x.Squash);
    }

    // Hover: stretches out and springs on arrival. Hold: spins. Click: springs.
    static void Line(in Ctx x)
    {
        float spring = 14 * Wobble(x.Greet) + (x.Clicking ? 18 * Wobble(x.Click) : 0);
        Stamp(x, Glyph.Line, rot: -45 + x.Hold * 300 + spring, sx: (1 + 0.15f * x.H) * x.Squash, sy: 1.4f);
    }

    // Hover: darts forward and settles a step ahead. Press: pulls back. Hold: charges. Click: fires off and comes back round.
    static void Arrow(in Ctx x)
    {
        const float Diag = 0.7071f; // the arrow points up-right
        float shoot = !x.Clicking ? 0
            : x.Click < 0.5f ? 12 * Anim.InCubic(x.Click * 2)
            : -12 * (1 - Anim.OutCubic((x.Click - 0.5f) * 2));
        float dart = x.Greet >= 0 ? 2.5f * MathF.Sin(MathF.PI * x.Greet) : 0;
        float d = (2 * x.H + dart - 2 * x.P + shoot) * x.U;
        float buzz = x.Held ? Sin(x.T * 70) * 0.9f * x.U : 0;
        float fade = x.Clicking ? 1 - MathF.Sin(MathF.PI * x.Click) : 1;
        Stamp(x, Glyph.Arrow, dx: d * Diag + buzz, dy: -d * Diag + buzz * 0.5f, rot: -45, sx: x.Squash, sy: x.Squash, alpha: fade);
    }

    // Hover: wobbles on arrival and grows a touch. Hold: breathes. Click: quarter turn with overshoot.
    static void Rect(in Ctx x)
    {
        float breathe = x.Held ? 1 + 0.12f * Sin(x.Hold * 8) : 1;
        float spin = x.Clicking ? 90 * Anim.OutBack(x.Click) : 0;
        float s = (1 + 0.06f * x.H) * x.Squash * breathe;
        Stamp(x, Glyph.Rect, rot: 12 * Wobble(x.Greet) + spin, sx: s, sy: s);
    }

    // Hover: hops on arrival and stays lifted. Press: squashes. Hold: a caret blinks beside it. Click: jumps.
    static void Text(in Ctx x)
    {
        float hop = x.Greet >= 0 ? 3 * MathF.Sin(MathF.PI * x.Greet) : 0;
        float jump = x.Clicking ? 4 * MathF.Sin(MathF.PI * x.Click) : 0;
        float lift = -(1.5f * x.H + hop + jump) * x.U;
        Stamp(x, Glyph.Text, dy: lift, sx: 1 + 0.1f * x.P, sy: 1 - 0.16f * x.P);
        if (!x.Held || Sin(x.T * 16) < -0.3f) return;
        using var pen = new Pen(Theme.Fade(x.Ink, x.Alpha), 1.6f * x.U);
        float cx = x.Cx + 7.5f * x.U;
        x.G.DrawLine(pen, cx, x.Cy - 6 * x.U + lift, cx, x.Cy + 6 * x.U + lift);
    }

    // Hover: goes blocky for a moment on arrival, then sharpens. Hold: the blocks pulse. Click: un-pixelates.
    static void Pixelate(in Ctx x)
    {
        float block = 1 + (x.Greet >= 0 ? 2.2f * MathF.Sin(MathF.PI * x.Greet) : 0);
        if (x.Held) block = 3 + 4 * (0.5f - 0.5f * MathF.Cos(x.Hold * 5));
        if (x.Clicking) block = MathF.Max(block, 1 + 6 * (1 - x.Click));
        float s = x.Squash * (1 + 0.05f * x.H);
        if (block * x.U < 1.6f) Stamp(x, Glyph.Pixelate, sx: s, sy: s);
        else Mosaic(x, Glyph.Pixelate, block * x.U, 0, 0);
    }

    // Hover: grows, with a ring that pops out once on arrival. Hold: a halo pulses. Click: a ripple.
    static void Swatch(in Ctx x)
    {
        float r = 8.5f * x.U * (1 + 0.1f * x.H) * x.Squash;
        if (x.Held)
        {
            float halo = r + (3 + 2 * Sin(x.Hold * 7)) * x.U;
            using var hb = new SolidBrush(Theme.Fade(Visible(x.PenColor), 0.3f * x.Alpha));
            Circle(x.G, hb, x.Cx, x.Cy, halo);
        }
        using var fill = new SolidBrush(Theme.Fade(x.PenColor, x.Alpha));
        using var rim = new Pen(Theme.Fade(Color.White, 0.85f * x.Alpha), 1.6f * x.U);
        Circle(x.G, fill, x.Cx, x.Cy, r);
        x.G.DrawEllipse(rim, x.Cx - r, x.Cy - r, 2 * r, 2 * r);
        float wave = x.Clicking ? x.Click : x.Greet;
        if (wave < 0) return;
        float ripple = r + (x.Clicking ? 9 : 5) * x.U * Anim.OutCubic(wave);
        using var ring = new Pen(Theme.Fade(Visible(x.PenColor), x.Alpha * (1 - wave)), 1.8f * x.U);
        x.G.DrawEllipse(ring, x.Cx - ripple, x.Cy - ripple, 2 * ripple, 2 * ripple);
    }

    // Hover: rewinds one full turn on arrival. Hold: keeps rewinding. Click: another turn.
    static void Undo(in Ctx x)
    {
        float arrive = x.Greet >= 0 ? 360 * Anim.OutCubic(x.Greet) : 0;
        float rot = -arrive - x.Hold * 360 - (x.Clicking ? 360 * Anim.OutCubic(x.Click) : 0);
        Stamp(x, Glyph.Undo, rot: rot, sx: x.Squash, sy: x.Squash);
    }

    // Hover: one scan line sweeps down it on arrival. Hold: keeps scanning, tinted blurple.
    static void Ocr(in Ctx x)
    {
        Stamp(x, Glyph.Ocr, sx: x.Squash, sy: x.Squash, color: x.Held ? Theme.Mix(x.Ink, Theme.Accent, 0.6f) : x.Ink);
        float k, level;
        if (x.Held) (k, level) = ((float)(x.T * 2.4 % 1), 1f);
        else if (x.Greet >= 0) (k, level) = (Anim.OutCubic(x.Greet), 1 - x.Greet * x.Greet);
        else return;
        float y = x.Box.Y + x.Box.Height * (0.22f + 0.56f * k), half = 10 * x.U;
        using var glow = new Pen(Theme.Fade(Theme.Accent, 0.35f * level * x.Alpha), 4 * x.U);
        using var line = new Pen(Theme.Fade(Color.FromArgb(160, 170, 255), level * x.Alpha), 1.4f * x.U);
        x.G.DrawLine(glow, x.Cx - half, y, x.Cx + half, y);
        x.G.DrawLine(line, x.Cx - half, y, x.Cx + half, y);
    }

    // Hover: drops in with a small bounce and sits lower. Hold: stamps up and down. Press: pushes in.
    static void Save(in Ctx x)
    {
        float bounce = x.Greet >= 0 ? 2 * MathF.Abs(MathF.Sin(MathF.PI * 2 * x.Greet)) * (1 - x.Greet) : 0;
        float bob = x.Held ? 2.6f * MathF.Abs(Sin(x.Hold * 7)) : 1.5f * x.H + bounce;
        Stamp(x, Glyph.Save, dy: (bob + 1.6f * x.P) * x.U, sx: x.Squash * (1 + 0.05f * x.P), sy: x.Squash);
    }

    // Hover: a second sheet slides out from behind. Hold: the copies fan out. Press: they snap together.
    static void Copy(in Ctx x)
    {
        float spread = x.Held ? 1.6f : x.H * (1 - x.P);
        if (spread > 0)
        {
            float fan = x.Held ? 8 * Sin(x.Hold * 6) : 0;
            if (x.Held) Stamp(x, Glyph.Copy, dx: -6 * x.U, dy: -6 * x.U, rot: -2 * fan, alpha: 0.18f);
            Stamp(x, Glyph.Copy, dx: -2.5f * spread * x.U, dy: -2.5f * spread * x.U, rot: -fan, alpha: 0.3f);
        }
        Stamp(x, Glyph.Copy, dx: spread * x.U, dy: spread * x.U, sx: x.Squash, sy: x.Squash);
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

    // A swing that dies out by t = 1; 0 when no motion is running (t < 0).
    static float Wobble(float t) => t < 0 ? 0 : MathF.Sin(t * MathF.PI * 3) * (1 - t);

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
