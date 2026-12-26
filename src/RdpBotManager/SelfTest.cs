using System.Runtime.InteropServices;
using System.Text;
using RdpBotManager.Core;
using RdpBotManager.Models;

namespace RdpBotManager;

/// <summary>
/// Headless environment check: dotnet RdpBotManager.dll --selftest.
/// Does not require administrator rights (only read checks and DPAPI).
/// </summary>
internal static class SelfTest
{
    [DllImport("kernel32.dll")]
    private static extern bool AttachConsole(int processId);

    public static int Run()
    {
        AttachConsole(-1);
        try { Console.OutputEncoding = Encoding.UTF8; } catch { }
        var output = new StringBuilder();
        var failures = 0;

        void Log(string text)
        {
            Console.WriteLine(text);
            output.AppendLine(text);
        }

        void Check(string name, Func<bool> test)
        {
            try
            {
                var ok = test();
                Log($"[{(ok ? "OK" : "FAIL")}] {name}");
                if (!ok) failures++;
            }
            catch (Exception ex)
            {
                Log($"[FAIL] {name}: {ex.Message}");
                failures++;
            }
        }

        try
        {
            Log("RDP Bot Manager self-test");
            Log($"Root: {AppPaths.Root}");
            Log($"Admin: {Elevation.IsAdmin}");
            Log($"OS: {Environment.OSVersion.VersionString}");

            AppPaths.EnsureCreated();
            Check("directories created", () =>
                Directory.Exists(AppPaths.Profiles) &&
                Directory.Exists(AppPaths.Logs) &&
                Directory.Exists(AppPaths.Backup));

            var store = new ConfigStore();
            store.Load();
            Check("config.json loads", () => store.Config != null);

            var encrypted = store.Protect("SelfTest!Pa55");
            Check("DPAPI: encrypt/decrypt", () => store.Unprotect(encrypted) == "SelfTest!Pa55");

            var legacyConfig = new AppConfig
            {
                Version = 1,
                Settings = new AppSettings { Width = 1280, Height = 720 }
            };
            Check("config migration updates old default resolution", () =>
                ConfigMigrations.Apply(legacyConfig) &&
                legacyConfig.Version == ConfigMigrations.CurrentVersion &&
                legacyConfig.Settings.Width == 1920 &&
                legacyConfig.Settings.Height == 1080);

            var customConfig = new AppConfig
            {
                Version = 1,
                Settings = new AppSettings { Width = 1600, Height = 900 }
            };
            Check("config migration keeps custom resolution", () =>
                ConfigMigrations.Apply(customConfig) &&
                customConfig.Version == ConfigMigrations.CurrentVersion &&
                customConfig.Settings.Width == 1600 &&
                customConfig.Settings.Height == 900);
            Check("config migration is idempotent", () => !ConfigMigrations.Apply(customConfig));

            var profile = new BotProfile { Username = "SelfTestBot", DisplayName = "SelfTest", Host = "127.0.0.2" };
            var qualifiedUser = CredentialStore.QualifiedUserName(profile.Username);
            var standardSettings = new AppSettings { LowResourceMode = false, Width = 1280, Height = 720 };
            var standardPath = RdpFileWriter.Write(profile, standardSettings);
            Check("standard .rdp generation", () =>
            {
                var text = File.ReadAllText(standardPath);
                return text.Contains("full address:s:127.0.0.2:3389") &&
                       text.Contains($"username:s:{qualifiedUser}") &&
                       !text.Contains("password 51:b:") &&
                       text.Contains("desktopwidth:i:1280") &&
                       text.Contains("session bpp:i:32") &&
                       text.Contains("drivestoredirect:s:D:\\;");
            });
            try { File.Delete(standardPath); } catch { }

            var rdpPassword = "SelfTest!Pa55";
            var rdpBlob = Dpapi.ProtectRdpPassword(rdpPassword);
            Check("RDP password DPAPI blob round-trips", () =>
                rdpBlob.Length > 0 && Dpapi.UnprotectRdpPassword(rdpBlob) == rdpPassword);

            var autoLoginPath = RdpFileWriter.Write(profile, standardSettings, rdpPassword);
            Check("saved password embedded in .rdp for auto-login", () =>
            {
                var text = File.ReadAllText(autoLoginPath);
                var line = text.Split('\n')
                    .Select(l => l.Trim())
                    .FirstOrDefault(l => l.StartsWith("password 51:b:", StringComparison.Ordinal));
                if (line == null) return false;
                var hex = line["password 51:b:".Length..];
                return hex.Length > 0 &&
                       hex == hex.ToUpperInvariant() &&
                       Dpapi.UnprotectRdpPassword(Convert.FromHexString(hex)) == rdpPassword;
            });
            try { File.Delete(autoLoginPath); } catch { }

            var lowSettings = new AppSettings
            {
                LowResourceMode = true,
                Width = 1600,
                Height = 900
            };
            var lowPath = RdpFileWriter.Write(profile, lowSettings);
            Check("performance mode keeps resolution and color depth", () =>
            {
                var text = File.ReadAllText(lowPath);
                return text.Contains("desktopwidth:i:1600") &&
                       text.Contains("desktopheight:i:900") &&
                       text.Contains("session bpp:i:32") &&
                       text.Contains("smart sizing:i:1") &&
                       text.Contains("compression:i:0") &&
                       text.Contains("connection type:i:6") &&
                       text.Contains("disable themes:i:1") &&
                       text.Contains("audiomode:i:2") &&
                       text.Contains("redirectclipboard:i:0");
            });
            try { File.Delete(lowPath); } catch { }

            var recoveryName = "RecoveryTest_" + Guid.NewGuid().ToString("N")[..6];
            var recoveryProfile = new BotProfile
            {
                Username = recoveryName,
                DisplayName = recoveryName,
                Host = "127.0.0.99"
            };
            var recoveryPath = RdpFileWriter.Write(recoveryProfile, lowSettings);
            var recoveredConfig = new AppConfig();
            var recovered = ProfileRecovery.ImportMissingProfiles(recoveredConfig);
            Check("profile recovery from profiles folder", () =>
                recovered >= 1 &&
                recoveredConfig.Profiles.Any(p =>
                    p.Username.Equals(recoveryName, StringComparison.OrdinalIgnoreCase) &&
                    !string.IsNullOrWhiteSpace(p.Host)));
            Check("profile recovery is idempotent", () =>
                ProfileRecovery.ImportMissingProfiles(recoveredConfig) == 0);
            try { File.Delete(recoveryPath); } catch { }

            var sessions = SessionManager.GetSessions();
            Log($"[INFO] WTS sessions found: {sessions.Count}");
            foreach (var session in sessions)
                Log($"       #{session.SessionId} {session.Domain}\\{session.Username} [{session.State}]");

            var info = MultiSession.GetInfo();
            Log($"[INFO] Multi-session: {info.Status} | {info.Title} | {info.Details}");
            Log($"       termsrv: {info.TermsrvVersion}");
            Log($"       ServiceDll: {info.ServiceDll ?? "-"}");
            Log($"       ini: {info.IniPath ?? "-"} (updated: {info.IniUpdated ?? "-"})");

            Check("termsrv version detected", () => !string.IsNullOrWhiteSpace(info.TermsrvVersion));
            Check("bundled ini patch data present for 26100.10248", () =>
                IniBundledPatches.HasPatch("10.0.26100.10248"));
            Check("bundled ini patch applies, validates and is idempotent", () =>
            {
                var sample = "[Main]\nUpdated=2026-11-16\n\n[SLPolicy]\nX=1\n";
                if (!IniBundledPatches.TryApplyToText(sample, "10.0.26100.10248", out var once))
                    return false;
                // rdpwrap's parser splits INI lines on CRLF only.
                if (!once.Contains("\r\n[10.0.26100.10248]\r\n"))
                    return false;
                if (IniBundledPatches.TryApplyToText(once, "10.0.26100.10248", out _))
                    return false;

                var tmp = Path.Combine(AppPaths.Root, "bundled-test.ini");
                File.WriteAllText(tmp, once);
                try
                {
                    var (ok, _) = MultiSession.InspectIni(tmp, "10.0.26100.10248");
                    return ok;
                }
                finally
                {
                    try { File.Delete(tmp); } catch { }
                }
            });
            Check("RDP group resolved", () => !string.IsNullOrWhiteSpace(UserManager.ResolveRdpGroupName()));

            var password = UserManager.GeneratePassword();
            Check("password generator", () =>
                password.Length == 16 &&
                password.Any(char.IsUpper) &&
                password.Any(char.IsLower) &&
                password.Any(char.IsDigit));

            var suppress = RdpTweaks.ReadSuppressWhenMinimized();
            Log($"[INFO] SuppressWhenMinimized = {suppress?.ToString() ?? "not set"}");
        }
        catch (Exception ex)
        {
            Log("[FAIL] Exception: " + ex);
            failures++;
        }

        var result = failures == 0 ? "RESULT: OK" : $"RESULT: FAIL ({failures})";
        output.AppendLine(result);

        try
        {
            Directory.CreateDirectory(AppPaths.Logs);
            File.WriteAllText(Path.Combine(AppPaths.Logs, "selftest.log"), output.ToString(), Encoding.UTF8);
        }
        catch
        {
            // not critical
        }

        Console.WriteLine(result);
        return failures == 0 ? 0 : 1;
    }
}
