using System.Security.Principal;
using System.Text;
using RdpBotManager.Models;

namespace RdpBotManager.Core;

/// <summary>
/// Creates/deletes local accounts and manages membership in the
/// "Remote Desktop Users" group (by SID, not by name — the group name is
/// localized on non-English Windows).
/// </summary>
public static class UserManager
{
    private const string RdpGroupSid = "S-1-5-32-555";
    private static readonly HashSet<string> ReservedNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "administrator", "admin", "guest", "defaultaccount", "defaultuser0",
        "wdagutilityaccount", "system", "local service", "network service",
        "default", "public", "all users", "current", "desktop.ini"
    };

    public static bool ValidateUsername(string username, out string error)
    {
        error = "";
        if (string.IsNullOrWhiteSpace(username))
        {
            error = "Username cannot be empty.";
            return false;
        }

        if (username.Length > 20)
        {
            error = "A Windows username cannot be longer than 20 characters.";
            return false;
        }

        if (!System.Text.RegularExpressions.Regex.IsMatch(username, @"^[A-Za-z0-9][A-Za-z0-9._-]*$"))
        {
            error = "Use Latin letters, digits, dot, hyphen, and underscore. The name must start with a letter or digit.";
            return false;
        }

        if (username.EndsWith('.'))
        {
            error = "Username cannot end with a dot.";
            return false;
        }

        if (ReservedNames.Contains(username))
        {
            error = $"The name \"{username}\" is reserved by Windows.";
            return false;
        }

        if (username.Equals(Environment.UserName, StringComparison.OrdinalIgnoreCase))
        {
            error = "You cannot use the current account name.";
            return false;
        }

        return true;
    }

    public static bool Exists(string username)
    {
        var rc = NetApi.NetUserGetInfo(null, username, 1, out var buffer);
        if (buffer != IntPtr.Zero) NetApi.NetApiBufferFree(buffer);

        if (rc == NetApi.NerrSuccess) return true;
        if (rc == NetApi.NerrUserNotFound) return false;
        throw new InvalidOperationException($"Could not check user \"{username}\": {Describe(rc)}");
    }

    /// <summary>Creates a local user, enables "password never expires", and adds the user to the RDP group.</summary>
    public static void Create(string username, string password)
    {
        if (!ValidateUsername(username, out var error))
            throw new ArgumentException(error, nameof(username));

        var info = new NetApi.USER_INFO_1
        {
            Name = username,
            Password = password,
            PasswordAge = 0,
            Privilege = NetApi.UserPrivUser,
            HomeDir = null,
            Comment = "RDP Bot Manager",
            Flags = NetApi.UfScript | NetApi.UfDontExpirePasswd,
            ScriptPath = null
        };

        var rc = NetApi.NetUserAdd(null, 1, ref info, out _);
        if (rc != NetApi.NerrSuccess)
            throw new InvalidOperationException($"Could not create user \"{username}\": {Describe(rc)}");

        try
        {
            EnsurePasswordNeverExpires(username);
            EnsureRdpGroupMembership(username);
        }
        catch
        {
            // Do not leave a half-created account without RDP access.
            try { NetApi.NetUserDel(null, username); } catch { }
            throw;
        }

        Logger.Info($"Created local user {username} and added it to the RDP group");
    }

    public static void SetPassword(string username, string password)
    {
        var info = new NetApi.USER_INFO_1003 { Password = password };
        var rc = NetApi.NetUserSetInfoPassword(null, username, 1003, ref info, out _);
        if (rc != NetApi.NerrSuccess)
            throw new InvalidOperationException($"Could not change the password for \"{username}\": {Describe(rc)}");

        EnsurePasswordNeverExpires(username);
        Logger.Info($"Password for {username} updated");
    }

    public static void Delete(string username)
    {
        var rc = NetApi.NetUserDel(null, username);
        if (rc == NetApi.NerrUserNotFound) return;
        if (rc != NetApi.NerrSuccess)
            throw new InvalidOperationException($"Could not delete user \"{username}\": {Describe(rc)}");

        Logger.Info($"Deleted local user {username}");
    }

    public static void EnsureRdpGroupMembership(string username)
    {
        var group = ResolveRdpGroupName();
        var info = new NetApi.LOCALGROUP_MEMBERS_INFO_3 { DomainAndName = username };
        var rc = NetApi.NetLocalGroupAddMembers(null, group, 3, ref info, 1);

        // 1378 = already a member — not an error.
        if (rc != NetApi.NerrSuccess && rc != NetApi.ErrorMemberInAlias)
            throw new InvalidOperationException($"Could not add \"{username}\" to group \"{group}\": {Describe(rc)}");
    }

    public static void RemoveRdpGroupMembership(string username)
    {
        try
        {
            var group = ResolveRdpGroupName();
            var info = new NetApi.LOCALGROUP_MEMBERS_INFO_3 { DomainAndName = username };
            NetApi.NetLocalGroupDelMembers(null, group, 3, ref info, 1);
        }
        catch (Exception ex)
        {
            Logger.Warn($"Could not remove {username} from the RDP group: {ex.Message}");
        }
    }

    /// <summary>Localized name of the RDP group by SID S-1-5-32-555.</summary>
    public static string ResolveRdpGroupName()
    {
        try
        {
            var sid = new SecurityIdentifier(RdpGroupSid);
            var account = sid.Translate(typeof(NTAccount)).Value;
            var slash = account.IndexOf('\\');
            return slash >= 0 ? account[(slash + 1)..] : account;
        }
        catch
        {
            return "Remote Desktop Users";
        }
    }

    private static void EnsurePasswordNeverExpires(string username)
    {
        var info = new NetApi.USER_INFO_1008 { Flags = NetApi.UfScript | NetApi.UfDontExpirePasswd };
        NetApi.NetUserSetInfoFlags(null, username, 1008, ref info, out _);
    }

    /// <summary>Generates a password that satisfies the default complexity policy.</summary>
    public static string GeneratePassword(int length = 16)
    {
        const string upper = "ABCDEFGHJKLMNPQRSTUVWXYZ";
        const string lower = "abcdefghijkmnopqrstuvwxyz";
        const string digits = "23456789";
        const string symbols = "!@#%^*-_=+";
        const string all = upper + lower + digits + symbols;

        var chars = new char[length];
        chars[0] = upper[Random.Shared.Next(upper.Length)];
        chars[1] = lower[Random.Shared.Next(lower.Length)];
        chars[2] = digits[Random.Shared.Next(digits.Length)];
        chars[3] = symbols[Random.Shared.Next(symbols.Length)];

        for (var i = 4; i < length; i++)
            chars[i] = all[Random.Shared.Next(all.Length)];

        // Fisher-Yates shuffle using a cryptographic RNG.
        for (var i = length - 1; i > 0; i--)
        {
            var j = System.Security.Cryptography.RandomNumberGenerator.GetInt32(i + 1);
            (chars[i], chars[j]) = (chars[j], chars[i]);
        }

        return new string(chars);
    }

    public static string Describe(uint code) => code switch
    {
        NetApi.NerrSuccess => "success",
        NetApi.ErrorAccessDenied => "access denied (administrator rights required)",
        NetApi.NerrUserNotFound => "user not found",
        NetApi.NerrBadUsername => "invalid username",
        NetApi.NerrUserExists => "user already exists",
        NetApi.NerrPasswordTooShort => "password is too short for the local policy",
        NetApi.NerrPasswordTooLong => "password is too long",
        2247 => "password matches a previous password",
        2250 => "password fails the security policy filter",
        1378 => "user is already a member of the group",
        2227 => "account is in use (end the session first)",
        _ => $"Windows error code {code}"
    };
}
