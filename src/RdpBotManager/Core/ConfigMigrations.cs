using RdpBotManager.Models;

namespace RdpBotManager.Core;

/// <summary>One-time upgrades for config.json created by older versions.</summary>
public static class ConfigMigrations
{
    public const int CurrentVersion = 2;

    public static bool Apply(AppConfig config)
    {
        if (config.Version >= CurrentVersion) return false;

        if (config.Version < 2)
        {
            // 1.1.0 used 1280x720 by default, and its low resource mode forced
            // 1024x576 in the generated .rdp file. Natro Macro needs 1920x1080.
            // Move only those old defaults; custom resolutions stay untouched.
            if ((config.Settings.Width == 1280 && config.Settings.Height == 720) ||
                (config.Settings.Width == 1024 && config.Settings.Height == 576))
            {
                config.Settings.Width = 1920;
                config.Settings.Height = 1080;
                Logger.Info("Updated the old default RDP resolution to 1920x1080 for Natro Macro");
            }
        }

        config.Version = CurrentVersion;
        return true;
    }
}
