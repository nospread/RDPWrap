using RdpBotManager.Core;
using RdpBotManager.UI;

namespace RdpBotManager;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        if (args.Any(a => string.Equals(a, "--selftest", StringComparison.OrdinalIgnoreCase)))
            return SelfTest.Run();

        // The interface is fixed at 100% (see UI/Ui.cs): keep pixel metrics stable
        // instead of letting WinForms auto-scale controls on different displays.
        Application.SetHighDpiMode(HighDpiMode.SystemAware);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);

        Application.ThreadException += (_, e) => HandleFatal(e.Exception);
        AppDomain.CurrentDomain.UnhandledException += (_, e) => HandleFatal(e.ExceptionObject as Exception);

        using var mutex = new Mutex(true, @"Local\RdpBotManager.SingleInstance", out var isFirstInstance);
        if (!isFirstInstance)
        {
            MessageBox.Show("RDP Bot Manager is already running.", "RDP Bot Manager",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return 0;
        }

        try
        {
            AppPaths.EnsureCreated();
            Logger.Trim();
            Logger.Info($"Started. Folder: {AppPaths.Root}. Administrator: {Elevation.IsAdmin}");

            var store = new ConfigStore();
            store.Load();

            try
            {
                var recovered = ProfileRecovery.ImportMissingProfiles(store.Config);
                if (recovered > 0)
                {
                    store.Save();
                    Logger.Info($"Recovered {recovered} profile(s) from the profiles folder");
                }
            }
            catch (Exception ex)
            {
                Logger.Warn("Could not recover profiles from the profiles folder: " + ex.Message);
            }

            if (store.Config.Settings.SuppressWhenMinimized)
                RdpTweaks.ApplySuppressWhenMinimized();

            if (!Elevation.IsAdmin)
            {
                MessageBox.Show(
                    "The program is running without administrator rights.\n\n" +
                    "Creating users and installing RDP Wrapper will be unavailable.\n" +
                    "Close the program and run the exe as administrator.",
                    "RDP Bot Manager", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }

            Application.Run(new MainForm(store));
            return 0;
        }
        catch (Exception ex)
        {
            Logger.Error("Unhandled error during startup", ex);
            MessageBox.Show($"Could not start the application:\n\n{ex.Message}\n\nLog: {Logger.FilePath}",
                "RDP Bot Manager", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return 1;
        }
    }

    private static void HandleFatal(Exception? exception)
    {
        if (exception == null) return;

        Logger.Error("Unhandled exception", exception);
        MessageBox.Show($"An error occurred:\n\n{exception.Message}\n\nDetails in the log:\n{Logger.FilePath}",
            "RDP Bot Manager", MessageBoxButtons.OK, MessageBoxIcon.Error);
    }
}
