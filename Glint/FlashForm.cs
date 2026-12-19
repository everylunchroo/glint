namespace Glint;

// A white blink over a monitor after a full-screen capture. Never takes focus and lets clicks through.
sealed class FlashForm : Form
{
    const double Length = 0.32;
    const double Peak = 0.45;
    const int WS_EX_TRANSPARENT = 0x20, WS_EX_TOOLWINDOW = 0x80, WS_EX_NOACTIVATE = 0x08000000;

    readonly System.Windows.Forms.Timer timer = new() { Interval = 15 };
    readonly double start = Anim.Now;

    FlashForm(Rectangle bounds)
    {
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        ShowInTaskbar = false;
        TopMost = true;
        AutoScaleMode = AutoScaleMode.None;
        BackColor = Color.White;
        Bounds = bounds;
        Opacity = Peak;
        timer.Tick += (_, _) => Step();
    }

    public static void Blink(Rectangle bounds)
    {
        var flash = new FlashForm(bounds);
        flash.Show();
        flash.timer.Start();
    }

    protected override bool ShowWithoutActivation => true;

    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ExStyle |= WS_EX_TRANSPARENT | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE;
            return cp;
        }
    }

    void Step()
    {
        float t = Anim.Progress(start, Anim.Now, Length);
        Opacity = Peak * (1 - Anim.OutCubic(t));
        if (t >= 1) Close();
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        timer.Dispose();
        base.OnFormClosed(e);
    }
}
