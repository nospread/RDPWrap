using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using RdpBotManager.Models;

namespace RdpBotManager.Core;

/// <summary>Starts mstsc, manages saved credentials, and reports session states.</summary>
public static class SessionManager
{
    public static List<WtsSession> GetSessions()
    {
        var result = new List<WtsSession>();
        if (!WtsApi.WTSEnumerateSessions(IntPtr.Zero, 0, 1, out var pointer, out var count))
            return result;

        try
        {
            var size = Marshal.SizeOf<WtsApi.WTS_SESSION_INFO>();
            for (var i = 0; i < count; i++)
            {
                var info = Marshal.PtrToStructure<WtsApi.WTS_SESSION_INFO>(IntPtr.Add(pointer, i * size));
                var user = WtsApi.QueryUserName(info.SessionId);
                var domain = WtsApi.QueryDomainName(info.SessionId);
                result.Add(new WtsSession(info.SessionId, user, domain, info.State, info.StationName ?? ""));
            }
        }
        finally
        {
            WtsApi.WTSFreeMemory(pointer);
        }

        return result;
    }

    public static WtsSession? FindSession(string username)
    {
        return GetSessions()
            .Where(s => !string.IsNullOrEmpty(s.Username) && s.Username.Equals(username, StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(s => s.State == WtsConnectState.Active)
            .FirstOrDefault();
    }

    /// <summary>Ends all sessions of the specified user (equivalent to logoff).</summary>
    public static void Logoff(string username)
    {
        var sessions = GetSessions()
            .Where(s => !string.IsNullOrEmpty(s.Username) && s.Username.Equals(username, StringComparison.OrdinalIgnoreCase))
            .ToList();

        foreach (var session in sessions)
        {
            var ok = WtsApi.WTSLogoffSession(IntPtr.Zero, session.SessionId, false);
            if (!ok)
            {
                // Fallback through logoff.exe.
                try
                {
                    var psi = new ProcessStartInfo
                    {
                        FileName = "logoff.exe",
                        Arguments = session.SessionId.ToString(),
                        UseShellExecute = false,
                        CreateNoWindow = true
                    };
                    using var proc = Process.Start(psi);
                    proc?.WaitForExit(5000);
                }
                catch (Exception ex)
                {
                    Logger.Warn($"logoff.exe for session {session.SessionId} failed: {ex.Message}");
                }
            }

            Logger.Info($"Ended session {session.SessionId} of user {username}");
        }
    }

    /// <summary>
    /// Saves credentials to Credential Manager (target TERMSRV/host), writes the .rdp file, and starts mstsc.
    /// </summary>
    public static void Launch(BotProfile profile, string password, AppSettings settings)
    {
        var rdpPath = RdpFileWriter.Write(profile, settings, password);

        var target = $"TERMSRV/{profile.Host}";
        var user = CredentialStore.QualifiedUserName(profile.Username);
        if (!CredentialStore.Store(target, user, password))
            throw new InvalidOperationException("Could not save credentials to Credential Manager.");

        var psi = new ProcessStartInfo
        {
            WorkingDirectory = AppPaths.Root,
            UseShellExecute = settings.LaunchMstscElevated,
            CreateNoWindow = true
        };

        if (settings.LaunchMstscElevated)
        {
            psi.FileName = "mstsc.exe";
            psi.Arguments = $"\"{rdpPath}\"";
        }
        else
        {
            // explorer.exe starts mstsc in the interactive user's context,
            // i.e. without elevation, even if the manager itself is running as admin.
            psi.FileName = "explorer.exe";
            psi.Arguments = $"\"{rdpPath}\"";
            psi.UseShellExecute = false;
        }

        using var process = Process.Start(psi)
            ?? throw new InvalidOperationException("Could not start mstsc.exe.");

        Logger.Info($"Starting RDP: {profile.Username} -> {profile.Host}:{settings.Port}, profile {rdpPath}");
    }

    public static void DeleteCredentials(string host)
    {
        CredentialStore.Delete($"TERMSRV/{host}");
    }
}

/// <summary>Writes to Windows Credential Manager (CredWrite) with a cmdkey fallback.</summary>
internal static class CredentialStore
{
    private const uint CredTypeGeneric = 1;
    private const uint CredPersistLocalMachine = 2;

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct CREDENTIAL
    {
        public uint Flags;
        public uint Type;
        [MarshalAs(UnmanagedType.LPWStr)] public string TargetName;
        [MarshalAs(UnmanagedType.LPWStr)] public string? Comment;
        public System.Runtime.InteropServices.ComTypes.FILETIME LastWritten;
        public uint CredentialBlobSize;
        public IntPtr CredentialBlob;
        public uint Persist;
        public uint AttributeCount;
        public IntPtr Attributes;
        [MarshalAs(UnmanagedType.LPWStr)] public string? TargetAlias;
        [MarshalAs(UnmanagedType.LPWStr)] public string UserName;
    }

    [DllImport("advapi32.dll", EntryPoint = "CredWriteW", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool CredWrite(ref CREDENTIAL credential, uint flags);

    [DllImport("advapi32.dll", EntryPoint = "CredDeleteW", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool CredDelete(string target, uint type, uint flags);

    public static string QualifiedUserName(string username)
    {
        var name = username.Trim();
        return name.Contains('\\') ? name : $"{Environment.MachineName}\\{name}";
    }

    public static bool Store(string target, string userName, string password)
    {
        var bytes = Encoding.Unicode.GetBytes(password);
        var handle = GCHandle.Alloc(bytes, GCHandleType.Pinned);
        try
        {
            var credential = new CREDENTIAL
            {
                Flags = 0,
                Type = CredTypeGeneric,
                TargetName = target,
                Comment = "RDP Bot Manager",
                CredentialBlobSize = (uint)bytes.Length,
                CredentialBlob = handle.AddrOfPinnedObject(),
                Persist = CredPersistLocalMachine,
                AttributeCount = 0,
                Attributes = IntPtr.Zero,
                TargetAlias = null,
                UserName = userName
            };

            if (CredWrite(ref credential, 0))
                return true;

            Logger.Warn($"CredWrite failed (code {Marshal.GetLastWin32Error()}), trying cmdkey.");
        }
        catch (Exception ex)
        {
            Logger.Warn("CredWrite: " + ex.Message);
        }
        finally
        {
            handle.Free();
        }

        return StoreWithCmdKey(target, userName, password);
    }

    public static void Delete(string target)
    {
        try { CredDelete(target, CredTypeGeneric, 0); } catch { }

        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = "cmdkey.exe",
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true
            };
            psi.ArgumentList.Add($"/delete:{target}");
            using var p = Process.Start(psi);
            p?.WaitForExit(5000);
        }
        catch
        {
            // not critical
        }
    }

    private static bool StoreWithCmdKey(string target, string userName, string password)
    {
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = "cmdkey.exe",
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            psi.ArgumentList.Add($"/generic:{target}");
            psi.ArgumentList.Add($"/user:{userName}");
            psi.ArgumentList.Add($"/pass:{password}");

            using var p = Process.Start(psi);
            if (p == null) return false;
            p.WaitForExit(10_000);
            var ok = p.HasExited && p.ExitCode == 0;
            if (!ok) Logger.Warn($"cmdkey exited with code {(p.HasExited ? p.ExitCode : -1)}");
            return ok;
        }
        catch (Exception ex)
        {
            Logger.Warn("cmdkey: " + ex.Message);
            return false;
        }
    }
}
