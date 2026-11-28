using System.ComponentModel;
using System.Runtime.InteropServices;

namespace RdpBotManager.Core;

/// <summary>Service management through SCM (advapi32), without a dependency on System.ServiceProcess.</summary>
public static class ServiceControl
{
    private const uint ScManagerConnect = 0x0001;
    private const uint ServiceQueryStatus = 0x0004;
    private const uint ServiceStart = 0x0010;
    private const uint ServiceStop = 0x0020;

    private const uint ServiceStopped = 0x00000001;
    private const uint ServiceStartPending = 0x00000002;
    private const uint ServiceStopPending = 0x00000003;
    private const uint ServiceRunning = 0x00000004;

    private const uint ServiceControlStop = 0x00000001;
    private const int ErrorServiceNotActive = 1062;
    private const int ErrorServiceAlreadyRunning = 1056;

    [StructLayout(LayoutKind.Sequential)]
    private struct SERVICE_STATUS
    {
        public uint ServiceType;
        public uint CurrentState;
        public uint ControlsAccepted;
        public uint Win32ExitCode;
        public uint ServiceSpecificExitCode;
        public uint CheckPoint;
        public uint WaitHint;
    }

    [DllImport("advapi32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern IntPtr OpenSCManager(string? machineName, string? databaseName, uint access);

    [DllImport("advapi32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern IntPtr OpenService(IntPtr manager, string serviceName, uint access);

    [DllImport("advapi32.dll", SetLastError = true)]
    private static extern bool QueryServiceStatus(IntPtr service, ref SERVICE_STATUS status);

    [DllImport("advapi32.dll", SetLastError = true)]
    private static extern bool ControlService(IntPtr service, uint control, ref SERVICE_STATUS status);

    [DllImport("advapi32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern bool StartService(IntPtr service, int argumentCount, string[]? arguments);

    [DllImport("advapi32.dll", SetLastError = true)]
    private static extern bool CloseServiceHandle(IntPtr handle);

    public static bool IsRunning(string serviceName)
    {
        try
        {
            return QueryState(serviceName) == ServiceRunning;
        }
        catch
        {
            return false;
        }
    }

    public static uint? QueryState(string serviceName)
    {
        var manager = OpenSCManager(null, null, ScManagerConnect);
        if (manager == IntPtr.Zero) return null;

        var service = IntPtr.Zero;
        try
        {
            service = OpenService(manager, serviceName, ServiceQueryStatus);
            if (service == IntPtr.Zero) return null;

            var status = new SERVICE_STATUS();
            return QueryServiceStatus(service, ref status) ? status.CurrentState : null;
        }
        finally
        {
            if (service != IntPtr.Zero) CloseServiceHandle(service);
            CloseServiceHandle(manager);
        }
    }

    public static void Start(string serviceName, TimeSpan timeout)
    {
        var manager = OpenSCManager(null, null, ScManagerConnect);
        if (manager == IntPtr.Zero)
            throw new Win32Exception(Marshal.GetLastWin32Error(), "OpenSCManager");

        var service = IntPtr.Zero;
        try
        {
            service = OpenService(manager, serviceName, ServiceStart | ServiceQueryStatus);
            if (service == IntPtr.Zero)
                throw new Win32Exception(Marshal.GetLastWin32Error(), $"OpenService {serviceName}");

            if (!StartService(service, 0, null))
            {
                var error = Marshal.GetLastWin32Error();
                if (error != ErrorServiceAlreadyRunning)
                    throw new Win32Exception(error, $"StartService {serviceName}");
            }
        }
        finally
        {
            if (service != IntPtr.Zero) CloseServiceHandle(service);
            CloseServiceHandle(manager);
        }

        WaitForState(serviceName, ServiceRunning, timeout);
    }

    public static void Stop(string serviceName, TimeSpan timeout)
    {
        var manager = OpenSCManager(null, null, ScManagerConnect);
        if (manager == IntPtr.Zero)
            throw new Win32Exception(Marshal.GetLastWin32Error(), "OpenSCManager");

        var service = IntPtr.Zero;
        try
        {
            service = OpenService(manager, serviceName, ServiceStop | ServiceQueryStatus);
            if (service == IntPtr.Zero)
                throw new Win32Exception(Marshal.GetLastWin32Error(), $"OpenService {serviceName}");

            var status = new SERVICE_STATUS();
            if (!ControlService(service, ServiceControlStop, ref status))
            {
                var error = Marshal.GetLastWin32Error();
                if (error != ErrorServiceNotActive)
                    throw new Win32Exception(error, $"ControlService {serviceName}");
            }
        }
        finally
        {
            if (service != IntPtr.Zero) CloseServiceHandle(service);
            CloseServiceHandle(manager);
        }

        WaitForState(serviceName, ServiceStopped, timeout);
    }

    /// <summary>
    /// Restarts TermService together with its dependent services.
    /// All active RDP sessions are disconnected.
    /// </summary>
    public static void RestartTermService(IProgress<string>? progress = null)
    {
        progress?.Report("Stopping UmRdpService...");
        TryStop("UmRdpService", TimeSpan.FromSeconds(20));
        progress?.Report("Stopping SessionEnv...");
        TryStop("SessionEnv", TimeSpan.FromSeconds(20));

        progress?.Report("Stopping TermService...");
        Stop("TermService", TimeSpan.FromSeconds(40));
        Thread.Sleep(800);

        progress?.Report("Starting TermService...");
        Start("TermService", TimeSpan.FromSeconds(40));
        Thread.Sleep(800);

        progress?.Report("Starting SessionEnv...");
        TryStart("SessionEnv", TimeSpan.FromSeconds(20));
        progress?.Report("Starting UmRdpService...");
        TryStart("UmRdpService", TimeSpan.FromSeconds(20));
    }

    private static void WaitForState(string serviceName, uint desired, TimeSpan timeout)
    {
        var deadline = DateTime.UtcNow + timeout;
        while (DateTime.UtcNow < deadline)
        {
            var state = QueryState(serviceName);
            if (state == desired) return;
            if (state == null) break;
            Thread.Sleep(350);
        }

        var current = QueryState(serviceName);
        throw new TimeoutException($"Service {serviceName} did not reach state {desired} (current: {current?.ToString() ?? "unknown"}).");
    }

    private static void TryStop(string name, TimeSpan timeout)
    {
        try
        {
            var state = QueryState(name);
            if (state is null or ServiceStopped) return;
            Stop(name, timeout);
        }
        catch (Exception ex)
        {
            Logger.Warn($"Could not stop {name}: {ex.Message}");
        }
    }

    private static void TryStart(string name, TimeSpan timeout)
    {
        try
        {
            if (QueryState(name) is null) return;
            if (IsRunning(name)) return;
            Start(name, timeout);
        }
        catch (Exception ex)
        {
            Logger.Warn($"Could not start {name}: {ex.Message}");
        }
    }
}
