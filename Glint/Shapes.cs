using System.Drawing.Drawing2D;

namespace Glint;

enum Tool { None, Pen, Line, Arrow, Rect, Marker, Text, Pixelate }

// Annotations live in overlay (= capture) pixel coordinates.
abstract class Shape : IDisposable
{
    protected Shape(Color color, float width)
    {
        Color = color;
        Width = width;
    }

    public Color Color { get; }
    public float Width { get; }
    public abstract Rectangle Bounds { get; }
    public virtual bool IsEmpty => false;

    public abstract void Draw(Graphics g);

    // Moves the shape's live end to p; returns the area that needs repainting.
    public virtual Rectangle Extend(Point p) => Rectangle.Empty;

    // The mouse was released at p; returns the area that needs repainting.
    public virtual Rectangle End(Point p) => Extend(p);

    public virtual void Dispose() { }

    protected Rectangle Pad(Rectangle r, float extra = 0)
    {
        int pad = (int)Math.Ceiling(Width + extra) + 2;
        return Rectangle.Inflate(r, pad, pad);
    }

    protected Pen MakePen(int alpha = 255) => new(Color.FromArgb(alpha, Color), Width)
    {
        StartCap = LineCap.Round,
        EndCap = LineCap.Round,
        LineJoin = LineJoin.Round,
    };

    public static Shape? Create(Tool tool, Point p, Color color, float width, Bitmap source) => tool switch
    {
        Tool.Pen => new StrokeShape(p, color, width, marker: false),
        Tool.Marker => new StrokeShape(p, color, width, marker: true),
        Tool.Line => new LineShape(p, color, width, arrow: false),
        Tool.Arrow => new LineShape(p, color, width, arrow: true),
        Tool.Rect => new RectShape(p, color, width),
        Tool.Pixelate => new PixelateShape(p, source),
        _ => null,
    };
}

// Mouse input arrives in whole pixels and uneven bursts, so a raw polyline wobbles on slow strokes. The ink trails the
// cursor slightly (a stabilizer), thin samples are dropped, and the stroke is drawn as curves through their midpoints.
sealed class StrokeShape : Shape
{
    const int MarkerAlpha = 110;
    const float Follow = 0.5f; // share of the gap to the cursor the ink closes per mouse event

    readonly bool marker;
    readonly List<PointF> points;
    PointF ink;
    RectangleF extent;

    public StrokeShape(Point start, Color color, float width, bool marker) : base(color, marker ? width * 4 : width)
    {
        this.marker = marker;
        ink = start;
        points = [start];
        extent = new RectangleF(start, SizeF.Empty);
    }

    float MinStep => MathF.Max(1.5f, Width * 0.15f);

    public override Rectangle Bounds => Pad(Outer(extent));

    public override Rectangle Extend(Point p)
    {
        ink = new PointF(ink.X + (p.X - ink.X) * Follow, ink.Y + (p.Y - ink.Y) * Follow);
        return Add(ink);
    }

    // The stabilizer lags; finish the stroke where the button came up.
    public override Rectangle End(Point p) => Add(p);

    Rectangle Add(PointF p)
    {
        var last = points[^1];
        if (MathF.Abs(p.X - last.X) + MathF.Abs(p.Y - last.Y) < MinStep) return Rectangle.Empty;
        points.Add(p);
        extent = RectangleF.Union(extent, new RectangleF(p, SizeF.Empty));
        // Adding a sample reshapes the curve from the previous midpoint on: within the last three samples.
        var from = points.Count >= 3 ? points[^3] : points[0];
        float l = Math.Min(from.X, Math.Min(last.X, p.X)), t = Math.Min(from.Y, Math.Min(last.Y, p.Y));
        float r = Math.Max(from.X, Math.Max(last.X, p.X)), b = Math.Max(from.Y, Math.Max(last.Y, p.Y));
        return Pad(Outer(RectangleF.FromLTRB(l, t, r, b)));
    }

    static Rectangle Outer(RectangleF r) => Rectangle.FromLTRB(
        (int)MathF.Floor(r.Left), (int)MathF.Floor(r.Top), (int)MathF.Ceiling(r.Right), (int)MathF.Ceiling(r.Bottom));

    public override void Draw(Graphics g)
    {
        using var pen = MakePen(marker ? MarkerAlpha : 255);
        if (points.Count > 1)
        {
            using var path = Curve();
            g.DrawPath(pen, path);
            return;
        }
        using var brush = new SolidBrush(pen.Color);
        float r = Width / 2;
        g.FillEllipse(brush, points[0].X - r, points[0].Y - r, Width, Width);
    }

