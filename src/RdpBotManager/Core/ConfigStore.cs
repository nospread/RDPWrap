using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using RdpBotManager.Models;

namespace RdpBotManager.Core;

/// <summary>Loads/saves config.json and wraps passwords with DPAPI.</summary>
public sealed class ConfigStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        PropertyNameCaseInsensitive = true
    };

    public AppConfig Config { get; private set; } = new();

    public void Load()
    {
        try
        {
            if (!File.Exists(AppPaths.ConfigFile))
            {
                Config = new AppConfig();
                Save();
                Logger.Info("Created a new config.json");
                return;
            }

            var json = File.ReadAllText(AppPaths.ConfigFile, Encoding.UTF8);
            Config = JsonSerializer.Deserialize<AppConfig>(json, JsonOptions) ?? new AppConfig();
            Config.Settings ??= new AppSettings();
            Config.Profiles ??= new List<BotProfile>();

            if (ConfigMigrations.Apply(Config))
            {
                try { Save(); }
                catch { /* Save() already logged the error. */ }
                Logger.Info($"Configuration migrated to version {Config.Version}");
            }

            Logger.Info($"Configuration loaded: {Config.Profiles.Count} profiles");
        }
        catch (Exception ex)
        {
            Logger.Error("Could not read config.json, creating a backup", ex);
            try
            {
                var broken = Path.Combine(AppPaths.Root, $"config.corrupt-{DateTime.Now:yyyyMMdd-HHmmss}.json");
                if (File.Exists(AppPaths.ConfigFile))
                    File.Move(AppPaths.ConfigFile, broken, overwrite: true);
            }
            catch
            {
                // ignore
            }

            Config = new AppConfig();
            Save();
        }
    }

    public void Save()
    {
        try
        {
            AppPaths.EnsureCreated();
            var json = JsonSerializer.Serialize(Config, JsonOptions);
            var tmp = AppPaths.ConfigFile + ".tmp";
            File.WriteAllText(tmp, json, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
            File.Move(tmp, AppPaths.ConfigFile, overwrite: true);
        }
        catch (Exception ex)
        {
            Logger.Error("Could not save config.json", ex);
            throw;
        }
    }

    /// <summary>Encrypts a password and returns Base64 for storage in JSON.</summary>
    public string Protect(string plaintext)
    {
        if (string.IsNullOrEmpty(plaintext)) return "";
        var bytes = Encoding.UTF8.GetBytes(plaintext);
        return Convert.ToBase64String(Dpapi.Protect(bytes));
    }

    /// <summary>Decrypts a password. Returns null if DPAPI cannot (different user/machine).</summary>
    public string? Unprotect(string protectedBase64)
    {
        if (string.IsNullOrEmpty(protectedBase64)) return null;
        try
        {
            var bytes = Convert.FromBase64String(protectedBase64);
            return Encoding.UTF8.GetString(Dpapi.Unprotect(bytes));
        }
        catch (Exception ex)
        {
            Logger.Warn("Could not decrypt the profile password: " + ex.Message);
            return null;
        }
    }
}
