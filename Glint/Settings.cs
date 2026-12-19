using System.Text.Json;

namespace Glint;

// Remembered between captures and restarts: %LOCALAPPDATA%\Glint\settings.json.
static class Settings
{
    sealed record Data(string? PenColor);

    static readonly string FilePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Glint", "settings.json");

    public static Color LoadPenColor(Color fallback)
    {
        try
        {
            if (!File.Exists(FilePath)) return fallback;
            var data = JsonSerializer.Deserialize<Data>(File.ReadAllText(FilePath));
            return data?.PenColor is { Length: 7 } hex && hex[0] == '#'
                ? Color.FromArgb(255, ColorTranslator.FromHtml(hex))
                : fallback;
        }
        catch (Exception ex) when (ex is IOException or JsonException or FormatException or ArgumentException or UnauthorizedAccessException)
        {
            Log.Error("settings", ex);
            return fallback;
        }
    }

    public static void SavePenColor(Color color)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            File.WriteAllText(FilePath, JsonSerializer.Serialize(new Data($"#{color.R:X2}{color.G:X2}{color.B:X2}")));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Log.Error("settings", ex);
        }
    }
}