    // A quadratic curve per sample (as control point) between neighboring midpoints; still starts and ends on the stroke's ends.
    GraphicsPath Curve()
    {
        var path = new GraphicsPath();
        var from = points[0];
        for (int i = 1; i < points.Count - 1; i++)
        {
            var c = points[i];
            var to = Mid(c, points[i + 1]);
            path.AddBezier(from, Lerp(from, c, 2f / 3), Lerp(to, c, 2f / 3), to);
            from = to;
        }
        path.AddLine(from, points[^1]);
        return path;
    }

    static PointF Mid(PointF a, PointF b) => new((a.X + b.X) / 2, (a.Y + b.Y) / 2);

    static PointF Lerp(PointF a, PointF b, float t) => new(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t);
}

sealed class LineShape(Point start, Color color, float width, bool arrow) : Shape(color, width)
{
    readonly Point anchor = start;
    Point end = start;

    public override bool IsEmpty => anchor == end;
    public override Rectangle Bounds => Pad(Geo.FromPoints(anchor, end), arrow ? Width * 4 + 8 : 0);

    public override Rectangle Extend(Point p)
    {
        var before = Bounds;
        end = p;
        return Rectangle.Union(before, Bounds);
    }

    public override void Draw(Graphics g)
    {
        if (IsEmpty) return;
        using var pen = MakePen();
        if (arrow)
        {
            float head = Math.Max(3.5f, 14f / Width); // cap size is in pen widths; keep thin arrows readable
            pen.CustomEndCap = new AdjustableArrowCap(head, head, true);
        }
        g.DrawLine(pen, anchor, end);
    }
}

sealed class RectShape(Point start, Color color, float width) : Shape(color, width)
{
    readonly Point anchor = start;
    Point end = start;

    Rectangle Rect => Geo.FromPoints(anchor, end);
    public override bool IsEmpty => Rect.Width == 0 || Rect.Height == 0;
    public override Rectangle Bounds => Pad(Rect);

    public override Rectangle Extend(Point p)
    {
        var before = Bounds;
        end = p;
        return Rectangle.Union(before, Bounds);
    }

    public override void Draw(Graphics g)
    {
        using var pen = MakePen();
        pen.LineJoin = LineJoin.Miter;
        g.DrawRectangle(pen, Rect);
    }
}

sealed class PixelateShape(Point start, Bitmap source) : Shape(Color.Empty, 0)
{
    const int Block = 12;
    readonly Point anchor = start;
    Point end = start;
    Bitmap? cache;
    Rectangle cacheRect;

    Rectangle Rect => Rectangle.Intersect(Geo.FromPoints(anchor, end), new Rectangle(Point.Empty, source.Size));
    public override bool IsEmpty => Rect.Width < 2 || Rect.Height < 2;
    public override Rectangle Bounds => Pad(Rect);

    public override Rectangle Extend(Point p)
    {
        var before = Bounds;
        end = p;
        return Rectangle.Union(before, Bounds);
    }

    public override void Draw(Graphics g)
    {
        var r = Rect;
        if (IsEmpty) return;
        if (cache is null || cacheRect != r)
        {
            cache?.Dispose();
            cache = Downscale(r);
            cacheRect = r;
        }
        var state = g.Save();
        g.InterpolationMode = InterpolationMode.NearestNeighbor;
        g.PixelOffsetMode = PixelOffsetMode.Half;
        g.DrawImage(cache, r, new Rectangle(Point.Empty, cache.Size), GraphicsUnit.Pixel);
        g.Restore(state);
    }

    Bitmap Downscale(Rectangle r)
    {
        var small = new Bitmap(Math.Max(1, r.Width / Block), Math.Max(1, r.Height / Block));
        using var g = Graphics.FromImage(small);
        g.InterpolationMode = InterpolationMode.HighQualityBilinear;
        g.DrawImage(source, new Rectangle(Point.Empty, small.Size), r, GraphicsUnit.Pixel);
        return small;
    }

    public override void Dispose() => cache?.Dispose();
}

sealed class TextShape(string text, Font font, Color color, Point location) : Shape(color, 0)
{
    // Font is owned by this shape.
    public override Rectangle Bounds
    {
        get
        {
            var size = TextRenderer.MeasureText(text, font);
            return new Rectangle(location.X - 4, location.Y - 4, size.Width + 16, size.Height + 16);
        }
    }

    public override void Draw(Graphics g)
    {
        using var brush = new SolidBrush(Color);
        // GDI+ text, not TextRenderer: GDI writes zero alpha into 32bpp bitmaps, which would punch holes in the saved PNG.
        g.DrawString(text, font, brush, location, StringFormat.GenericTypographic);
    }

    public override void Dispose() => font.Dispose();
}
