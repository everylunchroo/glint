namespace Glint;

// What to tell the user when a capture could not be written, and what a click on the message opens.
sealed record SaveProblem(string Text, string? Link)
{
    public const string Help = "https://github.com/everylunchroo/glint/blob/master/docs/troubleshooting.md#copied-but-not-saved";

    // Windows can refuse to create a file with "access denied" or, misleadingly, "file not found".
    public static SaveProblem From(Exception ex) => ex is FileNotFoundException or UnauthorizedAccessException
        ? new("Windows didn't let Glint save to this folder. Click for help.", Help)
        : new(ex.Message, null);
}
