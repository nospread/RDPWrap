namespace RdpBotManager.Core;

/// <summary>
/// Bundled rdpwrap.ini sections for termsrv.dll builds that are newer than
/// the upstream sebaxakerhtc/rdpwrap.ini. A section is appended only when the
/// downloaded ini has no section for the exact current termsrv version, so a
/// newer upstream ini always wins. Entries are added after a Windows update
/// ships a new termsrv.dll before upstream catches up.
/// </summary>
public static class IniBundledPatches
{
    // termsrv 10.0.26100.10248 (Windows update of 2026-12-22, KB5143579 /
    // KB5135565). Derived from 10.0.26100.9818 by signature search in the new
    // binary (WinSxS copy of both builds was compared):
    // - every x64 code site (LocalOnly, SingleUser, DefPolicy, SLInitHook)
    //   moved by exactly +0x350 and the original instruction bytes are intact;
    // - the SLInit .data globals are referenced from CSLQuery_Initialize at
    //   unchanged addresses, so the -SLInit section is copied verbatim.
    private const string Section10248 = """
        [10.0.26100.10248]
        LocalOnlyPatch.x64=1
        LocalOnlyOffset.x64=9FDB1
        LocalOnlyCode.x64=jmpshort
        SingleUserPatch.x64=1
        SingleUserOffset.x64=AC92B
        SingleUserCode.x64=mov_eax_1_nop_2
        DefPolicyPatch.x64=1
        DefPolicyOffset.x64=A9ACD
        DefPolicyCode.x64=CDefPolicy_Query_r9d_rdi_jmp
        SLInitHook.x64=1
        SLInitOffset.x64=C0AE8
        SLInitFunc.x64=New_CSLQuery_Initialize

        [10.0.26100.10248-SLInit]
        bInitialized.x64      =135350
        bServerSku.x64        =135354
        lMaxUserSessions.x64  =135358
        bAppServerAllowed.x64 =135360
        bRemoteConnAllowed.x64=13536C
        bMultimonAllowed.x64  =135370
        ulMaxDebugSessions.x64=135378
        bFUSEnabled.x64       =13537C
        """;

    private static readonly Dictionary<string, string> Sections =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["10.0.26100.10248"] = Section10248
        };

    public static bool HasPatch(string termsrvVersion) =>
        !string.IsNullOrWhiteSpace(termsrvVersion) && Sections.ContainsKey(termsrvVersion);

    /// <summary>
    /// Appends the bundled section for <paramref name="termsrvVersion"/> when
    /// the ini text does not already contain that section. Idempotent.
    /// </summary>
    /// <returns>true if the text was modified</returns>
    public static bool TryApplyToText(string iniText, string termsrvVersion, out string newText)
    {
        newText = iniText;
        if (string.IsNullOrWhiteSpace(termsrvVersion) ||
            !Sections.TryGetValue(termsrvVersion, out var section) ||
            HasSection(iniText, termsrvVersion))
            return false;

        // rdpwrap's INI parser splits lines on CRLF only; LF-only lines are
        // invisible to it, so the appended block must use CRLF endings.
        var sectionCrlf = section.Trim().Replace("\r\n", "\n").Replace("\n", "\r\n");
        newText = iniText.TrimEnd() +
                  "\r\n\r\n; Added by RDP Bot Manager (bundled patch; upstream ini has no section for this build yet)\r\n" +
                  sectionCrlf + "\r\n";
        return true;
    }

    private static bool HasSection(string iniText, string sectionName)
    {
        var header = "[" + sectionName + "]";
        foreach (var rawLine in iniText.Split('\n'))
        {
            if (rawLine.Trim().Equals(header, StringComparison.OrdinalIgnoreCase))
                return true;
        }
        return false;
    }
}
