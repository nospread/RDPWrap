using System.Diagnostics;
using System.IO.Compression;
using System.Text;
using Microsoft.Win32;

namespace RdpBotManager.Core;

public enum MultiSessionStatus
{
    Ready,
    NotInstalled,
    IniMissing,
    UnsupportedBuild,
    ServiceStopped,
    Error
}

public sealed class MultiSessionInfo
{
    public MultiSessionStatus Status { get; init; }
    public string Title { get; init; } = "";
    public string Details { get; init; } = "";
    public string TermsrvVersion { get; init; } = "";
    public string? ServiceDll { get; init; }
    public string? IniPath { get; init; }
    public string? IniUpdated { get; init; }
    public bool IsReady => Status == MultiSessionStatus.Ready;

    public static MultiSessionInfo Unknown => new()
    {
        Status = MultiSessionStatus.Error,
        Title = "Status not determined",
        Details = "Click \"Check\"."
    };
}

/// <summary>
/// RDP Wrapper integration (stascorp/rdpwrap): detect installation,
/// install/update it, and replace rdpwrap.ini with the latest version.
///
/// Note: RDP Wrapper does not modify termsrv.dll on disk. It loads
/// rdpwrap.dll as the ServiceDll and patches termsrv.dll in the svchost
/// process memory. Therefore, "rollback" means restoring ServiceDll to
/// %SystemRoot%\System32\termsrv.dll.
/// </summary>
public static class MultiSession
{
    public const string RdpWrapZipUrl = "https://github.com/stascorp/rdpwrap/releases/download/v1.6.2/RDPWrap-v1.6.2.zip";

    private static readonly string[] IniUrls =
    {
        "https://raw.githubusercontent.com/sebaxakerhtc/rdpwrap.ini/master/rdpwrap.ini",
        "https://cdn.jsdelivr.net/gh/sebaxakerhtc/rdpwrap.ini@master/rdpwrap.ini",
        "https://fastly.jsdelivr.net/gh/sebaxakerhtc/rdpwrap.ini@master/rdpwrap.ini"
    };

