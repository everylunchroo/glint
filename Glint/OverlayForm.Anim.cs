namespace Glint;

// Opening fade, closing fade, the capture flash, handle pop and the toolbar's animations, on one frame timer
// that runs only while something is moving.
sealed partial class OverlayForm
{
    const double OpenLength = 0.16, CloseLength = 0.14, FlashLength = 0.28, FlashLead = 0.1;
    const float FullOpacity = 0.999f; // never 1.0: dropping WS_EX_LAYERED mid-session recreates the surface and flashes

    readonly System.Windows.Forms.Timer frame = new() { Interval = 15 };
    double lastFrame;
    double shownAt = double.PositiveInfinity, fadeFrom = double.PositiveInfinity, flashAt = double.NegativeInfinity;
    bool closing, barShown;
    int hotHandle = -1;
    float handleGrow;

    void StartAnimating()
    {
        if (frame.Enabled) return;
        lastFrame = Anim.Now;
        frame.Start();
    }

    void OnFrame(object? sender, EventArgs e)
    {
        double now = Anim.Now;
        float dt = (float)Math.Min(0.05, now - lastFrame);
        lastFrame = now;
        bool more = TickBar(dt, now) | TickHandle(dt) | TickFlash(now) | TickWindow(now);
        if (!more) frame.Stop();
    }

    // Fades in after showing, and out when closing; closes the form when the fade-out ends.
    bool TickWindow(double now)
    {
        if (now < fadeFrom)
        {
            float t = Anim.Progress(shownAt, now, OpenLength);
            SetOpacity(FullOpacity * Anim.OutCubic(t));
            return t < 1 || fadeFrom < double.PositiveInfinity;
        }
        float k = Anim.Progress(fadeFrom, now, CloseLength);
        SetOpacity(FullOpacity * (1 - k) * (1 - k));
        if (k < 1) return true;
        frame.Stop();
        Close();
        return false;
    }

    void SetOpacity(double value)
    {
        if (Math.Abs(Opacity - value) > 0.001) Opacity = value;
    }

    // Starts the closing animation; with flash, the selection blinks white first, like a shutter.
    void BeginClose(bool flash)
    {
        closing = true;
        double now = Anim.Now;
        if (flash) flashAt = now;
        fadeFrom = now + (flash ? FlashLead : 0);
        Cursor = Cursors.Default;
        StartAnimating();
    }

    float FlashLevel(double now)
    {
        float t = Anim.Progress(flashAt, now, FlashLength);
        if (double.IsNegativeInfinity(flashAt) || t >= 1) return 0;
        return t < 0.15f ? t / 0.15f : 1 - Anim.OutCubic((t - 0.15f) / 0.85f);
    }

    bool TickFlash(double now)
    {
        if (double.IsNegativeInfinity(flashAt)) return false;
        Invalidate(sel);
        return now - flashAt < FlashLength;
    }

    bool TickBar(float dt, double now)
    {
        if (!BarVisible) return false;
        var before = bar.PaintBounds;
        bool more = bar.Tick(dt, now);
        Invalidate(Rectangle.Union(before, bar.PaintBounds));
        return more;
    }

    // Called from Changed(): the bar slides in whenever it (re)appears.
    void SyncBar()
    {
        bool shown = BarVisible;
        if (shown && !barShown)
        {
            bar.Reveal();
            StartAnimating();
        }
        if (!shown && barShown) bar.PointerLeave();
        barShown = shown;
    }

    void SetHotHandle(int handle)
    {
        if (handle == hotHandle) return;
        if (hotHandle >= 0) InvalidateHandle(hotHandle);
        hotHandle = handle;
        handleGrow = 0;
        if (handle >= 0) StartAnimating();
    }

    bool TickHandle(float dt)
    {
        if (hotHandle < 0 || handleGrow == 1) return false;
        handleGrow = Anim.Approach(handleGrow, 1, dt, 22);
        InvalidateHandle(hotHandle);
        return handleGrow < 1;
    }

    void InvalidateHandle(int index)
    {
        if (!hasSel) return;
        var p = Geo.Handles(sel)[index];
        int r = FrameReach;
        Invalidate(new Rectangle(p.X - r, p.Y - r, 2 * r, 2 * r));
    }
}
