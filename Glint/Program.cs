namespace Glint;

static class Program
{
    [STAThread]
    static void Main()
    {
        using var mutex = new Mutex(true, @"Local\Glint.SingleInstance", out bool first);
        if (!first) return;

        // Per-monitor v2: every coordinate and capture is in physical pixels, so mixed-DPI setups stay sharp and aligned.
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.ThreadException += (_, e) => Log.Error("ui", e.Exception);
        AppDomain.CurrentDomain.UnhandledException += (_, e) => Log.Error("fatal", (Exception)e.ExceptionObject);

        try
        {
            Application.Run(new TrayApp());
        }
        catch (Exception ex)
        {
            Log.Error("startup", ex);
            MessageBox.Show(ex.Message, "Glint could not start", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
