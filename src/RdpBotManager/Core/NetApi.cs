using System.Runtime.InteropServices;

namespace RdpBotManager.Core;

/// <summary>P/Invoke for netapi32.dll: local users and groups.</summary>
internal static class NetApi
{
    public const uint NerrSuccess = 0;
    public const uint NerrUserNotFound = 2221;
    public const uint NerrBadUsername = 2202;
    public const uint NerrUserExists = 2224;
    public const uint NerrPasswordTooShort = 2245;
    public const uint NerrPasswordTooLong = 2246;
    public const uint ErrorAccessDenied = 5;
    public const uint ErrorMemberInAlias = 1378;

    public const uint UserPrivUser = 1;
    public const uint UfScript = 0x0001;
    public const uint UfDontExpirePasswd = 0x10000;

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    public struct USER_INFO_1
    {
        [MarshalAs(UnmanagedType.LPWStr)] public string Name;
        [MarshalAs(UnmanagedType.LPWStr)] public string Password;
        public uint PasswordAge;
        public uint Privilege;
        [MarshalAs(UnmanagedType.LPWStr)] public string? HomeDir;
        [MarshalAs(UnmanagedType.LPWStr)] public string? Comment;
        public uint Flags;
        [MarshalAs(UnmanagedType.LPWStr)] public string? ScriptPath;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    public struct USER_INFO_1003
    {
        [MarshalAs(UnmanagedType.LPWStr)] public string Password;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct USER_INFO_1008
    {
        public uint Flags;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    public struct LOCALGROUP_MEMBERS_INFO_3
    {
        [MarshalAs(UnmanagedType.LPWStr)] public string DomainAndName;
    }

    [DllImport("netapi32.dll", CharSet = CharSet.Unicode)]
    public static extern uint NetUserAdd(string? serverName, uint level, ref USER_INFO_1 buffer, out uint parameterError);

    [DllImport("netapi32.dll", CharSet = CharSet.Unicode)]
    public static extern uint NetUserDel(string? serverName, string userName);

    [DllImport("netapi32.dll", CharSet = CharSet.Unicode)]
    public static extern uint NetUserGetInfo(string? serverName, string userName, uint level, out IntPtr buffer);

    [DllImport("netapi32.dll", EntryPoint = "NetUserSetInfo", CharSet = CharSet.Unicode)]
    public static extern uint NetUserSetInfoPassword(string? serverName, string userName, uint level, ref USER_INFO_1003 buffer, out uint parameterError);

    [DllImport("netapi32.dll", EntryPoint = "NetUserSetInfo", CharSet = CharSet.Unicode)]
    public static extern uint NetUserSetInfoFlags(string? serverName, string userName, uint level, ref USER_INFO_1008 buffer, out uint parameterError);

    [DllImport("netapi32.dll", CharSet = CharSet.Unicode)]
    public static extern uint NetLocalGroupAddMembers(string? serverName, string groupName, uint level, ref LOCALGROUP_MEMBERS_INFO_3 buffer, uint totalEntries);

    [DllImport("netapi32.dll", CharSet = CharSet.Unicode)]
    public static extern uint NetLocalGroupDelMembers(string? serverName, string groupName, uint level, ref LOCALGROUP_MEMBERS_INFO_3 buffer, uint totalEntries);

    [DllImport("netapi32.dll")]
    public static extern uint NetApiBufferFree(IntPtr buffer);
}
