namespace Glint;

static class Geo
{
    // Handle order: TL, T, TR, R, BR, B, BL, L. Each entry says which edges that handle moves.
    static readonly (bool L, bool T, bool R, bool B)[] Edges =
    [
        (true, true, false, false), (false, true, false, false), (false, true, true, false), (false, false, true, false),
        (false, false, true, true), (false, false, false, true), (true, false, false, true), (true, false, false, false),
    ];

    public static Rectangle FromPoints(Point a, Point b) =>
        Rectangle.FromLTRB(Math.Min(a.X, b.X), Math.Min(a.Y, b.Y), Math.Max(a.X, b.X), Math.Max(a.Y, b.Y));

    public static Point[] Handles(Rectangle r)
    {
        int cx = r.Left + r.Width / 2, cy = r.Top + r.Height / 2;
        return
        [
            new(r.Left, r.Top), new(cx, r.Top), new(r.Right, r.Top), new(r.Right, cy),
            new(r.Right, r.Bottom), new(cx, r.Bottom), new(r.Left, r.Bottom), new(r.Left, cy),
        ];
    }

    public static int HitHandle(Rectangle r, Point p, int tolerance)
    {
        var handles = Handles(r);
        for (int i = 0; i < handles.Length; i++)
        {
            if (Math.Abs(p.X - handles[i].X) <= tolerance && Math.Abs(p.Y - handles[i].Y) <= tolerance)
                return i;
        }
        return -1;
    }

    public static Rectangle Resize(Rectangle r, int handle, int dx, int dy)
    {
        var e = Edges[handle];
        var a = new Point(r.Left + (e.L ? dx : 0), r.Top + (e.T ? dy : 0));
        var b = new Point(r.Right + (e.R ? dx : 0), r.Bottom + (e.B ? dy : 0));
        return FromPoints(a, b);
    }

    public static Rectangle MoveWithin(Rectangle r, int dx, int dy, Rectangle bounds)
    {
        int x = Math.Clamp(r.X + dx, bounds.Left, Math.Max(bounds.Left, bounds.Right - r.Width));
        int y = Math.Clamp(r.Y + dy, bounds.Top, Math.Max(bounds.Top, bounds.Bottom - r.Height));
        return new Rectangle(x, y, r.Width, r.Height);
    }

    public static Rectangle[] Edges4(Rectangle r, int thickness)
    {
        if (r.IsEmpty) return [];
        return
        [
            new(r.Left - thickness, r.Top - thickness, r.Width + 2 * thickness, 2 * thickness),
            new(r.Left - thickness, r.Bottom - thickness, r.Width + 2 * thickness, 2 * thickness),
            new(r.Left - thickness, r.Top - thickness, 2 * thickness, r.Height + 2 * thickness),
            new(r.Right - thickness, r.Top - thickness, 2 * thickness, r.Height + 2 * thickness),
        ];
    }
}
