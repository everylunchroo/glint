using Glint;
using Microsoft.Win32;

namespace GlintTests;

public class SettingsTests : IDisposable
{
    readonly string folder = Path.Combine(Path.GetTempPath(), "glint-tests-" + Guid.NewGuid().ToString("N"));
    string SettingsFile => Path.Combine(folder, "settings.json");

    public SettingsTests() => Log.LogPath = Path.Combine(folder, "glint.log"); // keep test errors out of the real log

    public void Dispose()
    {
        if (Directory.Exists(folder)) Directory.Delete(folder, true);
    }

    [Fact]
    public void MissingFileMeansFirstRunWithDeleteOff()
    {
        var data = Settings.Load(SettingsFile, out bool firstRun);
        Assert.True(firstRun);
        Assert.False(data.CaptureOnDelete);
    }

    [Fact]
    public void ChangingTheColorKeepsTheDeleteSetting()
    {
        Settings.Save(SettingsFile, d => d with { CaptureOnDelete = true });
        Settings.Save(SettingsFile, d => d with { PenColor = "#112233" });
        var data = Settings.Load(SettingsFile, out bool firstRun);
        Assert.False(firstRun);
        Assert.Equal(new Settings.Data("#112233", true), data);
    }

    [Fact]
    public void AFileFromBeforeTheDeleteSettingStillLoads()
    {
        Directory.CreateDirectory(folder);
        File.WriteAllText(SettingsFile, """{"PenColor":"#ED4245"}""");
        Assert.Equal(new Settings.Data("#ED4245", false), Settings.Load(SettingsFile, out _));
    }

    [Fact]
    public void ACorruptFileFallsBackToDefaults()
    {
        Directory.CreateDirectory(folder);
        File.WriteAllText(SettingsFile, "{ nope");
        Assert.Equal(new Settings.Data(), Settings.Load(SettingsFile, out _));
    }
}

public class CaptureKeyTests
{
    [Theory]
    [InlineData(Native.VK_SNAPSHOT, false, Keys.None, false, false, true)]  // PrtSc
    [InlineData(Native.VK_SNAPSHOT, false, Keys.Control, false, false, true)]
    [InlineData(Native.VK_SNAPSHOT, false, Keys.None, true, false, false)]  // Alt or Win: left to Windows
    [InlineData(Native.VK_DELETE, false, Keys.None, false, false, false)]   // off by default
    [InlineData(Native.VK_DELETE, true, Keys.None, false, false, true)]
    [InlineData(Native.VK_DELETE, true, Keys.Shift, false, false, false)]
    [InlineData(Native.VK_DELETE, true, Keys.None, false, true, false)]     // a Glint window is in front
    [InlineData(0x41, true, Keys.None, false, false, false)]
    public void DecidesWhichKeysCapture(int vk, bool deleteOn, Keys mods, bool altOrWin, bool ours, bool expected) =>
        Assert.Equal(expected, KeyboardHook.IsCaptureKey(vk, deleteOn, mods, altOrWin, ours));
}

public class AutostartTests : IDisposable
{
    readonly string key = @"Software\GlintTests-" + Guid.NewGuid().ToString("N");

    public void Dispose() => Registry.CurrentUser.DeleteSubKeyTree(key, false);

    [Fact]
    public void TurnsOnAndOff()
    {
        var run = new Autostart(key, @"C:\Apps\Glint.exe");
        Assert.False(run.Enabled);
        run.Enabled = true;
        Assert.True(run.Enabled);
        run.Enabled = false;
        Assert.False(run.Enabled);
    }

    [Fact]
    public void FollowsTheExeWhenItMoves()
    {
        new Autostart(key, @"C:\Old Place\Glint.exe").Enabled = true;
        var moved = new Autostart(key, @"C:\New Place\Glint.exe");
        moved.Refresh();
        using var k = Registry.CurrentUser.OpenSubKey(key)!;
        Assert.Equal("\"C:\\New Place\\Glint.exe\"", k.GetValue("Glint"));
    }

    [Fact]
    public void RefreshLeavesAutostartOffWhenItWasOff()
    {
        var run = new Autostart(key, @"C:\Apps\Glint.exe");
        run.Refresh();
        Assert.False(run.Enabled);
    }
}

public class AppIconTests
{
    [Theory]
    [InlineData(16)]
    [InlineData(32)]
    public void TheEmbeddedIconHasTheTraySizes(int size) =>
        Assert.Equal(size, AppIcon.Get(new Size(size, size)).Width);
}
