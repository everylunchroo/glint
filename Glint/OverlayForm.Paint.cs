using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace Glint;

sealed partial class OverlayForm
{
    static readonly StringFormat CenteredText = new(StringFormatFlags.NoWrap)
    {
        Alignment = StringAlignment.Center,
        LineAlignment = StringAlignment.Center,
    };

    Rectangle[]? paintRects;
    Rectangle[] lastChrome = [];
    Rectangle lastSel;

    float FrameWidth => MathF.Max(2, 2 * scale);

    // How far the frame, its glow and the handles reach past the selection edge.
    int FrameReach => (int)(11 * scale) + 3;

    // Repaint only what moved: the selection's symmetric difference, its edges, label and toolbar.
    void Changed()
    {
        if (HasArea)
        {
            var mid = new Point(sel.X + sel.Width / 2 + origin.X, sel.Y + sel.Height / 2 + origin.Y);
            scale = Native.ScaleAt(mid);
            bar.Layout(sel, ToClient(Screen.FromPoint(mid).Bounds), scale);
        }
        SyncBar();
        var chrome = ChromeParts();
        foreach (var r in lastChrome) Invalidate(r);
        foreach (var r in chrome) Invalidate(r);
        var nowSel = hasSel ? sel : Rectangle.Empty;
        if (nowSel != lastSel)
        {
            using var diff = new Region(lastSel);
            diff.Xor(nowSel);
            Invalidate(diff);
        }
        lastChrome = chrome;
        lastSel = nowSel;
    }

    Rectangle[] ChromeParts()
    {
        if (!hasSel) return [];
        var parts = new List<Rectangle>(Geo.Edges4(sel, FrameReach)) { LabelRect() };
        if (BarVisible) parts.Add(bar.PaintBounds);
        return [.. parts];
    }

    string LabelText => $"{sel.Width} × {sel.Height}";

    Rectangle LabelRect()
    {
        var size = TextRenderer.MeasureText(LabelText, bar.TextFont);
        int w = size.Width + (int)(18 * scale), h = size.Height + (int)(8 * scale), gap = FrameReach;
        int y = sel.Top - gap - h;
        if (y < bar.Monitor.Top) y = sel.Top + gap;
        return new Rectangle(sel.Left, y, w, h);
    }

    Rectangle TextOutline(Rectangle box) => Rectangle.Inflate(box, (int)(6 * scale) + 3, (int)(6 * scale) + 3);

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        // Everything is painted in OnPaint; clearing first would flicker.
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        PaintBase(g, paintRects is { Length: > 0 } rects ? rects : [e.ClipRectangle]);
        paintRects = null;
        if (!hasSel || sel.Width == 0 || sel.Height == 0) return;

        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        var state = g.Save();
        g.SetClip(sel, CombineMode.Intersect);
        foreach (var s in shapes) s.Draw(g);
        current?.Draw(g);
        PaintFlash(g);
        g.Restore(state);

