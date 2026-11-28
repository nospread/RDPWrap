using System.Text;

namespace RdpBotManager.Core;

/// <summary>Simple thread-safe log in the logs folder next to the exe.</summary>
public static class Logger
{
    private static readonly object Gate = new();

    public static string FilePath => Path.Combine(AppPaths.Logs, $"app-{DateTime.Now:yyyyMMdd}.log");

    public static void Info(string message) => Write("INFO ", message);
    public static void Warn(string message) => Write("WARN ", message);

    public static void Error(string message, Exception? ex = null)
        => Write("ERROR", ex == null ? message : $"{message}: {ex}");

    private static void Write(string level, string message)
    {
        var line = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [{level}] {message}";
        try
        {
            lock (Gate)
            {
                Directory.CreateDirectory(AppPaths.Logs);
                File.AppendAllText(FilePath, line + Environment.NewLine, Encoding.UTF8);
            }
        }
        catch
        {
            // Logging must never crash the application (for example, a read-only folder).
        }

        System.Diagnostics.Debug.WriteLine(line);
    }

    /// <summary>Deletes logs older than 14 days so the folder does not grow forever.</summary>
    public static void Trim(int keepDays = 14)
    {
        try
        {
            if (!Directory.Exists(AppPaths.Logs)) return;
            var cutoff = DateTime.Now.AddDays(-keepDays);
            foreach (var file in Directory.EnumerateFiles(AppPaths.Logs, "app-*.log"))
            {
                if (File.GetLastWriteTime(file) < cutoff)
                    File.Delete(file);
            }
        }
        catch
        {
            // not critical
        }
    }
}
