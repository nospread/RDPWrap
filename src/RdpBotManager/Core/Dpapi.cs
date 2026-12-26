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
        IntPtr optionalEntropy,
        IntPtr reserved,
        IntPtr promptStruct,
        int flags,
        out DataBlob dataOut);

    [DllImport("crypt32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern bool CryptUnprotectData(
        ref DataBlob dataIn,
        IntPtr description,
        IntPtr optionalEntropy,
        IntPtr reserved,
        IntPtr promptStruct,
        int flags,
        out DataBlob dataOut);

    [DllImport("kernel32.dll")]
    private static extern IntPtr LocalFree(IntPtr handle);

    public static byte[] Protect(byte[] plain)
    {
        if (plain.Length == 0) return Array.Empty<byte>();
        return Transform(plain, protect: true, "RdpBotManager", Entropy);
    }

    public static byte[] Unprotect(byte[] cipher)
    {
        if (cipher.Length == 0) return Array.Empty<byte>();
        return Transform(cipher, protect: false, null, Entropy);
    }

    /// <summary>
    /// Encrypts a password for the <c>password 51:b:</c> value of an .rdp file.
    /// mstsc uses Unicode plaintext and the DPAPI description "psw" with no
    /// additional entropy; the blob is tied to the current Windows user.
    /// </summary>
    public static byte[] ProtectRdpPassword(string password)
    {
        if (string.IsNullOrEmpty(password)) return Array.Empty<byte>();
        return Transform(Encoding.Unicode.GetBytes(password), protect: true, "psw", entropy: null);
    }

    /// <summary>Decrypts an RDP password blob (used by the self-test to verify the format).</summary>
    public static string UnprotectRdpPassword(byte[] cipher)
    {
        if (cipher.Length == 0) return "";
        return Encoding.Unicode.GetString(Transform(cipher, protect: false, null, entropy: null));
    }

    private static byte[] Transform(byte[] input, bool protect, string? description, byte[]? entropy)
    {
        var inHandle = GCHandle.Alloc(input, GCHandleType.Pinned);
        var entropyHandle = default(GCHandle);
        var entropyPtr = IntPtr.Zero;
        try
        {
            var inBlob = new DataBlob { Size = input.Length, Data = inHandle.AddrOfPinnedObject() };

            if (entropy is { Length: > 0 })
            {
                entropyHandle = GCHandle.Alloc(entropy, GCHandleType.Pinned);
                var entropyBlob = new DataBlob
                {
                    Size = entropy.Length,
                    Data = entropyHandle.AddrOfPinnedObject()
                };
                entropyPtr = Marshal.AllocHGlobal(Marshal.SizeOf<DataBlob>());
                Marshal.StructureToPtr(entropyBlob, entropyPtr, false);
            }

            DataBlob outBlob;
            var ok = protect
                ? CryptProtectData(ref inBlob, description, entropyPtr, IntPtr.Zero, IntPtr.Zero, CryptProtectUiForbidden, out outBlob)
                : CryptUnprotectData(ref inBlob, IntPtr.Zero, entropyPtr, IntPtr.Zero, IntPtr.Zero, CryptProtectUiForbidden, out outBlob);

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
            if (entropyPtr != IntPtr.Zero) Marshal.FreeHGlobal(entropyPtr);
            if (entropyHandle.IsAllocated) entropyHandle.Free();
            inHandle.Free();
        }
    }
}