    public static string ProgramFilesDir => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "RDP Wrapper");

    public static string ProgramFilesIni => Path.Combine(ProgramFilesDir, "rdpwrap.ini");
    public static string CachedIni => Path.Combine(AppPaths.RdpWrapDir, "rdpwrap.ini");
    public static string ToolsBin => Path.Combine(AppPaths.RdpWrapDir, "bin");
    public static string InstallerExe => Path.Combine(ToolsBin, "RDPWInst.exe");
    public static string CachedZip => Path.Combine(AppPaths.RdpWrapDir, "RDPWrap-v1.6.2.zip");

    public static string GetTermsrvVersion()
    {
        try
        {
            var path = Path.Combine(Environment.SystemDirectory, "termsrv.dll");
            var info = FileVersionInfo.GetVersionInfo(path);
            return $"{info.FileMajorPart}.{info.FileMinorPart}.{info.FileBuildPart}.{info.FilePrivatePart}";
        }
        catch (Exception ex)
        {
            Logger.Warn("Could not determine the termsrv.dll version: " + ex.Message);
            return "";
        }
    }

    public static string? ReadServiceDll()
    {
        try
        {
            using var key = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\TermService\Parameters");
            return key?.GetValue("ServiceDll") as string;
        }
        catch
        {
            return null;
        }
    }

    public static MultiSessionInfo GetInfo()
    {
        try
        {
            var termsrv = GetTermsrvVersion();
            var serviceDll = ReadServiceDll();
            var installed = serviceDll?.Contains("rdpwrap.dll", StringComparison.OrdinalIgnoreCase) == true;
            var running = ServiceControl.IsRunning("TermService");

            var iniPath = File.Exists(ProgramFilesIni) ? ProgramFilesIni
                : File.Exists(CachedIni) ? CachedIni
                : ProgramFilesIni;

            var iniExists = File.Exists(iniPath);
            var supported = false;
            string? updated = null;
            if (iniExists)
                (supported, updated) = InspectIni(iniPath, termsrv);

            MultiSessionStatus status;
            string title;
            string details;

            if (string.IsNullOrEmpty(termsrv))
            {
                status = MultiSessionStatus.Error;
                title = "Could not determine the termsrv.dll version";
                details = "Check Windows system file integrity.";
            }
            else if (!installed)
            {
                status = MultiSessionStatus.NotInstalled;
                title = "Multi-session is not enabled";
                details = "RDP Wrapper is not installed. Click \"Enable multi-session\".";
            }
            else if (!iniExists)
            {
                status = MultiSessionStatus.IniMissing;
                title = "rdpwrap.ini not found";
                details = "RDP Wrapper is installed, but the configuration is missing. Click \"Update INI\".";
            }
            else if (!supported)
            {
                status = MultiSessionStatus.UnsupportedBuild;
                title = "This Windows build is not supported";
                details = $"termsrv {termsrv} is missing from rdpwrap.ini (updated {updated ?? "?"}). Click \"Update INI\".";
            }
            else if (!running)
            {
                status = MultiSessionStatus.ServiceStopped;
                title = "TermService is stopped";
                details = "Multi-session is configured, but the RDP service is not running. Click \"Start service\".";
            }
            else
            {
                status = MultiSessionStatus.Ready;
                title = "Multi-session is enabled";
                details = $"RDP Wrapper is active · termsrv {termsrv} · ini from {updated ?? "?"}";
            }

            return new MultiSessionInfo
            {
                Status = status,
                Title = title,
                Details = details,
                TermsrvVersion = termsrv,
                ServiceDll = serviceDll,
                IniPath = iniPath,
                IniUpdated = updated
            };
        }
        catch (Exception ex)
        {
            Logger.Error("Multi-session check failed", ex);
            return new MultiSessionInfo
            {
                Status = MultiSessionStatus.Error,
                Title = "Multi-session check failed",
                Details = ex.Message
            };
        }
    }

    /// <summary>
    /// Full installation: downloads RDPWrap 1.6.2, installs it, replaces the ini
    /// with the latest version, and restarts TermService. Requires administrator rights.
    /// </summary>
    public static async Task<MultiSessionInfo> InstallAsync(IProgress<string>? progress, CancellationToken token)
    {
        RequireAdmin();
        AppPaths.EnsureCreated();
        Directory.CreateDirectory(AppPaths.RdpWrapDir);
        Directory.CreateDirectory(ToolsBin);

        if (!File.Exists(CachedZip) || new FileInfo(CachedZip).Length < 200_000)
        {
            progress?.Report("Downloading RDP Wrapper 1.6.2...");
            await Downloader.DownloadFileAsync(RdpWrapZipUrl, CachedZip, progress, token);
        }
        else
        {
            progress?.Report("Using the previously downloaded RDP Wrapper.");
        }

        progress?.Report("Extracting RDP Wrapper...");
        ZipFile.ExtractToDirectory(CachedZip, ToolsBin, overwriteFiles: true);
        if (!File.Exists(InstallerExe))
            throw new FileNotFoundException("The RDP Wrapper archive does not contain RDPWInst.exe.", InstallerExe);

        BackupCurrentState(progress);
        await DownloadIniAsync(progress, token);

        progress?.Report("Installing RDP Wrapper (RDPWInst.exe -i)...");
        var installOutput = RunInstaller("-i", progress);
        if (!string.IsNullOrWhiteSpace(installOutput))
            progress?.Report(installOutput);

        Directory.CreateDirectory(ProgramFilesDir);
        File.Copy(CachedIni, ProgramFilesIni, overwrite: true);
        progress?.Report($"Latest rdpwrap.ini copied to {ProgramFilesDir}");

        progress?.Report("Restarting TermService (RDPWInst.exe -r)...");
        var restartOutput = RunInstaller("-r", progress);
        if (!string.IsNullOrWhiteSpace(restartOutput))
            progress?.Report(restartOutput);

        var info = GetInfo();
        if (!info.IsReady)
        {
            progress?.Report("RDPWInst did not apply the settings, restarting services manually...");
            ServiceControl.RestartTermService(progress);
            info = GetInfo();
        }

        if (!info.IsReady)
            throw new InvalidOperationException($"{info.Title}. {info.Details}");

        Logger.Info($"RDP Wrapper installed. termsrv {info.TermsrvVersion}, ini {info.IniUpdated}");
        return info;
    }

    /// <summary>Downloads and applies only rdpwrap.ini (without reinstalling the wrapper).</summary>
    public static async Task<MultiSessionInfo> UpdateIniAsync(IProgress<string>? progress, CancellationToken token)
    {
        RequireAdmin();
        if (!File.Exists(InstallerExe))
            return await InstallAsync(progress, token);

        await DownloadIniAsync(progress, token);
        Directory.CreateDirectory(ProgramFilesDir);

        if (File.Exists(ProgramFilesIni))
        {
            try
            {
                var backup = Path.Combine(AppPaths.Backup, $"rdpwrap-{DateTime.Now:yyyyMMdd-HHmmss}.ini");
                Directory.CreateDirectory(AppPaths.Backup);
                File.Copy(ProgramFilesIni, backup, overwrite: true);
            }
            catch (Exception ex)
            {
                Logger.Warn("Could not save the old rdpwrap.ini: " + ex.Message);
            }
        }

        File.Copy(CachedIni, ProgramFilesIni, overwrite: true);
        progress?.Report("rdpwrap.ini updated, restarting TermService...");
        RunInstaller("-r", progress);

        var info = GetInfo();
        if (!info.IsReady)
        {
            ServiceControl.RestartTermService(progress);
            info = GetInfo();
        }

        return info;
    }

    public static void StartService(IProgress<string>? progress = null)
    {
        RequireAdmin();
        progress?.Report("Starting TermService...");
        ServiceControl.Start("TermService", TimeSpan.FromSeconds(30));
        try { ServiceControl.Start("SessionEnv", TimeSpan.FromSeconds(20)); } catch { }
        try { ServiceControl.Start("UmRdpService", TimeSpan.FromSeconds(20)); } catch { }
    }

    private static void RequireAdmin()
    {
        if (!Elevation.IsAdmin)
            throw new InvalidOperationException("Administrator rights are required to install RDP Wrapper. Restart the program as administrator.");
    }

    internal static (bool Supported, string? Updated) InspectIni(string path, string termsrvVersion)
    {
        var supported = false;
        var hasSlInit = false;
        var hasSlPolicy = false;
        string? updated = null;
        var inSection = false;
        var inMain = false;

        foreach (var raw in File.ReadLines(path))
        {
            var line = raw.Trim();
            if (line.Length == 0 || line.StartsWith(';')) continue;

            if (line.StartsWith('[') && line.EndsWith(']'))
            {
                var name = line[1..^1];
                inSection = name.Equals(termsrvVersion, StringComparison.OrdinalIgnoreCase);
                inMain = name.Equals("Main", StringComparison.OrdinalIgnoreCase);
                if (name.Equals("SLPolicy", StringComparison.OrdinalIgnoreCase)) hasSlPolicy = true;
                continue;
            }

            if (inMain && line.StartsWith("Updated=", StringComparison.OrdinalIgnoreCase))
                updated = line["Updated=".Length..].Trim();

            if (!inSection) continue;
            if (line.StartsWith("SingleUserPatch.x64=1", StringComparison.OrdinalIgnoreCase) ||
                line.StartsWith("SingleUserPatch.x86=1", StringComparison.OrdinalIgnoreCase))
                supported = true;
            if (line.StartsWith("SLInitHook.x64=1", StringComparison.OrdinalIgnoreCase) ||
                line.StartsWith("SLInitHook.x86=1", StringComparison.OrdinalIgnoreCase))
                hasSlInit = true;
        }

        var modern = Version.TryParse(termsrvVersion, out var version) && version.Build >= 19041;
        if (modern)
            supported = supported && hasSlInit && hasSlPolicy;

        return (supported, updated);
    }

    private static async Task DownloadIniAsync(IProgress<string>? progress, CancellationToken token)
    {
        Exception? lastError = null;

        foreach (var url in IniUrls)
        {
            try
            {
                progress?.Report($"Downloading rdpwrap.ini: {url}");
                var text = await Downloader.DownloadStringAsync(url, token);
                if (!text.Contains("[Main]", StringComparison.OrdinalIgnoreCase) ||
                    !text.Contains("SingleUserPatch", StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException("The file does not look like rdpwrap.ini.");

                var temp = CachedIni + ".tmp";
                await File.WriteAllTextAsync(temp, text, new UTF8Encoding(false), token);
                File.Move(temp, CachedIni, overwrite: true);
                await ApplyBundledPatchAsync(progress, token);

                var (ok, updated) = InspectIni(CachedIni, GetTermsrvVersion());
                progress?.Report($"INI updated ({updated ?? "?"}); current build supported: {(ok ? "yes" : "NO")}.");
                return;
            }
            catch (Exception ex)
            {
                lastError = ex;
                progress?.Report($"Mirror unavailable: {ex.Message}");
            }
        }

        if (File.Exists(CachedIni))
        {
            progress?.Report("All mirrors are unavailable - using the saved rdpwrap.ini.");
            await ApplyBundledPatchAsync(progress, token);
            return;
        }

        throw new InvalidOperationException("Could not download rdpwrap.ini from any mirror.", lastError);
    }

    /// <summary>
    /// Upstream rdpwrap.ini sometimes lags a fresh Windows update by days.
    /// If the downloaded ini has no section for the current termsrv build but
    /// this app bundles one, append it (upstream sections are never replaced).
    /// </summary>
    private static async Task ApplyBundledPatchAsync(IProgress<string>? progress, CancellationToken token)
    {
        if (!File.Exists(CachedIni)) return;

        var termsrv = GetTermsrvVersion();
        var iniText = await File.ReadAllTextAsync(CachedIni, token);
        if (!IniBundledPatches.TryApplyToText(iniText, termsrv, out var patched)) return;

        await File.WriteAllTextAsync(CachedIni, patched, new UTF8Encoding(false), token);
        progress?.Report($"Bundled patch applied for termsrv {termsrv} (upstream ini does not have this build yet).");
    }

    private static string RunInstaller(string arguments, IProgress<string>? progress)
    {
        var psi = new ProcessStartInfo
        {
            FileName = InstallerExe,
            Arguments = arguments,
            WorkingDirectory = ToolsBin,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8
        };

        using var process = Process.Start(psi)
            ?? throw new InvalidOperationException("Could not start RDPWInst.exe.");

        var stdout = process.StandardOutput.ReadToEnd();
        var stderr = process.StandardError.ReadToEnd();
        if (!process.WaitForExit(180_000))
        {
            try { process.Kill(entireProcessTree: true); } catch { }
            throw new TimeoutException("RDPWInst.exe did not finish within 3 minutes.");
        }

        var text = (stdout + Environment.NewLine + stderr).Trim();
        Logger.Info($"RDPWInst {arguments} (exit {process.ExitCode}): {text}");
        return text;
    }

    private static void BackupCurrentState(IProgress<string>? progress)
    {
        try
        {
            Directory.CreateDirectory(AppPaths.Backup);

            var version = GetTermsrvVersion();
            var source = Path.Combine(Environment.SystemDirectory, "termsrv.dll");
            var backup = Path.Combine(AppPaths.Backup, $"termsrv-{version}.dll.bak");
            if (File.Exists(source) && !File.Exists(backup))
            {
                File.Copy(source, backup);
                progress?.Report($"Backup of termsrv.dll: {backup}");
            }

            var serviceDllFile = Path.Combine(AppPaths.Backup, "TermService-ServiceDll.txt");
            if (!File.Exists(serviceDllFile))
            {
                File.WriteAllText(serviceDllFile,
                    $"ServiceDll={ReadServiceDll()}{Environment.NewLine}Created={DateTime.Now:O}{Environment.NewLine}");
            }

            if (File.Exists(ProgramFilesIni))
            {
                var iniBackup = Path.Combine(AppPaths.Backup, $"rdpwrap-{DateTime.Now:yyyyMMdd-HHmmss}.ini");
                File.Copy(ProgramFilesIni, iniBackup, overwrite: true);
            }
        }
        catch (Exception ex)
        {
            Logger.Warn("Could not create backups: " + ex.Message);
        }
    }
}
