namespace Glint;

enum BarCmd { Tool, Color, Undo, Ocr, Save, Copy, Close }

enum Glyph { Pen, Marker, Line, Arrow, Rect, Text, Pixelate, Color, Undo, Ocr, Save, Copy, Close }

// Custom-drawn, animated and DPI-scaled for whichever monitor the selection sits on.
sealed partial class Toolbar : IDisposable
{
    public sealed record Item(BarCmd Cmd, Glyph Icon, string Hint, Tool Tool = Tool.None);

    public static readonly object Blank = new(); // a click on the bar that hit no button

    public static readonly Color[] Palette =
    [
        Color.FromArgb(237, 66, 69), Color.FromArgb(250, 136, 46), Color.FromArgb(254, 231, 92),
        Color.FromArgb(87, 242, 135), Color.FromArgb(32, 201, 195), Theme.Accent,
        Color.FromArgb(235, 69, 158), Color.FromArgb(155, 89, 182), Color.White, Color.Black,
    ];

    static readonly Item Pen = new(BarCmd.Tool, Glyph.Pen, "Pen (P)", Tool.Pen);
    static readonly Item Marker = new(BarCmd.Tool, Glyph.Marker, "Marker (M)", Tool.Marker);
    static readonly Item Line = new(BarCmd.Tool, Glyph.Line, "Line (L)", Tool.Line);
    static readonly Item Arrow = new(BarCmd.Tool, Glyph.Arrow, "Arrow (A)", Tool.Arrow);
    static readonly Item Rect = new(BarCmd.Tool, Glyph.Rect, "Rectangle (R)", Tool.Rect);

    // Tools that share one button: it shows the last one used, and hovering it drops the rest down underneath.
    static readonly Item[][] Groups = [[Pen, Marker], [Line, Arrow, Rect]];

    static readonly Item[] Fixed =
    [
        new(BarCmd.Tool, Glyph.Text, "Text (T) · Enter to finish", Tool.Text),
        new(BarCmd.Tool, Glyph.Pixelate, "Pixelate (B)", Tool.Pixelate),
        new(BarCmd.Color, Glyph.Color, "Color"),
        new(BarCmd.Undo, Glyph.Undo, "Undo (Ctrl+Z)"),
        new(BarCmd.Ocr, Glyph.Ocr, "Copy text from image (Ctrl+T)"),
        new(BarCmd.Save, Glyph.Save, "Save as (Ctrl+S)"),
        new(BarCmd.Copy, Glyph.Copy, "Copy (Ctrl+C, Enter, double-click)"),
        new(BarCmd.Close, Glyph.Close, "Close (Esc)"),
    ];

    // Row positions followed by a divider: tools | color | undo | output.
    static readonly int[] DividerAfter = [3, 4, 5];

    readonly Item[] heads = [Pen, Line]; // group g's button sits at row position g
    readonly List<(Item Item, Rectangle Rect)> buttons = [];
    readonly List<(Item Item, Rectangle Rect)> flyItems = [];
    readonly List<(Color Color, Rectangle Rect)> swatches = [];
    readonly List<int> dividers = [];
    readonly Dictionary<object, Fx> fx = [];
    float scale = -1;
    Font textFont = null!;
    object? hot, down;
    int flyGroup = -1; // group whose drop-down is showing or fading out
    bool flyWanted, paletteOpen;
    float flyT, paletteT, appearT;

    public Toolbar() => SetScale(1);

    public Rectangle Bounds { get; private set; }
    public Rectangle Monitor { get; private set; }
    public Rectangle PaletteRect { get; private set; }
    public Rectangle FlyRect { get; private set; }
    public Font TextFont => textFont;
    public string? HoverHint => hot is Item item ? item.Hint : null;
    bool FlyAbove => FlyRect.Bottom <= Bounds.Top;

    public bool PaletteOpen
    {
        get => paletteOpen;
        set => paletteOpen = value;
    }

