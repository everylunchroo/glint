using System.Diagnostics;
using System.Drawing.Drawing2D;

namespace Glint;

// Every capture lands in Shots.Folder; this browses the newest ones.
sealed class HistoryForm : Form
{
    const int MaxItems = 200;

    readonly ListView list = new()
    {
        Dock = DockStyle.Fill,
        View = View.LargeIcon,
        MultiSelect = false,
        BorderStyle = BorderStyle.None,
    };

    readonly ImageList thumbs = new() { ColorDepth = ColorDepth.Depth32Bit };

    public HistoryForm()
    {
        Text = "Glint history";
        Icon = AppIcon.Get(SystemInformation.IconSize);
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = LogicalToDeviceUnits(new Size(1000, 640));
        var t = LogicalToDeviceUnits(new Size(192, 108));
        thumbs.ImageSize = new Size(Math.Min(256, t.Width), Math.Min(256, t.Height));
        list.LargeImageList = thumbs;
        list.ItemActivate += (_, _) => Open(Selected);
        list.ContextMenuStrip = BuildMenu();
        Controls.Add(list);
    }

    string? Selected => list.SelectedItems.Count > 0 ? list.SelectedItems[0].Tag as string : null;

    ContextMenuStrip BuildMenu()
    {
        var menu = new ContextMenuStrip();
        menu.Items.Add("Open", null, (_, _) => Open(Selected));
        menu.Items.Add("Copy image", null, (_, _) => CopySelected());
        menu.Items.Add("Show in folder", null, (_, _) => ShowInFolder(Selected));
        return menu;
    }

    protected override async void OnShown(EventArgs e)
    {
        base.OnShown(e);
        try
        {
            await LoadAsync();
        }
        catch (Exception ex)
        {
            Log.Error("history", ex);
        }
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData != Keys.Escape) return base.ProcessCmdKey(ref msg, keyData);
        Close();
        return true;
    }

    async Task LoadAsync()
    {
        if (!Directory.Exists(Shots.Folder)) return;
        var files = new DirectoryInfo(Shots.Folder).EnumerateFiles()
            .Where(f => f.Extension.ToLowerInvariant() is ".png" or ".jpg" or ".jpeg")
            .OrderByDescending(f => f.LastWriteTimeUtc)
            .Take(MaxItems)
            .ToList();
        var size = thumbs.ImageSize;
        foreach (var f in files)
        {
            using var thumb = await Task.Run(() => Thumbnail(f.FullName, size));
            if (IsDisposed) return;
            if (thumb is null) continue;
            thumbs.Images.Add(f.FullName, thumb);
            list.Items.Add(new ListViewItem(f.LastWriteTime.ToString("MMM d  HH:mm:ss"), f.FullName) { Tag = f.FullName });
        }
    }

    static Bitmap? Thumbnail(string path, Size box)
    {
        try
        {
            using var fs = File.OpenRead(path);
            using var img = Image.FromStream(fs, false, false);
            float f = Math.Min((float)box.Width / img.Width, (float)box.Height / img.Height);
            int w = Math.Max(1, (int)(img.Width * f)), h = Math.Max(1, (int)(img.Height * f));
            var dst = new Bitmap(box.Width, box.Height);
            using var g = Graphics.FromImage(dst);
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.DrawImage(img, new Rectangle((box.Width - w) / 2, (box.Height - h) / 2, w, h));
            return dst;
        }
        catch (Exception ex) when (ex is IOException or ArgumentException or OutOfMemoryException or UnauthorizedAccessException)
        {
            Log.Error("thumbnail " + path, ex);
            return null;
        }
    }

    static void Open(string? path)
    {
        if (path is not null) TrayApp.Shell(path);
    }

    static void ShowInFolder(string? path)
    {
        if (path is not null) Process.Start("explorer.exe", $"/select,\"{path}\"");
    }

    void CopySelected()
    {
        if (Selected is not { } path) return;
        try
        {
            using var fs = File.OpenRead(path);
            using var img = new Bitmap(fs);
            Shots.CopyImage(img);
        }
        catch (Exception ex) when (ex is IOException or ArgumentException or System.Runtime.InteropServices.ExternalException)
        {
            Log.Error("history copy", ex);
            MessageBox.Show(this, ex.Message, "Couldn't copy image", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}
