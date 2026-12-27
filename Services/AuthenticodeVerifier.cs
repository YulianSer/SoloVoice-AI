using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;

namespace SoloVoice.Services;

public enum AuthenticodeStatus
{
    ValidTrusted = 0,
    Unsigned = 1,
    InvalidOrTampered = 2
}

/// <summary>
/// Cryptographic SHA-256 and Win32 Authenticode (WinVerifyTrust) integrity verifier for downloaded executables.
/// Ensures auto-updates and driver installers are never executed if tampered, corrupted, or untrusted.
/// </summary>
public static class AuthenticodeVerifier
{
    private const uint WTD_UI_NONE = 2;
    private const uint WTD_REVOKE_WHOLECHAIN = 1;
    private const uint WTD_CHOICE_FILE = 1;
    private const uint WTD_STATEACTION_VERIFY = 1;
    private const uint WTD_STATEACTION_CLOSE = 2;
    private const uint WTD_CACHE_ONLY_URL_RETRIEVAL = 0x00001000;

    private const int TRUST_E_NOSIGNATURE = unchecked((int)0x800B0100);
    private const int TRUST_E_SUBJECT_FORM_UNKNOWN = unchecked((int)0x800B0003);
    private const int TRUST_E_PROVIDER_UNKNOWN = unchecked((int)0x800B0001);

