using System.Diagnostics;
using Microsoft.Win32;

namespace RdpBotManager.Core;

/// <summary>
/// RDP client settings that cannot be set in the .rdp file.
/// </summary>
public static class RdpTweaks
{
    public const string ClientKey = @"Software\Microsoft\Terminal Server Client";

    // 32-bit mstsc on 64-bit Windows reads the Wow6432Node branch.
    public const string WowClientKey = @"Software\WOW6432Node\Microsoft\Terminal Server Client";

    public const string SuppressValue = "RemoteDesktop_SuppressWhenMinimized";

    /// <summary>
    /// 2 = do not pause session rendering when the mstsc window is minimized.
    /// Without this, Natro Macro (and any screen capture) stops "seeing" the screen
    /// after minimize, because Windows switches the session to a GUI-less mode.
    /// </summary>
    public static bool ApplySuppressWhenMinimized()
    {
        var ok = true;
        foreach (var path in new[] { ClientKey, WowClientKey })
        {
            try
            {
                using var key = Registry.CurrentUser.CreateSubKey(path, writable: true);
                if (key == null)
                {
                    ok = false;
                    continue;
                }

                if (key.GetValue(SuppressValue) is int current && current == 2)
                    continue;

                key.SetValue(SuppressValue, 2, RegistryValueKind.DWord);
                Logger.Info($@"HKCU\{path}\{SuppressValue} = 2");
            }
            catch (Exception ex)
            {
                ok = false;
                Logger.Warn($@"Could not write HKCU\{path}\{SuppressValue}: {ex.Message}");
            }
        }

        return ok;
    }

    public static void RemoveSuppressWhenMinimized()
    {
        foreach (var path in new[] { ClientKey, WowClientKey })
        {
            try
            {
                using var key = Registry.CurrentUser.OpenSubKey(path, writable: true);
                key?.DeleteValue(SuppressValue, throwOnMissingValue: false);
                Logger.Info($@"HKCU\{path}\{SuppressValue} removed");
            }
            catch (Exception ex)
            {
                Logger.Warn($@"Could not remove HKCU\{path}\{SuppressValue}: {ex.Message}");
            }
        }
    }

    public static int? ReadSuppressWhenMinimized()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(ClientKey);
            return key?.GetValue(SuppressValue) as int?;
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// Applies "best performance" visual settings to a bot user's profile.
    /// The user must be signed out; if the profile hive is in use, the method
    /// returns false and the settings are applied on the next attempt.
    /// </summary>
    public static bool ApplyLowResourceProfile(string username)
    {
        try
        {
            var usersRoot = Directory.GetParent(
                Environment.GetFolderPath(Environment.SpecialFolder.UserProfile))?.FullName;
            if (string.IsNullOrEmpty(usersRoot)) return false;

            var hive = Path.Combine(usersRoot, username, "NTUSER.DAT");
            if (!File.Exists(hive))
            {
                Logger.Info($"Low-resource profile tweaks skipped for {username}: profile does not exist yet.");
                return false;
            }

            var keyName = "RdpBotManager_" + Guid.NewGuid().ToString("N")[..8];
            if (RunReg($"load \"HKU\\{keyName}\" \"{hive}\"", logErrors: false) != 0)
            {
                Logger.Info($"Low-resource profile tweaks skipped for {username}: profile is in use.");
                return false;
            }

            try
            {
                using var root = Registry.Users.OpenSubKey(keyName, writable: true);
                if (root == null) return false;

                SetDword(root, @"Software\Microsoft\Windows\CurrentVersion\Explorer\VisualEffects", "VisualFXSetting", 2);
                SetString(root, @"Control Panel\Desktop", "MenuShowDelay", "0");
                SetString(root, @"Control Panel\Desktop", "DragFullWindows", "0");
                SetString(root, @"Control Panel\Desktop", "FontSmoothing", "0");
                SetDword(root, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "TaskbarAnimations", 0);
                SetDword(root, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "ListviewAlphaSelect", 0);
                SetDword(root, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "ListviewShadow", 0);
                SetDword(root, @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "EnableTransparency", 0);
                SetDword(root, @"Software\Microsoft\Windows\DWM", "EnableAeroPeek", 0);

                Logger.Info($"Applied low-resource visual settings to {username}");
                return true;
            }
            finally
            {
                RunReg($"unload \"HKU\\{keyName}\"", logErrors: false);
            }
        }
        catch (Exception ex)
        {
            Logger.Warn("Could not apply low-resource profile tweaks: " + ex.Message);
            return false;
        }
    }

    private static void SetDword(RegistryKey root, string path, string name, int value)
    {
        using var key = root.CreateSubKey(path, writable: true);
        key?.SetValue(name, value, RegistryValueKind.DWord);
    }

    private static void SetString(RegistryKey root, string path, string name, string value)
    {
        using var key = root.CreateSubKey(path, writable: true);
        key?.SetValue(name, value, RegistryValueKind.String);
    }

    private static int RunReg(string arguments, bool logErrors = true)
    {
        try
        {
            using var process = Process.Start(new ProcessStartInfo
            {
                FileName = "reg.exe",
                Arguments = arguments,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardError = true
            });

            if (process == null) return -1;

            var errorTask = process.StandardError.ReadToEndAsync();
            if (!process.WaitForExit(10_000))
            {
                try { process.Kill(); } catch { }
                return -1;
            }

            var error = errorTask.GetAwaiter().GetResult();
            if (process.ExitCode != 0 && logErrors && !string.IsNullOrWhiteSpace(error))
                Logger.Warn($"reg.exe {arguments}: {error.Trim()}");

            return process.ExitCode;
        }
        catch (Exception ex)
        {
            if (logErrors) Logger.Warn($"reg.exe {arguments}: {ex.Message}");
            return -1;
        }
    }
}