    public Rectangle HintRect
    {
        get
        {
            int h = textFont.Height + Px(12), gap = Px(8);
            int top = Bounds.Top, bottom = Bounds.Bottom;
            if (paletteOpen) (top, bottom) = (Math.Min(top, PaletteRect.Top), Math.Max(bottom, PaletteRect.Bottom));
            if (flyGroup >= 0 && FlyAbove) top = Math.Min(top, FlyRect.Top);
            int y = top - gap - h >= Monitor.Top ? top - gap - h : bottom + gap;
            return new Rectangle(Bounds.X, y, Bounds.Width, h);
        }
    }

    // Everything the bar may paint, with room for its shadow and slide-in.
    public Rectangle PaintBounds
    {
        get
        {
            var r = Rectangle.Union(Bounds, HintRect);
            if (paletteOpen || paletteT > 0) r = Rectangle.Union(r, PaletteRect);
            if (flyGroup >= 0) r = Rectangle.Union(r, FlyRect);
            return Rectangle.Inflate(r, Px(14), Px(14));
        }
    }

    int Px(float v) => (int)Math.Round(v * scale);
    float F(float v) => v * scale;

    void SetScale(float s)
    {
        if (Math.Abs(s - scale) < 0.01f) return;
        scale = s;
        textFont?.Dispose();
        textFont = new Font("Segoe UI", 13 * s, GraphicsUnit.Pixel);
    }

    Fx FxOf(object key)
    {
        if (!fx.TryGetValue(key, out var f)) fx[key] = f = new Fx();
        return f;
    }

    // ---- layout ----

    public void Layout(Rectangle sel, Rectangle monitor, float newScale)
    {
        SetScale(newScale);
        Monitor = monitor;
        Item[] row = [heads[0], heads[1], .. Fixed];
        int b = Px(34), pad = Px(5), gap = Px(9), margin = Px(10);
        int width = row.Length * b + DividerAfter.Length * gap + 2 * pad, height = b + 2 * pad;
        int x = Math.Clamp(sel.Right - width, monitor.Left + margin, Math.Max(monitor.Left + margin, monitor.Right - width - margin));
        int y = sel.Bottom + margin;
        if (y + height > monitor.Bottom - margin) y = sel.Top - margin - height;
        if (y < monitor.Top + margin) y = Math.Min(sel.Bottom, monitor.Bottom) - margin - height; // no room outside: go inside
        Bounds = new Rectangle(x, y, width, height);

        buttons.Clear();
        dividers.Clear();
        int cx = x + pad;
        for (int i = 0; i < row.Length; i++)
        {
            buttons.Add((row[i], new Rectangle(cx, y + pad, b, b)));
            cx += b;
            if (!DividerAfter.Contains(i)) continue;
            dividers.Add(cx + gap / 2);
            cx += gap;
        }
        LayoutFlyout();
        LayoutPalette();
    }

    void LayoutFlyout()
    {
        flyItems.Clear();
        FlyRect = Rectangle.Empty;
        if (flyGroup < 0) return;
        var head = buttons[flyGroup].Rect;
        var others = Groups[flyGroup].Where(i => i != heads[flyGroup]).ToArray();
        int pad = Px(5), gap = Px(6), h = others.Length * head.Height + 2 * pad;
        int y = Bounds.Bottom + gap;
        if (y + h > Monitor.Bottom) y = Bounds.Top - gap - h; // no room underneath: open upward
        FlyRect = new Rectangle(head.X - pad, y, head.Width + 2 * pad, h);
        for (int i = 0; i < others.Length; i++)
            flyItems.Add((others[i], new Rectangle(head.X, y + pad + i * head.Height, head.Width, head.Height)));
    }

    void LayoutPalette()
    {
        int s = Px(24), gap = Px(8), pad = Px(9), margin = Px(8);
        int width = Palette.Length * (s + gap) - gap + 2 * pad, height = s + 2 * pad;
        var anchor = buttons.First(b => b.Item.Cmd == BarCmd.Color).Rect;
        int x = Math.Clamp(anchor.X + anchor.Width / 2 - width / 2, Monitor.Left + margin,
            Math.Max(Monitor.Left + margin, Monitor.Right - width - margin));
        int y = Bounds.Top - margin - height;
        if (y < Monitor.Top) y = Bounds.Bottom + margin;
        PaletteRect = new Rectangle(x, y, width, height);
        swatches.Clear();
        for (int i = 0; i < Palette.Length; i++)
            swatches.Add((Palette[i], new Rectangle(x + pad + i * (s + gap), y + pad, s, s)));
    }

