using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Text;

namespace RdpBotManager.Core;

/// <summary>
/// Wrapper around Windows DPAPI (CryptProtectData / CryptUnprotectData).
/// Passwords are encrypted with the current Windows user's key and cannot be
/// read on another machine or under another account — this is intentional.
/// </summary>
public static class Dpapi
{
    private const int CryptProtectUiForbidden = 0x1;

    // Additional entropy: the ciphertext cannot be moved to another application,
    // even if that application runs under the same user.
    private static readonly byte[] Entropy = Encoding.UTF8.GetBytes("RdpBotManager::config::v1");

    [StructLayout(LayoutKind.Sequential)]
    private struct DataBlob
    {
        public int Size;
        public IntPtr Data;
    }

    [DllImport("crypt32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern bool CryptProtectData(
        ref DataBlob dataIn,
        string? description,
        ref DataBlob optionalEntropy,
        IntPtr reserved,
        IntPtr promptStruct,
        int flags,
        out DataBlob dataOut);

    [DllImport("crypt32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern bool CryptUnprotectData(
        ref DataBlob dataIn,
        IntPtr description,
        ref DataBlob optionalEntropy,
        IntPtr reserved,
        IntPtr promptStruct,
        int flags,
        out DataBlob dataOut);

    [DllImport("kernel32.dll")]
    private static extern IntPtr LocalFree(IntPtr handle);

    public static byte[] Protect(byte[] plain)
    {
        if (plain.Length == 0) return Array.Empty<byte>();
        return Transform(plain, protect: true);
    }

    public static byte[] Unprotect(byte[] cipher)
    {
        if (cipher.Length == 0) return Array.Empty<byte>();
        return Transform(cipher, protect: false);
    }

    private static byte[] Transform(byte[] input, bool protect)
    {
        var inHandle = GCHandle.Alloc(input, GCHandleType.Pinned);
        var entropyHandle = GCHandle.Alloc(Entropy, GCHandleType.Pinned);
        try
        {
            var inBlob = new DataBlob { Size = input.Length, Data = inHandle.AddrOfPinnedObject() };
            var entropyBlob = new DataBlob { Size = Entropy.Length, Data = entropyHandle.AddrOfPinnedObject() };

            var ok = protect
                ? CryptProtectData(ref inBlob, "RdpBotManager", ref entropyBlob, IntPtr.Zero, IntPtr.Zero, CryptProtectUiForbidden, out var outBlob)
                : CryptUnprotectData(ref inBlob, IntPtr.Zero, ref entropyBlob, IntPtr.Zero, IntPtr.Zero, CryptProtectUiForbidden, out outBlob);

            if (!ok)
                throw new Win32Exception(Marshal.GetLastWin32Error());

            try
            {
                var result = new byte[outBlob.Size];
                Marshal.Copy(outBlob.Data, result, 0, outBlob.Size);
                return result;
            }
            finally
            {
                LocalFree(outBlob.Data);
            }
        }
        finally
        {
            inHandle.Free();
            entropyHandle.Free();
        }
    }
}
