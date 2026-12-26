using System.Text;
using RdpBotManager.Models;

namespace RdpBotManager.Core;

/// <summary>Generates an .rdp file for mstsc.exe.</summary>
public static class RdpFileWriter
{
    public static string Write(BotProfile profile, AppSettings settings, string? password = null)
    {
        AppPaths.EnsureCreated();
        var path = AppPaths.RdpFile(profile.Username);
        var low = settings.LowResourceMode;
        var width = Math.Clamp(settings.Width, 640, 7680);
        var height = Math.Clamp(settings.Height, 480, 4320);

        var letter = NormalizeDrive(settings.DriveLetter);

        var sb = new StringBuilder();
        void Line(string value) => sb.Append(value).Append("\r\n");

        Line($"full address:s:{profile.Host}:{settings.Port}");
        Line($"username:s:{CredentialStore.QualifiedUserName(profile.Username)}");
        if (!string.IsNullOrEmpty(password))
        {
            // mstsc decrypts this DPAPI blob (Unicode password, description "psw",
            // no extra entropy) with the current user's key and signs in without a prompt.
            var blob = Dpapi.ProtectRdpPassword(password);
            Line($"password 51:b:{Convert.ToHexString(blob)}");
        }
        Line("screen mode id:i:1");
        Line($"desktopwidth:i:{width}");
        Line($"desktopheight:i:{height}");
        // Keep the configured resolution, but let mstsc scale it to the window size
        // so resizing the window does not crop the desktop.
        Line("smart sizing:i:1");
        Line("use multimon:i:0");
        Line("session bpp:i:32");

        // Loopback RDP does not need aggressive low-bandwidth compression. Keeping
        // the LAN preset and disabling bulk compression reduces client CPU work.
        Line($"connection type:i:{(low ? 6 : 7)}");
        Line($"networkautodetect:i:{(low ? 0 : 1)}");
        Line($"bandwidthautodetect:i:{(low ? 0 : 1)}");
        Line($"compression:i:{(low ? 0 : 1)}");

        Line("keyboardhook:i:2");
        Line("displayconnectionbar:i:1");
        Line("enableworkspacereconnect:i:0");

        // Performance: no wallpaper or animations. Performance mode also removes
        // font smoothing, themes, and the persistent bitmap cache.
        Line("disable wallpaper:i:1");
        Line($"allow font smoothing:i:{(low ? 0 : 1)}");
        Line("allow desktop composition:i:0");
        Line("disable full window drag:i:1");
        Line("disable menu anims:i:1");
        Line($"disable themes:i:{(low ? 1 : 0)}");
        Line("disable cursor setting:i:0");
        Line($"bitmapcachepersistenable:i:{(low ? 0 : 1)}");

        Line($"audiomode:i:{(low ? 2 : 0)}");
        Line("audiocapturemode:i:0");
        Line($"videoplaybackmode:i:{(low ? 0 : 1)}");

        Line("redirectprinters:i:0");
        Line("redirectcomports:i:0");
        Line("redirectsmartcards:i:0");
        Line("redirectposdevices:i:0");
        Line($"redirectclipboard:i:{(low ? 0 : 1)}");
        Line("devicestoredirect:s:");

        if (settings.RedirectDrive)
        {
            // Example syntax: drivestoredirect:s:D:\;
            Line($"drivestoredirect:s:{letter}:\\;");
        }
        else
        {
            Line("drivestoredirect:s:");
        }

        Line("autoreconnection enabled:i:1");
        Line("authentication level:i:0");
        Line("prompt for credentials:i:0");
        Line("promptcredentialonce:i:1");
        Line("enablecredsspsupport:i:1");
        Line("negotiate security layer:i:1");

        Line("remoteapplicationmode:i:0");
        Line("alternate shell:s:");
        Line("shell working directory:s:");

        Line("gatewayhostname:s:");
        Line("gatewayusagemethod:i:4");
        Line("gatewaycredentialssource:i:4");
        Line("gatewayprofileusagemethod:i:0");
        Line("use redirection server name:i:0");
        Line("rdgiskdcproxy:i:0");
        Line("kdcproxyname:s:");

        File.WriteAllText(path, sb.ToString(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
        Logger.Info($"Created RDP profile: {path} (performance mode: {low})");
        return path;
    }

    private static string NormalizeDrive(string? letter)
    {
        var value = (letter ?? "D").Trim().TrimEnd(':').ToUpperInvariant();
        return value.Length == 1 && value[0] is >= 'A' and <= 'Z' ? value : "D";
    }
}
