using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using Windows.Graphics.Imaging;
using Windows.Media.Ocr;

namespace Glint;

// Built-in Windows OCR: offline, no extra downloads beyond the OS language pack.
static class Ocr
{
    public static async Task<string> ReadTextAsync(Bitmap image)
    {
        var engine = OcrEngine.TryCreateFromUserProfileLanguages()
            ?? throw new InvalidOperationException("No OCR language is installed. Add one in Settings > Time & language > Language.");
        using var prepared = Prepare(image, (int)OcrEngine.MaxImageDimension);
        using var png = new MemoryStream();
        prepared.Save(png, ImageFormat.Png);
        png.Position = 0;
        var decoder = await BitmapDecoder.CreateAsync(png.AsRandomAccessStream());
        using var soft = await decoder.GetSoftwareBitmapAsync();
        var result = await engine.RecognizeAsync(soft);
        return string.Join(Environment.NewLine, result.Lines.Select(l => l.Text));
    }

    // Screen text is small; up to 2x upscaling noticeably improves recognition.
    static Bitmap Prepare(Bitmap src, int maxDimension)
    {
        double f = Math.Min(2.0, (double)maxDimension / Math.Max(src.Width, src.Height));
        int w = Math.Max(1, (int)(src.Width * f)), h = Math.Max(1, (int)(src.Height * f));
        var dst = new Bitmap(w, h, PixelFormat.Format32bppArgb);
        using var g = Graphics.FromImage(dst);
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.DrawImage(src, new Rectangle(0, 0, w, h), new Rectangle(Point.Empty, src.Size), GraphicsUnit.Pixel);
        return dst;
    }
}