        if (textBox is { } tb) PaintTextOutline(g, tb.Bounds);
        PaintFrame(g);
        PaintLabel(g);
        if (BarVisible) bar.Paint(g, tool, color, HintText(), Anim.Now);
    }

    void PaintBase(Graphics g, Rectangle[] rects)
    {
        g.CompositingMode = CompositingMode.SourceCopy;
        g.InterpolationMode = InterpolationMode.NearestNeighbor;
        g.PixelOffsetMode = PixelOffsetMode.Half;
        foreach (var r in rects)
        {
            g.DrawImage(dimmed, r, r, GraphicsUnit.Pixel);
            var lit = hasSel ? Rectangle.Intersect(r, sel) : Rectangle.Empty;
            if (!lit.IsEmpty) g.DrawImage(shot, lit, lit, GraphicsUnit.Pixel);
        }
        g.CompositingMode = CompositingMode.SourceOver;
        g.PixelOffsetMode = PixelOffsetMode.Default;
        g.InterpolationMode = InterpolationMode.Default;
    }

    // Rounded blurple frame just outside the selection, with a dark hairline and a faint glow so it reads on any background.
    void PaintFrame(Graphics g)
    {
        PaintFrameLines(g, sel, scale);
        if (drag is not (DragMode.Draw or DragMode.Select) && tool == Tool.None && !closing) PaintHandles(g, FrameWidth);
    }

    // A blurple line with a soft glow hugging both sides and a faint dark edge outside it, so it reads on light screens too.
    internal static void PaintFrameLines(Graphics g, RectangleF sel, float scale)
    {
        float w = MathF.Max(2, 2 * scale), radius = 6 * scale, hair = MathF.Max(1, scale);
        var path = RectangleF.Inflate(sel, w / 2, w / 2);
        foreach (var (spread, alpha) in GlowLayers)
        {
            using var glow = new Pen(Color.FromArgb(alpha, Theme.Accent), w + spread * scale) { LineJoin = LineJoin.Round };
            g.DrawRoundedRectangle(glow, path, Corner(radius));
        }
        using (var outline = new Pen(Color.FromArgb(80, 0, 0, 0), w + hair))
            g.DrawRoundedRectangle(outline, RectangleF.Inflate(sel, (w + hair) / 2, (w + hair) / 2), Corner(radius + hair));
        using (var line = new Pen(Theme.Accent, w))
            g.DrawRoundedRectangle(line, path, Corner(radius));
        using var core = new Pen(Theme.Mix(Theme.Accent, Color.White, 0.3f), MathF.Max(1, w * 0.45f));
        g.DrawRoundedRectangle(core, path, Corner(radius));
    }

    // Widest and faintest first: extra width over the line (at 100% scaling) and alpha.
    static readonly (float Spread, int Alpha)[] GlowLayers = [(10, 18), (6, 34), (3, 60)];

    static SizeF Corner(float radius) => new(radius * 2, radius * 2); // the rounded-rectangle APIs take the diameter

    // Small round corner knobs and slim edge pills, sitting on the frame line; the hovered one pops up a little.
    void PaintHandles(Graphics g, float frame)
    {
        var points = Geo.Handles(Rectangle.Inflate(sel, (int)(frame / 2), (int)(frame / 2)));
        for (int i = 0; i < points.Length; i++)
        {
            float grow = i == hotHandle ? 1 + 0.35f * Anim.OutBack(handleGrow) : 1;
            bool corner = i % 2 == 0, across = i is 1 or 5;
            float along = (corner ? 8.5f : 13) * scale * grow, thick = (corner ? 8.5f : 5.5f) * scale * grow;
            var r = new RectangleF(points[i].X - (across ? along : thick) / 2, points[i].Y - (across ? thick : along) / 2,
                across ? along : thick, across ? thick : along);
            var shadow = RectangleF.Inflate(r, scale, scale);
            shadow.Offset(0, 0.8f * scale);
            var round = Corner(MathF.Min(r.Width, r.Height) / 2);
            using var shade = new SolidBrush(Color.FromArgb(70, 0, 0, 0));
            using var ring = new Pen(Theme.Accent, 1.6f * scale);
            g.FillRoundedRectangle(shade, shadow, Corner(MathF.Min(shadow.Width, shadow.Height) / 2));
            g.FillRoundedRectangle(i == hotHandle ? Brushes.White : Brushes.WhiteSmoke, r, round);
            g.DrawRoundedRectangle(ring, r, round);
        }
    }

    void PaintLabel(Graphics g)
    {
        var r = LabelRect();
        using var bg = new SolidBrush(Color.FromArgb(235, 0, 0, 0));
        using var edge = new Pen(Theme.PanelEdge, MathF.Max(1, scale));
        using var text = new SolidBrush(Theme.Icon);
        g.FillRoundedRectangle(bg, r, Corner(r.Height / 2f));
        g.DrawRoundedRectangle(edge, RectangleF.Inflate(r, -0.5f, -0.5f), Corner(r.Height / 2f));
        g.DrawString(LabelText, bar.TextFont, text, r, CenteredText);
    }

    // The shutter blink over the selection when a capture is taken.
    void PaintFlash(Graphics g)
    {
        float level = FlashLevel(Anim.Now);
        if (level <= 0) return;
        using var white = new SolidBrush(Color.FromArgb((int)(150 * level), 255, 255, 255));
        g.FillRectangle(white, sel);
    }

    void PaintTextOutline(Graphics g, Rectangle box)
    {
        var r = RectangleF.Inflate(box, 4 * scale, 3 * scale);
        using var pen = new Pen(Theme.Accent, MathF.Max(1.5f, 1.5f * scale)) { DashStyle = DashStyle.Dash };
        g.DrawRoundedRectangle(pen, r, Corner(5 * scale));
    }

    string? HintText() => tool switch
    {
        Tool.None => null,
        Tool.Pixelate => "Pixelate · drag over what to hide",
        Tool.Text => $"Text · {TextSize:0} px · click to type, Enter to finish",
        _ => $"{tool} · {penWidth:0} px · scroll to resize",
    };
}