    private static readonly Guid WINTRUST_ACTION_GENERIC_VERIFY_V2 =
        new("00AAC56B-CD44-11d0-8CC2-00C04FC295EE");

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct WINTRUST_FILE_INFO
    {
        public uint cbStruct;
        public IntPtr pcwszFilePath;
        public IntPtr hFile;
        public IntPtr pgKnownSubject;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct WINTRUST_DATA
    {
        public uint cbStruct;
        public IntPtr pPolicyCallbackData;
        public IntPtr pSIPClientData;
        public uint dwUIChoice;
        public uint fdwRevocationChecks;
        public uint dwUnionChoice;
        public IntPtr pFile;
        public uint dwStateAction;
        public IntPtr hWVTStateData;
        public IntPtr pwszURLReference;
        public uint dwProvFlags;
        public uint dwUIContext;
        public IntPtr pSignatureSettings;
    }

    [DllImport("wintrust.dll", ExactSpelling = true, PreserveSig = true, CharSet = CharSet.Unicode)]
    private static extern int WinVerifyTrust(IntPtr hwnd, [In] ref Guid pgActionID, [In] ref WINTRUST_DATA pWVTData);

    public static bool IsTrustedHttpsUrl(string? url, params string[] allowedHostSuffixes)
    {
        if (string.IsNullOrWhiteSpace(url) || !Uri.TryCreate(url, UriKind.Absolute, out Uri? uri))
            return false;

        if (!string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
            return false;

        string host = uri.Host;
        if (string.IsNullOrWhiteSpace(host))
            return false;

        foreach (string suffix in allowedHostSuffixes)
        {
            if (string.Equals(host, suffix, StringComparison.OrdinalIgnoreCase) ||
                host.EndsWith("." + suffix, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    public static bool TryNormalizeSha256Hex(string? raw, out string normalizedHex)
    {
        normalizedHex = "";
        if (string.IsNullOrWhiteSpace(raw))
            return false;

        string trimmed = raw.Trim();
        if (trimmed.StartsWith("sha256:", StringComparison.OrdinalIgnoreCase))
            trimmed = trimmed[7..].Trim();

        if (trimmed.Length != 64)
            return false;

        for (int i = 0; i < 64; i++)
        {
            char c = trimmed[i];
            bool isHex = (c >= '0' && c <= '9') || (c >= 'a' && c <= 'f') || (c >= 'A' && c <= 'F');
            if (!isHex)
                return false;
        }

        normalizedHex = trimmed.ToLowerInvariant();
        return true;
    }

    public static string ComputeFileSha256Hex(string filePath)
    {
        using var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read, 65536);
        byte[] hash = SHA256.HashData(stream);
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    public static bool HasValidPeHeader(string filePath)
    {
        try
        {
            using var fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read);
            if (fs.Length < 65536)
                return false;

            Span<byte> dos = stackalloc byte[64];
            if (fs.ReadAtLeast(dos, 64, throwOnEndOfStream: false) < 64)
                return false;

            if (dos[0] != (byte)'M' || dos[1] != (byte)'Z')
                return false;

            int peOffset = BitConverter.ToInt32(dos[60..64]);
            if (peOffset < 64 || peOffset + 4 > fs.Length)
                return false;

            fs.Position = peOffset;
            Span<byte> sig = stackalloc byte[4];
            if (fs.ReadAtLeast(sig, 4, throwOnEndOfStream: false) < 4)
                return false;

            return sig[0] == (byte)'P' && sig[1] == (byte)'E' && sig[2] == 0 && sig[3] == 0;
        }
        catch
        {
            return false;
        }
    }

    public static AuthenticodeStatus VerifyExecutableSignature(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
            return AuthenticodeStatus.InvalidOrTampered;

        IntPtr filePathPtr = Marshal.StringToCoTaskMemUni(filePath);
        IntPtr fileInfoPtr = IntPtr.Zero;
        Guid action = WINTRUST_ACTION_GENERIC_VERIFY_V2;
        WINTRUST_DATA wtd = default;
        bool stateOpened = false;

        try
        {
            var fileInfo = new WINTRUST_FILE_INFO
            {
                cbStruct = (uint)Marshal.SizeOf<WINTRUST_FILE_INFO>(),
                pcwszFilePath = filePathPtr,
                hFile = IntPtr.Zero,
                pgKnownSubject = IntPtr.Zero
            };

            fileInfoPtr = Marshal.AllocHGlobal(Marshal.SizeOf<WINTRUST_FILE_INFO>());
            Marshal.StructureToPtr(fileInfo, fileInfoPtr, fDeleteOld: false);

            wtd = new WINTRUST_DATA
            {
                cbStruct = (uint)Marshal.SizeOf<WINTRUST_DATA>(),
                dwUIChoice = WTD_UI_NONE,
                fdwRevocationChecks = WTD_REVOKE_WHOLECHAIN,
                dwUnionChoice = WTD_CHOICE_FILE,
                pFile = fileInfoPtr,
                dwStateAction = WTD_STATEACTION_VERIFY,
                dwProvFlags = WTD_CACHE_ONLY_URL_RETRIEVAL
            };

            stateOpened = true;
            int hr = WinVerifyTrust(new IntPtr(-1), ref action, ref wtd);
            if (hr == 0)
                return AuthenticodeStatus.ValidTrusted;

            if (hr == TRUST_E_NOSIGNATURE || hr == TRUST_E_SUBJECT_FORM_UNKNOWN || hr == TRUST_E_PROVIDER_UNKNOWN)
                return AuthenticodeStatus.Unsigned;

            return AuthenticodeStatus.InvalidOrTampered;
        }
        catch
        {
            return AuthenticodeStatus.InvalidOrTampered;
        }
        finally
        {
            if (stateOpened && fileInfoPtr != IntPtr.Zero)
            {
                try
                {
                    wtd.dwStateAction = WTD_STATEACTION_CLOSE;
                    WinVerifyTrust(new IntPtr(-1), ref action, ref wtd);
                }
                catch { }
            }
            if (fileInfoPtr != IntPtr.Zero)
                Marshal.FreeHGlobal(fileInfoPtr);
            if (filePathPtr != IntPtr.Zero)
                Marshal.FreeCoTaskMem(filePathPtr);
        }
    }

    /// <summary>
    /// Validates a downloaded Windows installer executable:
    ///   1) Non-empty valid PE32/PE32+ header &amp; exact expected byte size.
    ///   2) Exact SHA-256 cryptographic digest match whenever expectedSha256Hex is available.
    ///   3) WinVerifyTrust Authenticode check: rejects any invalid/tampered signature immediately,
    ///      and requires either a valid trusted Authenticode signature OR a verified official SHA-256 digest.
    /// </summary>
    public static bool VerifyDownloadedExecutable(
        string filePath,
        long expectedSizeBytes,
        string? expectedSha256Hex,
        bool requireSignatureWhenHashMissing,
        out string failureReason)
    {
        failureReason = "";

        if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
        {
            failureReason = "Installer file missing.";
            return false;
        }

        long actualLen = new FileInfo(filePath).Length;
        if (actualLen < 65536 || (expectedSizeBytes > 0 && actualLen != expectedSizeBytes))
        {
            failureReason = $"File size mismatch (actual={actualLen}, expected={expectedSizeBytes}).";
            return false;
        }

        if (!HasValidPeHeader(filePath))
        {
            failureReason = "Invalid PE executable header.";
            return false;
        }

        bool hasVerifiedSha256 = false;
        if (TryNormalizeSha256Hex(expectedSha256Hex, out string expectedNorm))
        {
            string actualSha = ComputeFileSha256Hex(filePath);
            if (!string.Equals(actualSha, expectedNorm, StringComparison.OrdinalIgnoreCase))
            {
                failureReason = $"SHA-256 mismatch (expected={expectedNorm}, actual={actualSha}).";
                return false;
            }
            hasVerifiedSha256 = true;
        }

        AuthenticodeStatus sigStatus = VerifyExecutableSignature(filePath);
        if (sigStatus == AuthenticodeStatus.InvalidOrTampered)
        {
            failureReason = "Authenticode digital signature is invalid or tampered.";
            return false;
        }

        if (sigStatus == AuthenticodeStatus.Unsigned && requireSignatureWhenHashMissing && !hasVerifiedSha256)
        {
            failureReason = "Executable is unsigned and lacks a verified SHA-256 release digest.";
            return false;
        }

        return true;
    }
}
