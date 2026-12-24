using System.Drawing.Imaging;

namespace Glint;

// Everything stays local: no uploads, no public links.
static class Shots
{
    public static readonly string Folder =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "Glint");

    public static Bitmap Grab(Rectangle screenArea)
    {
        var bmp = new Bitmap(screenArea.Width, screenArea.Height, PixelFormat.Format32bppPArgb);
        using var g = Graphics.FromImage(bmp);
        // SourceCopy only: .NET rejects SourceCopy|CaptureBlt, and with DWM the screen DC already includes layered windows.
        g.CopyFromScreen(screenArea.Location, Point.Empty, screenArea.Size, CopyPixelOperation.SourceCopy);
        return bmp;
    }

    public static string NextPath(string folder, DateTime now)
    {
        string stem = $"Glint {now:yyyy-MM-dd HH-mm-ss}";
        string path = Path.Combine(folder, stem + ".png");
        for (int i = 2; File.Exists(path); i++)
            path = Path.Combine(folder, $"{stem} ({i}).png");
        return path;
    }

    public static string SaveToHistory(Bitmap image)
    {
        Directory.CreateDirectory(Folder);
        var path = NextPath(Folder, DateTime.Now);
        Save(image, path);
        return path;
    }

    public static void Save(Bitmap image, string path)
    {
        bool jpeg = Path.GetExtension(path).ToLowerInvariant() is ".jpg" or ".jpeg";
        // Encoded in memory first: saving straight to a path hides why a write failed behind "generic error".
        using var data = new MemoryStream();
        image.Save(data, jpeg ? ImageFormat.Jpeg : ImageFormat.Png);
        File.WriteAllBytes(path, data.ToArray());
    }

    public static void CopyImage(Bitmap image)
    {
        var data = new DataObject();
        data.SetImage(image);
        var png = new MemoryStream();
        image.Save(png, ImageFormat.Png);
        data.SetData("PNG", false, png); // browsers and Discord paste this losslessly; CF_DIB alone loses quality
        Clipboard.SetDataObject(data, true, 10, 100);
    }

    public static void CopyText(string text) => Clipboard.SetDataObject(text, true, 10, 100);
}
