using Glint;

namespace GlintTests;

public class SaveTests
{
    static readonly string Missing = Path.Combine(Path.GetTempPath(), "glint-missing-" + Guid.NewGuid().ToString("N"));

    // GDI+ turns every write failure into "A generic error occurred", which tells nobody what to fix.
    [Fact]
    public void AFailedSaveReportsTheRealReason()
    {
        using var image = new Bitmap(4, 4);
        Assert.Throws<DirectoryNotFoundException>(() => Shots.Save(image, Path.Combine(Missing, "a.png")));
    }

    [Theory]
    [InlineData("a.png", new byte[] { 0x89, (byte)'P', (byte)'N', (byte)'G' })]
    [InlineData("a.JPG", new byte[] { 0xFF, 0xD8 })]
    public void SavesInTheFormatOfTheExtension(string name, byte[] header)
    {
        Directory.CreateDirectory(Missing + name);
        try
        {
            using var image = new Bitmap(4, 4);
            var path = Path.Combine(Missing + name, name);
            Shots.Save(image, path);
            Assert.Equal(header, File.ReadAllBytes(path)[..header.Length]);
        }
        finally
        {
            Directory.Delete(Missing + name, true);
        }
    }

    // Windows can refuse a new file with "file not found", which reads as nonsense, so the message links to help.
    [Fact]
    public void ARefusedFolderPointsAtTheHelpPage()
    {
        var problem = SaveProblem.From(new FileNotFoundException("Could not find file"));
        Assert.DoesNotContain("find", problem.Text);
        Assert.Equal(SaveProblem.Help, problem.Link);
        Assert.Equal(SaveProblem.Help, SaveProblem.From(new UnauthorizedAccessException()).Link);
    }

    [Fact]
    public void OtherFailuresShowTheirOwnMessage()
    {
        var problem = SaveProblem.From(new IOException("There is not enough space on the disk."));
        Assert.Equal("There is not enough space on the disk.", problem.Text);
        Assert.Null(problem.Link);
    }
}
