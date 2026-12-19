using System.Diagnostics;

namespace Glint;

sealed class TrayApp : ApplicationContext
{
    const int DelayMs = 3000;
    const int MenuCloseMs = 250; // let the tray menu fade before freezing the screen

    readonly NotifyIcon tray;
    readonly KeyboardHook hook;
    readonly Control ui = new();
    HistoryForm? history;
    string? lastPath;
    bool busy;

    public TrayApp()
    {
        _ = ui.Handle; // marshal hook events onto the message loop instead of running them inside the hook callback
        tray = new NotifyIcon
        {
            Icon = AppIcon.Get(),
            Text = "Glint · Delete or PrtSc to capture",
            Visible = true,
            ContextMenuStrip = BuildMenu(),
        };
        tray.MouseClick += (_, e) =>
        {
            if (e.Button == MouseButtons.Left) Run(() => CaptureRegionAsync(0));
        };
        tray.BalloonTipClicked += (_, _) =>
        {
            if (lastPath is not null) Shell(lastPath);
        };
        hook = new KeyboardHook();
        hook.PrintScreen += mods => ui.BeginInvoke(() => OnPrintScreen(mods));
    }

    ContextMenuStrip BuildMenu()
    {
        var menu = new ContextMenuStrip();
        Add(menu, "Capture region", "Del / PrtSc", () => Run(() => CaptureRegionAsync(MenuCloseMs)));
        Add(menu, $"Capture region in {DelayMs / 1000}s", "Ctrl+PrtSc", () => Run(() => CaptureRegionAsync(DelayMs)));
        Add(menu, "Capture screen", "Shift+PrtSc", () => Run(() => CaptureScreenAsync(MenuCloseMs)));
        menu.Items.Add(new ToolStripSeparator());
        Add(menu, "History…", null, ShowHistory);
        Add(menu, "Open folder", null, () => Shell(EnsureFolder()));
        menu.Items.Add(new ToolStripSeparator());
        Add(menu, "Exit", null, ExitThread);
        return menu;
    }

    static void Add(ContextMenuStrip menu, string text, string? keys, Action action)
    {
        var item = new ToolStripMenuItem(text, null, (_, _) => action()) { ShortcutKeyDisplayString = keys };
        menu.Items.Add(item);
    }

    void OnPrintScreen(Keys mods)
    {
        if (mods.HasFlag(Keys.Control)) Run(() => CaptureRegionAsync(DelayMs));
        else if (mods.HasFlag(Keys.Shift)) Run(() => CaptureScreenAsync(0));
        else Run(() => CaptureRegionAsync(0));
    }

    // One capture at a time; a second PrtSc while the overlay is up is ignored.
    async void Run(Func<Task> action)
    {
        if (busy) return;
        busy = true;
        try
        {
            await action();
        }
        catch (Exception ex)
        {
            Log.Error("capture", ex);
            Notify("Glint hit an error", ex.Message, ToolTipIcon.Error);
        }
        finally
        {
            busy = false;
        }
    }

    async Task CaptureRegionAsync(int delayMs)
    {
        if (delayMs > 0) await Task.Delay(delayMs);
        var area = SystemInformation.VirtualScreen;
        OverlayResult result;
        using (var shot = Shots.Grab(area))
        using (var overlay = new OverlayForm(shot, area.Location))
        {
            overlay.ShowDialog();
            result = overlay.Result;
        }
        using var image = result.Image;
        switch (result.Action)
        {
            case OverlayAction.Copy:
                Shots.CopyImage(image!);
                lastPath = Shots.SaveToHistory(image!);
                break;
            case OverlayAction.SaveAs:
                SaveAs(image!);
                break;
            case OverlayAction.Ocr:
                await CopyTextAsync(image!);
                break;
        }
    }

    async Task CaptureScreenAsync(int delayMs)
    {
        if (delayMs > 0) await Task.Delay(delayMs);
        var monitor = Screen.FromPoint(Cursor.Position).Bounds;
        using var shot = Shots.Grab(monitor);
        FlashForm.Blink(monitor); // after the grab, so the blink is not in the picture
        Shots.CopyImage(shot);
        Notify("Screen captured", "Copied and saved. Click to open.", path: Shots.SaveToHistory(shot));
    }

    void SaveAs(Bitmap image)
    {
        using var dialog = new SaveFileDialog
        {
            Filter = "PNG image|*.png|JPEG image|*.jpg",
            InitialDirectory = EnsureFolder(),
            FileName = Path.GetFileName(Shots.NextPath(Shots.Folder, DateTime.Now)),
        };
        if (dialog.ShowDialog() != DialogResult.OK) return;
        Shots.Save(image, dialog.FileName);
        bool inHistory = string.Equals(Path.GetDirectoryName(Path.GetFullPath(dialog.FileName)),
            Path.GetFullPath(Shots.Folder), StringComparison.OrdinalIgnoreCase);
        lastPath = inHistory ? dialog.FileName : Shots.SaveToHistory(image);
    }

    async Task CopyTextAsync(Bitmap image)
    {
        var text = await Ocr.ReadTextAsync(image);
        if (string.IsNullOrWhiteSpace(text))
        {
            Notify("No text found", "Try selecting a tighter area around the text.");
            return;
        }
        Shots.CopyText(text);
        Notify("Text copied", text.Length > 120 ? text[..120] + "…" : text);
    }

    void ShowHistory()
    {
        if (history is { IsDisposed: false })
        {
            history.Activate();
            return;
        }
        history = new HistoryForm();
        history.Show();
    }

    void Notify(string title, string text, ToolTipIcon icon = ToolTipIcon.Info, string? path = null)
    {
        lastPath = path; // a click on this toast opens path, or nothing
        tray.ShowBalloonTip(4000, title, text, icon);
    }

    static string EnsureFolder()
    {
        Directory.CreateDirectory(Shots.Folder);
        return Shots.Folder;
    }

    public static void Shell(string path)
    {
        try
        {
            Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or FileNotFoundException)
        {
            Log.Error("open " + path, ex);
        }
    }

    protected override void ExitThreadCore()
    {
        hook.Dispose();
        history?.Close();
        tray.Visible = false;
        tray.Dispose();
        ui.Dispose();
        base.ExitThreadCore();
    }
}

static class AppIcon
{
    static Icon? icon;

    public static Icon Get() => icon ??= Create();

    static Icon Create()
    {
        using var bmp = new Bitmap(32, 32);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            using var fill = new SolidBrush(Color.FromArgb(10, 132, 255));
            using var ring = new Pen(Color.White, 3.5f);
            g.FillRoundedRectangle(fill, new Rectangle(1, 1, 30, 30), new Size(9, 9));
            g.DrawEllipse(ring, 9, 9, 14, 14);
        }
        return Icon.FromHandle(bmp.GetHicon()); // one icon for the app's lifetime; the HICON is intentionally never freed
    }
}
