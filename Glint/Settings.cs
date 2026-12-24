using System.Text.Json;

namespace Glint;

// Remembered between captures and restarts: %LOCALAPPDATA%\Glint\settings.json.
static class Settings
{
    public sealed record Data(string? PenColor = null, bool CaptureOnDelete = false);

    public static readonly string FilePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Glint", "settings.json");

    public static Data Load(string path, out bool firstRun)
    {
        firstRun = !File.Exists(path);
        if (firstRun) return new Data();
        try
        {
            return JsonSerializer.Deserialize<Data>(File.ReadAllText(path)) ?? new Data();
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
        {
            Log.Error("settings", ex);
            return new Data();
        }
    }

    // Loads before saving, so changing one setting keeps the others.
    public static void Save(string path, Func<Data, Data> change)
    {
        try
        {
            var data = change(Load(path, out _));
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, JsonSerializer.Serialize(data));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Log.Error("settings", ex);
        }
    }

    public static Color LoadPenColor(Color fallback)
    {
        try
        {
            return Load(FilePath, out _).PenColor is { Length: 7 } hex && hex[0] == '#'
                ? Color.FromArgb(255, ColorTranslator.FromHtml(hex))
                : fallback;
        }
        catch (Exception ex) when (ex is FormatException or ArgumentException)
        {
            Log.Error("settings", ex);
            return fallback;
        }
    }

    public static void SavePenColor(Color color) =>
        Save(FilePath, d => d with { PenColor = $"#{color.R:X2}{color.G:X2}{color.B:X2}" });
}
