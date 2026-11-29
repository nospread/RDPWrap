using RdpBotManager.Models;

namespace RdpBotManager.Core;

/// <summary>
/// Restores profiles from .rdp files in the profiles folder when config.json
/// is missing or does not contain them. The .rdp file stores the username and
/// host, so a lost profile can be shown again without manual re-creation.
/// </summary>
public static class ProfileRecovery
{
    public static int ImportMissingProfiles(AppConfig config)
    {
        if (!Directory.Exists(AppPaths.Profiles)) return 0;

        var existing = new HashSet<string>(
            config.Profiles.Select(p => p.Username),
            StringComparer.OrdinalIgnoreCase);
        var usedHosts = new HashSet<string>(
            config.Profiles.Select(p => p.Host),
            StringComparer.OrdinalIgnoreCase);

        var imported = 0;
        foreach (var file in Directory.EnumerateFiles(AppPaths.Profiles, "*.rdp")
                     .OrderBy(f => Path.GetFileName(f), StringComparer.OrdinalIgnoreCase))
        {
            var (username, host) = ReadRdp(file);
            if (string.IsNullOrWhiteSpace(username) || existing.Contains(username))
                continue;

            if (string.IsNullOrWhiteSpace(host) || usedHosts.Contains(host))
                host = NextHost(usedHosts);

            DateTime createdUtc;
            try { createdUtc = File.GetLastWriteTimeUtc(file); }
            catch { createdUtc = DateTime.UtcNow; }

            config.Profiles.Add(new BotProfile
            {
                Username = username,
                DisplayName = username,
                Host = host,
                PasswordProtected = "",
                CreatedUtc = createdUtc
            });

            existing.Add(username);
            usedHosts.Add(host);
            imported++;
            Logger.Info($"Recovered profile {username} -> {host} from {Path.GetFileName(file)}");
        }

        return imported;
    }

    private static (string Username, string Host) ReadRdp(string path)
    {
        string? username = null;
        string? host = null;

        try
        {
            foreach (var raw in File.ReadLines(path))
            {
                var line = raw.Trim();
                if (line.StartsWith("username:s:", StringComparison.OrdinalIgnoreCase))
                    username = NormalizeUsername(line["username:s:".Length..]);
                else if (line.StartsWith("full address:s:", StringComparison.OrdinalIgnoreCase))
                    host = ParseHost(line["full address:s:".Length..]);
            }
        }
        catch (Exception ex)
        {
            Logger.Warn($"Could not read RDP profile {path}: {ex.Message}");
        }

        username ??= Path.GetFileNameWithoutExtension(path);
        return (NormalizeUsername(username), host ?? "");
    }

    private static string NormalizeUsername(string value)
    {
        value = value.Trim();
        if (value.StartsWith(".\\", StringComparison.Ordinal))
            value = value[2..];

        var slash = value.LastIndexOf('\\');
        if (slash >= 0)
            value = value[(slash + 1)..];

        return value.Trim();
    }

    private static string ParseHost(string value)
    {
        value = value.Trim();

        // IPv6: [::1]:3389
        if (value.StartsWith('['))
        {
            var end = value.IndexOf(']');
            if (end > 1) return value[1..end];
        }

        var colon = value.LastIndexOf(':');
        return colon > 0 ? value[..colon] : value;
    }

    private static string NextHost(HashSet<string> used)
    {
        for (var third = 0; third <= 255; third++)
        {
            for (var fourth = third == 0 ? 2 : 1; fourth <= 254; fourth++)
            {
                var host = $"127.0.{third}.{fourth}";
                if (!used.Contains(host)) return host;
            }
        }

        return "127.0.0.2";
    }
}
