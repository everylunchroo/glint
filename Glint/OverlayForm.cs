using System.Drawing.Imaging;

namespace Glint;

enum OverlayAction { None, Copy, SaveAs, Ocr }

sealed record OverlayResult(OverlayAction Action, Bitmap? Image, Rectangle ScreenRect);

// One window over the whole virtual desktop, in physical pixels, drawn 1:1 from the frozen capture.
// Spanning mixed-DPI monitors in one PMv2 window is what keeps cross-monitor selections aligned and sharp.
sealed partial class OverlayForm : Form
{
    enum DragMode { None, Select, Move, Resize, Draw }

    const int MinSelection = 3;

    static readonly Dictionary<Keys, Tool> ToolKeys = new()
    {
        [Keys.P] = Tool.Pen, [Keys.L] = Tool.Line, [Keys.A] = Tool.Arrow, [Keys.R] = Tool.Rect,
        [Keys.M] = Tool.Marker, [Keys.T] = Tool.Text, [Keys.B] = Tool.Pixelate,
    };

    readonly Bitmap shot;
    readonly Bitmap dimmed;
    readonly Point origin;
    readonly List<Shape> shapes = [];
    readonly Toolbar bar = new();

    Rectangle sel;
    bool hasSel;
    DragMode drag;
    Point dragStart;
    Rectangle dragFrom;
    int dragHandle = -1;
    Shape? current;
    Tool tool;
    Color color = Settings.LoadPenColor(Toolbar.Palette[0]);
    float penWidth;
    float scale;
    TextBox? textBox;
    object? barDown;

    public OverlayResult Result { get; private set; } = new(OverlayAction.None, null, Rectangle.Empty);

    public OverlayForm(Bitmap shot, Point origin)
    {
        this.shot = shot;
        this.origin = origin;
        dimmed = Dim(shot);
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        ShowInTaskbar = false;
        TopMost = true;
        AutoScaleMode = AutoScaleMode.None;
        DoubleBuffered = true;
        Cursor = Cursors.Cross;
        Bounds = new Rectangle(origin, shot.Size);
        scale = Native.ScaleAt(MousePosition);
        penWidth = MathF.Round(3 * scale);
        Opacity = 0; // faded in by OnFrame once shown
        frame.Tick += OnFrame;
    }

    bool HasArea => hasSel && sel.Width >= MinSelection && sel.Height >= MinSelection;
    bool BarVisible => HasArea && drag != DragMode.Select;
    int HandleTolerance => (int)(7 * scale);
    float TextSize => 10 + penWidth * 3;

