using Microsoft.Win32;

namespace Glint;

// "Start with Windows": one value under the current user's Run key, so no admin rights are needed.
sealed class Autostart(string keyPath, string exePath)
{
    const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run", ValueName = "Glint";

    readonly string command = $"\"{exePath}\"";

    public static Autostart ForThisApp() => new(RunKey, Environment.ProcessPath!);

    public bool Enabled
    {
        get
        {
            using var key = Registry.CurrentUser.OpenSubKey(keyPath);
            return key?.GetValue(ValueName) is not null;
        }
        set
        {
            using var key = Registry.CurrentUser.CreateSubKey(keyPath);
            if (value) key.SetValue(ValueName, command);
            else key.DeleteValue(ValueName, false);
        }
    }

    // People move a portable exe around; point an existing entry at where it runs from now.
    public void Refresh()
    {
        if (Enabled) Enabled = true;
    }
}
