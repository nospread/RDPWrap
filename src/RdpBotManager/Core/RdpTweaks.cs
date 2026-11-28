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
}
