namespace RdpBotManager;

/// <summary>
/// Every application path is rooted at the folder that contains the exe.
/// Nothing is written to %APPDATA%, %LOCALAPPDATA%, or drive C: (except the
/// RDP Wrapper system component installed by its own installer).
/// </summary>
public static class AppPaths
{
    /// <summary>Launch folder. For a single-file publish this is the exe folder.</summary>
    public static string Root { get; } = AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);

    public static string ConfigFile => Path.Combine(Root, "config.json");
    public static string Profiles => Path.Combine(Root, "profiles");
    public static string Logs => Path.Combine(Root, "logs");
    public static string Tools => Path.Combine(Root, "tools");
    public static string RdpWrapDir => Path.Combine(Tools, "rdpwrap");
    public static string Backup => Path.Combine(Root, "backup");

    public static void EnsureCreated()
    {
        Directory.CreateDirectory(Root);
        Directory.CreateDirectory(Profiles);
        Directory.CreateDirectory(Logs);
        Directory.CreateDirectory(Tools);
        Directory.CreateDirectory(RdpWrapDir);
        Directory.CreateDirectory(Backup);
    }

    /// <summary>.rdp file name for a profile (invalid characters replaced).</summary>
    public static string RdpFile(string username) => Path.Combine(Profiles, SafeName(username) + ".rdp");

    public static string SafeName(string name)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var chars = name.Select(c => invalid.Contains(c) ? '_' : c).ToArray();
        return new string(chars);
    }
}
