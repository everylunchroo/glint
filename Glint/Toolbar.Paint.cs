using System.Drawing.Drawing2D;

namespace Glint;

sealed partial class Toolbar
{
    static readonly StringFormat Centered = new(StringFormatFlags.NoWrap)
    {
        Alignment = StringAlignment.Center,
        LineAlignment = StringAlignment.Center,
        Trimming = StringTrimming.EllipsisCharacter,
    };

    static SizeF Round(float radius) => new(radius * 2, radius * 2); // the rounded-rectangle APIs take the corner's diameter

    public void Paint(Graphics g, Tool active, Color penColor, string? hint, double now)
    {
        float a = Anim.OutCubic(appearT);
        var state = g.Save();
        g.TranslateTransform(0, (1 - a) * F(10)); // rises into place as it appears
        PaintPanel(g, Bounds, F(12), a);
        using (var line = new Pen(Theme.Fade(Theme.Separator, a), MathF.Max(1, scale)))
        {
            foreach (int x in dividers) g.DrawLine(line, x, Bounds.Top + F(12), x, Bounds.Bottom - F(12));
        }
        foreach (var (item, rect) in buttons) PaintButton(g, item, rect, active, penColor, now, a);
        if (flyGroup >= 0 && flyT > 0) PaintFlyout(g, active, penColor, now, a);
        if (paletteT > 0) PaintPalette(g, penColor, now, a);
        if (hint is not null) PaintHint(g, hint, a);
        g.Restore(state);
    }

    // OLED-black panel with a hairline edge and a soft shadow underneath.
    void PaintPanel(Graphics g, RectangleF r, float radius, float alpha)
    {
        for (int i = 3; i >= 1; i--)
        {
            using var shadow = new SolidBrush(Color.FromArgb((int)(34 * alpha / i), 0, 0, 0));
            var s = RectangleF.Inflate(r, i * F(1.6f), i * F(1.6f));
            s.Offset(0, F(2));
            g.FillRoundedRectangle(shadow, s, Round(radius + i * F(1.6f)));
        }
        using var fill = new SolidBrush(Theme.Fade(Theme.Panel, alpha));
        using var edge = new Pen(Theme.Fade(Theme.PanelEdge, alpha), MathF.Max(1, scale));
        g.FillRoundedRectangle(fill, r, Round(radius));
        g.DrawRoundedRectangle(edge, RectangleF.Inflate(r, -0.5f, -0.5f), Round(radius));
    }

    void PaintButton(Graphics g, Item item, Rectangle rect, Tool active, Color penColor, double now, float alpha)
    {
        var f = FxOf(item);
        bool on = item.Cmd == BarCmd.Tool && item.Tool == active;
        var pill = RectangleF.Inflate(rect, -F(2), -F(2));
        if (on)
        {
            using var accent = new SolidBrush(Theme.Fade(Theme.Accent, alpha));
            g.FillRoundedRectangle(accent, pill, Round(F(8)));
        }
        else if (f.Hover > 0)
        {
            var tint = item.Cmd == BarCmd.Close ? Color.FromArgb(60, Theme.Danger) : Theme.HoverFill;
            using var hover = new SolidBrush(Theme.Fade(tint, f.Hover * alpha));
            g.FillRoundedRectangle(hover, pill, Round(F(8)));
        }
        Icons.Draw(g, item.Icon, rect, f, now, on ? Color.White : Theme.Icon, penColor, alpha);
        int group = Array.IndexOf(heads, item);
        if (group >= 0) PaintCaret(g, rect, alpha, flyWanted && flyGroup == group);
    }

    // Small corner triangle on a button that has a drop-down.
    void PaintCaret(Graphics g, Rectangle r, float alpha, bool open)
    {
        float x = r.Right - F(5), y = r.Bottom - F(5), s = F(4.5f);
        using var brush = new SolidBrush(Theme.Fade(open ? Color.White : Theme.Muted, alpha));
        g.FillPolygon(brush, new PointF[] { new(x, y - s), new(x, y), new(x - s, y) });
    }

    void PaintFlyout(Graphics g, Tool active, Color penColor, double now, float alpha)
    {
        float t = Anim.OutCubic(flyT);
        var state = g.Save();
        g.TranslateTransform(0, (1 - t) * F(8) * (FlyAbove ? 1 : -1)); // drops out of the button
        PaintPanel(g, FlyRect, F(10), alpha * t);
        foreach (var (item, rect) in flyItems) PaintButton(g, item, rect, active, penColor, now, alpha * t);
        g.Restore(state);
    }

    void PaintPalette(Graphics g, Color penColor, double now, float alpha)
    {
        float t = Anim.OutCubic(paletteT), a = alpha * t;
        bool above = PaletteRect.Bottom <= Bounds.Top;
        var state = g.Save();
        g.TranslateTransform(0, (1 - t) * F(8) * (above ? 1 : -1));
        PaintPanel(g, PaletteRect, F(12), a);
        foreach (var (color, rect) in swatches) PaintSwatch(g, color, rect, color.ToArgb() == penColor.ToArgb(), now, a);
        g.Restore(state);
    }

    void PaintSwatch(Graphics g, Color color, Rectangle rect, bool chosen, double now, float alpha)
    {
        var f = FxOf(color);
        float grow = 1 + 0.16f * f.Hover - 0.12f * f.Press;
        float r = rect.Width / 2f * grow, cx = rect.X + rect.Width / 2f, cy = rect.Y + rect.Height / 2f;
        using var fill = new SolidBrush(Theme.Fade(color, alpha));
        using var rim = new Pen(Color.FromArgb((int)(70 * alpha), 255, 255, 255), MathF.Max(1, scale));
        g.FillEllipse(fill, cx - r, cy - r, 2 * r, 2 * r);
        g.DrawEllipse(rim, cx - r, cy - r, 2 * r, 2 * r);
        if (chosen)
        {
            float ring = r + F(3.5f);
            using var pen = new Pen(Theme.Fade(Color.White, alpha), F(2));
            g.DrawEllipse(pen, cx - ring, cy - ring, 2 * ring, 2 * ring);
        }
        float click = f.Click(now);
        if (click < 0) return;
        float ripple = r + F(10) * Anim.OutCubic(click);
        using var wave = new Pen(Theme.Fade(color, alpha * (1 - click)), F(2));
        g.DrawEllipse(wave, cx - ripple, cy - ripple, 2 * ripple, 2 * ripple);
    }

    void PaintHint(Graphics g, string hint, float alpha)
    {
        var area = HintRect;
        var size = g.MeasureString(hint, textFont);
        var pill = new RectangleF(area.X, area.Y, MathF.Min(area.Width, size.Width + F(22)), area.Height);
        PaintPanel(g, pill, pill.Height / 2, alpha);
        using var text = new SolidBrush(Theme.Fade(Theme.Icon, alpha));
        g.DrawString(hint, textFont, text, pill, Centered);
    }
}
