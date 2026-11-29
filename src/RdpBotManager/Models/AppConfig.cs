namespace RdpBotManager.Models;

/// <summary>Root object of config.json.</summary>
public sealed class AppConfig
{
    public int Version { get; set; } = 1;
    public AppSettings Settings { get; set; } = new();
    public List<BotProfile> Profiles { get; set; } = new();
}

/// <summary>Global settings shared by all profiles.</summary>
public sealed class AppSettings
{
    /// <summary>RDP window width in pixels.</summary>
    public int Width { get; set; } = 1280;

    /// <summary>RDP window height in pixels.</summary>
    public int Height { get; set; } = 720;

    /// <summary>Drive letter redirected into the session (without a colon).</summary>
    public string DriveLetter { get; set; } = "D";

    /// <summary>Whether to redirect the selected drive.</summary>
    public bool RedirectDrive { get; set; } = true;

    /// <summary>RDP listener port.</summary>
    public int Port { get; set; } = 3389;

    /// <summary>
    /// HKCU\Software\Microsoft\Terminal Server Client\RemoteDesktop_SuppressWhenMinimized = 2.
    /// Prevents Windows from pausing session rendering when the mstsc window is minimized.
    /// </summary>
    public bool SuppressWhenMinimized { get; set; } = true;

    /// <summary>Launch mstsc elevated (by default it is launched through explorer, without elevation).</summary>
    public bool LaunchMstscElevated { get; set; }

    /// <summary>Session status refresh interval, seconds.</summary>
    public int RefreshSeconds { get; set; } = 3;

    /// <summary>
    /// Use a 1024x576 16-bit RDP profile and reduce visual effects.
    /// This lowers RDP client CPU and memory usage while keeping Roblox and Natro running.
    /// </summary>
    public bool LowResourceMode { get; set; } = true;

    public AppSettings Clone() => (AppSettings)MemberwiseClone();
}

/// <summary>One local user + parameters for their RDP connection.</summary>
public sealed class BotProfile
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");

    /// <summary>Local Windows account name.</summary>
    public string Username { get; set; } = "";

    /// <summary>Display name in the list.</summary>
    public string DisplayName { get; set; } = "";

    /// <summary>Loopback address unique to the profile (127.0.0.2, 127.0.0.3, ...).</summary>
    public string Host { get; set; } = "127.0.0.2";

    /// <summary>Password encrypted with DPAPI (Base64). Tied to the current Windows user.</summary>
    public string PasswordProtected { get; set; } = "";

    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

    public string EffectiveName => string.IsNullOrWhiteSpace(DisplayName) ? Username : DisplayName;
}