    // ---- input ----

    public object? HitTest(Point p)
    {
        if (paletteOpen)
        {
            foreach (var (color, rect) in swatches)
                if (Rectangle.Inflate(rect, Px(4), Px(4)).Contains(p)) return color;
            if (PaletteRect.Contains(p)) return Blank;
        }
        if (flyWanted)
        {
            foreach (var (item, rect) in flyItems)
                if (rect.Contains(p)) return item;
            if (FlyRect.Contains(p)) return Blank;
        }
        foreach (var (item, rect) in buttons)
            if (rect.Contains(p)) return item;
        return Bounds.Contains(p) ? Blank : null;
    }

    public void PointerMove(Point p)
    {
        var hit = HitTest(p);
        SetHot(hit is Item or Color ? hit : null);
        int group = hot is Item item ? Array.IndexOf(heads, item) : -1;
        if (group >= 0) OpenFlyout(group);
        else if (flyWanted && !KeepOpenZone().Contains(p)) flyWanted = false;
    }

    public void PointerLeave()
    {
        SetHot(null);
        flyWanted = false;
    }

    // The head button, the drop-down and the gap between them keep it open.
    Rectangle KeepOpenZone() => flyGroup < 0 ? Rectangle.Empty : Rectangle.Union(buttons[flyGroup].Rect, FlyRect);

    void OpenFlyout(int group)
    {
        if (flyGroup != group)
        {
            flyGroup = group;
            flyT = 0;
            LayoutFlyout();
        }
        flyWanted = true;
    }

    void SetHot(object? target)
    {
        if (Equals(hot, target)) return;
        if (hot is not null) FxOf(hot).Hovered = false;
        hot = target;
        if (hot is not null) FxOf(hot).Hovered = true;
    }

    public void Press(object target, double now)
    {
        down = target is Item or Color ? target : null;
        if (down is null) return;
        var f = FxOf(down);
        f.Pressed = true;
        f.PressedAt = now;
    }

    // True when the release lands on what was pressed: that is a click.
    public bool Release(object? target, double now)
    {
        var was = down;
        down = null;
        if (was is null) return false;
        var f = FxOf(was);
        f.Pressed = false;
        if (!Equals(was, target)) return false;
        f.ClickedAt = now;
        return true;
    }

    // A tool picked from a drop-down (or by its key) becomes its group's button.
    public void ShowTool(Tool tool)
    {
        for (int g = 0; g < Groups.Length; g++)
        {
            var item = Groups[g].FirstOrDefault(i => i.Tool == tool);
            if (item is null || heads[g] == item) continue;
            heads[g] = item;
            flyWanted = false;
            flyGroup = -1;
            flyT = 0;
        }
    }

    // Restarts the slide-in, for when the bar (re)appears.
    public void Reveal() => appearT = 0;

    // Advances every animation; true while anything is still moving.
    public bool Tick(float dt, double now)
    {
        bool busy = false;
        foreach (var f in fx.Values) busy |= f.Tick(dt, now);
        appearT = Anim.Approach(appearT, 1, dt, 13);
        flyT = Anim.Approach(flyT, flyWanted ? 1 : 0, dt, flyWanted ? 18 : 26);
        paletteT = Anim.Approach(paletteT, paletteOpen ? 1 : 0, dt, 18);
        if (flyT == 0 && !flyWanted && flyGroup >= 0)
        {
            flyGroup = -1;
            LayoutFlyout();
        }
        return busy || appearT < 1 || flyT != (flyWanted ? 1 : 0) || paletteT != (paletteOpen ? 1 : 0);
    }

    public void Dispose() => textFont.Dispose();
}
