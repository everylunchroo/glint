namespace Glint;

static class Log
{
    public static string LogPath { get; set; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Glint", "glint.log");

    public static void Error(string context, Exception ex)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(LogPath)!);
            File.AppendAllText(LogPath, $"{DateTime.Now:O} [{context}] {ex}{Environment.NewLine}");
        }
        catch (IOException)
        {
            // Logging must never take the tray app down.
        }
    }
}