    Rectangle ToClient(Rectangle screen) => new(screen.X - origin.X, screen.Y - origin.Y, screen.Width, screen.Height);

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        Native.SetWindowPos(Handle, Native.HWND_TOPMOST, origin.X, origin.Y, shot.Width, shot.Height, Native.SWP_SHOWWINDOW);
        Native.ForceForeground(Handle);
        Activate();
        shownAt = Anim.Now;
        StartAnimating();
    }

    protected override void WndProc(ref Message m)
    {
        // Letting WinForms rescale on WM_DPICHANGED is exactly the "capture is offset/blurry on my second monitor" bug.
        if (m.Msg == Native.WM_DPICHANGED)
        {
            m.Result = IntPtr.Zero;
            return;
        }
        if (m.Msg == Native.WM_PAINT) paintRects = Native.GetUpdateRects(Handle);
        base.WndProc(ref m);
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        frame.Dispose();
        dimmed.Dispose();
        foreach (var s in shapes) s.Dispose();
        current?.Dispose();
        bar.Dispose();
        base.OnFormClosed(e);
    }

    // ---- mouse ----

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (closing) return;
        CommitText();
        if (e.Button == MouseButtons.Right)
        {
            if (drag == DragMode.None) Finish(OverlayAction.None);
            else CancelDrag();
            return;
        }
        if (e.Button != MouseButtons.Left) return;
        if (BarVisible && bar.HitTest(e.Location) is { } hit)
        {
            barDown = hit; // acts on release, so press and hold can animate first
            bar.Press(hit, Anim.Now);
            StartAnimating();
            return;
        }
        dragStart = e.Location;
        dragFrom = sel;
        dragHandle = HasArea ? Geo.HitHandle(sel, e.Location, HandleTolerance) : -1;
        if (dragHandle >= 0) drag = DragMode.Resize;
        else if (HasArea && sel.Contains(e.Location)) BeginInside(e.Location);
        else if (tool == Tool.None || !HasArea) StartSelection(e.Location);
        Changed();
    }

    void BeginInside(Point p)
    {
        if (tool == Tool.None)
        {
            drag = DragMode.Move;
            return;
        }
        if (tool == Tool.Text)
        {
            BeginText(p);
            return;
        }
        current = Shape.Create(tool, p, color, penWidth, shot);
        drag = current is null ? DragMode.None : DragMode.Draw;
    }

    void StartSelection(Point p)
    {
        ClearShapes();
        hasSel = true;
        sel = new Rectangle(p, Size.Empty);
        drag = DragMode.Select;
    }

    void ClearShapes()
    {
        foreach (var s in shapes) s.Dispose();
        shapes.Clear();
    }

    void CancelDrag()
    {
        if (drag == DragMode.Draw)
        {
            Invalidate(current?.Bounds ?? Rectangle.Empty);
            current?.Dispose();
            current = null;
        }
        else if (drag == DragMode.Select) hasSel = false;
        else sel = dragFrom;
        drag = DragMode.None;
        Changed();
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (closing) return;
        var p = ClampToClient(e.Location);
        switch (drag)
        {
            case DragMode.Select:
                sel = Geo.FromPoints(dragStart, p);
                break;
            case DragMode.Move:
                sel = Geo.MoveWithin(dragFrom, p.X - dragStart.X, p.Y - dragStart.Y, ClientRectangle);
                break;
            case DragMode.Resize:
                sel = Rectangle.Intersect(Geo.Resize(dragFrom, dragHandle, p.X - dragStart.X, p.Y - dragStart.Y), ClientRectangle);
                break;
            case DragMode.Draw:
                Invalidate(current!.Extend(p));
                return;
            default:
                Hover(e.Location);
                return;
        }
        Changed();
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (closing || e.Button != MouseButtons.Left) return;
        if (barDown is { } pressed)
        {
            barDown = null;
            bool click = bar.Release(BarVisible ? bar.HitTest(e.Location) : null, Anim.Now);
            StartAnimating();
            if (click) OnBar(pressed);
            return;
        }
        if (drag == DragMode.None) return;
        if (drag == DragMode.Draw && current is { } shape)
        {
            Invalidate(shape.End(ClampToClient(e.Location)));
            if (shape.IsEmpty) shape.Dispose();
            else shapes.Add(shape);
            current = null;
        }
        if (drag == DragMode.Select && !HasArea) hasSel = false;
        drag = DragMode.None;
        Changed();
    }

    Point ClampToClient(Point p) => new(Math.Clamp(p.X, 0, ClientSize.Width), Math.Clamp(p.Y, 0, ClientSize.Height));

    protected override void OnMouseDoubleClick(MouseEventArgs e)
    {
        base.OnMouseDoubleClick(e);
        if (closing) return;
        bool onBar = BarVisible && bar.HitTest(e.Location) is not null;
        if (e.Button == MouseButtons.Left && tool == Tool.None && HasArea && !onBar && sel.Contains(e.Location))
            Finish(OverlayAction.Copy);
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        if (closing || tool == Tool.None) return;
        penWidth = Math.Clamp(penWidth + Math.Sign(e.Delta) * MathF.Max(1, MathF.Round(scale)), 1, 60);
        Changed();
    }

    void Hover(Point p)
    {
        if (BarVisible)
        {
            bar.PointerMove(p);
            StartAnimating();
        }
        SetHotHandle(HasArea && tool == Tool.None ? Geo.HitHandle(sel, p, HandleTolerance) : -1);
        var cursor = CursorAt(p);
        if (Cursor != cursor) Cursor = cursor;
    }

    Cursor CursorAt(Point p)
    {
        if (BarVisible && bar.HitTest(p) is not null) return Cursors.Hand;
        if (!HasArea) return Cursors.Cross;
        return Geo.HitHandle(sel, p, HandleTolerance) switch
        {
            0 or 4 => Cursors.SizeNWSE,
            2 or 6 => Cursors.SizeNESW,
            1 or 5 => Cursors.SizeNS,
            3 or 7 => Cursors.SizeWE,
            _ when !sel.Contains(p) => tool == Tool.None ? Cursors.Cross : Cursors.Default,
            _ => tool switch { Tool.None => Cursors.SizeAll, Tool.Text => Cursors.IBeam, _ => Cursors.Cross },
        };
    }

    // ---- toolbar & keys ----

    void OnBar(object hit)
    {
        if (hit is Color c)
        {
            color = c;
            Settings.SavePenColor(c); // the next capture starts with it
            bar.PaletteOpen = false;
            Changed();
            return;
        }
        if (hit is not Toolbar.Item item) return;
        switch (item.Cmd)
        {
            case BarCmd.Tool: SetTool(tool == item.Tool ? Tool.None : item.Tool); break;
            case BarCmd.Color: bar.PaletteOpen = !bar.PaletteOpen; StartAnimating(); Changed(); break;
            case BarCmd.Undo: Undo(); break;
            case BarCmd.Ocr: Finish(OverlayAction.Ocr); break;
            case BarCmd.Save: Finish(OverlayAction.SaveAs); break;
            case BarCmd.Copy: Finish(OverlayAction.Copy); break;
            case BarCmd.Close: Finish(OverlayAction.None); break;
        }
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (closing) return true;
        if (textBox is not null)
        {
            // Enter (or Esc) finishes the text; Shift+Enter still starts a new line.
            if (keyData is not (Keys.Escape or Keys.Enter)) return base.ProcessCmdKey(ref msg, keyData);
            CommitText();
            return true;
        }
        return HandleKey(keyData) || base.ProcessCmdKey(ref msg, keyData);
    }

    bool HandleKey(Keys key)
    {
        switch (key)
        {
            case Keys.Escape: Finish(OverlayAction.None); return true;
            case Keys.Enter or (Keys.Control | Keys.C): Finish(OverlayAction.Copy); return true;
            case Keys.Control | Keys.S: Finish(OverlayAction.SaveAs); return true;
            case Keys.Control | Keys.T: Finish(OverlayAction.Ocr); return true;
            case Keys.Control | Keys.Z: Undo(); return true;
            case Keys.Control | Keys.A: SelectMonitor(); return true;
        }
        if (!HasArea || drag != DragMode.None) return false;
        if (ToolKeys.TryGetValue(key, out var t))
        {
            SetTool(tool == t ? Tool.None : t);
            return true;
        }
        return Nudge(key);
    }

    bool Nudge(Keys key)
    {
        int step = (key & Keys.Shift) != 0 ? 10 : 1;
        var (dx, dy) = (key & Keys.KeyCode) switch
        {
            Keys.Left => (-step, 0),
            Keys.Right => (step, 0),
            Keys.Up => (0, -step),
            Keys.Down => (0, step),
            _ => (0, 0),
        };
        if (dx == 0 && dy == 0) return false;
        sel = Geo.MoveWithin(sel, dx, dy, ClientRectangle);
        Changed();
        return true;
    }

    void SelectMonitor()
    {
        ClearShapes();
        sel = Rectangle.Intersect(ToClient(Screen.FromPoint(MousePosition).Bounds), ClientRectangle);
        hasSel = true;
        drag = DragMode.None;
        Changed();
    }

    void SetTool(Tool t)
    {
        tool = t;
        bar.ShowTool(t);
        bar.PaletteOpen = false;
        Changed();
    }

    void Undo()
    {
        if (shapes.Count == 0) return;
        var last = shapes[^1];
        shapes.RemoveAt(shapes.Count - 1);
        Invalidate(last.Bounds);
        last.Dispose();
    }

    // ---- text tool ----

    void BeginText(Point p)
    {
        var font = new Font("Segoe UI", TextSize, FontStyle.Regular, GraphicsUnit.Pixel);
        var tb = new TextBox
        {
            Multiline = true,
            BorderStyle = BorderStyle.None,
            Font = font,
            ForeColor = color,
            BackColor = color.GetBrightness() > 0.6f ? Color.FromArgb(40, 40, 40) : Color.White,
            Location = p,
            Size = new Size((int)(TextSize * 4), font.Height + 8),
        };
        tb.TextChanged += (_, _) => FitText(tb);
        tb.Move += (_, _) => Invalidate(TextOutline(tb.Bounds));
        tb.LostFocus += (_, _) => CommitText();
        textBox = tb;
        Controls.Add(tb);
        tb.Focus();
    }

    void FitText(TextBox tb)
    {
        var size = TextRenderer.MeasureText(tb.Text + "W", tb.Font);
        Invalidate(TextOutline(tb.Bounds));
        tb.Size = new Size(Math.Max(tb.Width, size.Width + 10), size.Height + 8);
        Invalidate(TextOutline(tb.Bounds));
    }

    void CommitText()
    {
        if (textBox is not { } tb) return;
        textBox = null; // before Remove: removing the box raises LostFocus, which re-enters here
        if (!string.IsNullOrWhiteSpace(tb.Text))
            shapes.Add(new TextShape(tb.Text, (Font)tb.Font.Clone(), tb.ForeColor, new Point(tb.Left + 2, tb.Top + 2)));
        var area = tb.Bounds;
        var font = tb.Font;
        Controls.Remove(tb);
        tb.Dispose();
        font.Dispose();
        Invalidate(TextOutline(area));
        Focus();
    }

    // ---- output ----

    void Finish(OverlayAction action)
    {
        if (closing) return;
        CommitText();
        if (action != OverlayAction.None && !HasArea) return;
        var image = action is OverlayAction.None ? null : Render(); // rendered now: the flash must not end up in it
        var screenSel = new Rectangle(sel.X + origin.X, sel.Y + origin.Y, sel.Width, sel.Height);
        Result = new OverlayResult(action, image, screenSel);
        BeginClose(flash: image is not null);
    }

    Bitmap Render()
    {
        var bmp = new Bitmap(sel.Width, sel.Height, PixelFormat.Format32bppArgb);
        using var g = Graphics.FromImage(bmp);
        g.DrawImage(shot, new Rectangle(Point.Empty, sel.Size), sel, GraphicsUnit.Pixel);
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
        g.TranslateTransform(-sel.X, -sel.Y);
        foreach (var s in shapes) s.Draw(g);
        return bmp;
    }

    static Bitmap Dim(Bitmap src)
    {
        var b = new Bitmap(src.Width, src.Height, PixelFormat.Format32bppPArgb);
        using var g = Graphics.FromImage(b);
        var all = new Rectangle(Point.Empty, src.Size);
        g.CompositingMode = System.Drawing.Drawing2D.CompositingMode.SourceCopy;
        g.DrawImage(src, all, all, GraphicsUnit.Pixel);
        g.CompositingMode = System.Drawing.Drawing2D.CompositingMode.SourceOver;
        using var shade = new SolidBrush(Color.FromArgb(115, 0, 0, 0));
        g.FillRectangle(shade, all);
        return b;
    }
}
