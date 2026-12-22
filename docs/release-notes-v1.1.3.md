# RDP Bot Manager 1.1.3

Fixes multi-session after the December 2026 Windows update
(termsrv.dll `10.0.26100.10248`).

## What's new

- Bundled `rdpwrap.ini` patch for termsrv `10.0.26100.10248`. The upstream
  rdpwrap.ini did not have this build yet, so RDP Wrapper applied no patches
  and multi-session stopped working after the update. Clicking
  **Update INI** now appends the bundled section automatically when the
  downloaded ini lacks the current build (existing upstream sections are
  never replaced). Offsets were derived from the previous build
  (`10.0.26100.9818`): all x64 code sites moved by `+0x350` with the original
  instruction bytes intact, and the SLInit data globals are unchanged.
  The appended block uses CRLF line endings, which rdpwrap's INI parser
  requires.
- Version bumped to 1.1.3.
- Notes: stascorp/rdpwrap itself has no newer release than v1.6.2 (2017);
  it works across Windows builds through the INI offsets, so only the INI
  needed updating.

## In the archive

- `RdpBotManager.exe` - self-contained single-file build; .NET is not required.
- `README.md`, `LICENSE`, `NOTICE`, `docs/screenshot.png`.

## Requirements

- Windows 10/11 x64 and administrator rights.
- Internet access during the first RDP Wrapper installation.
- Roblox and Natro Macro installed separately; they are not included.
- RDP Wrapper is installed to `C:\Program Files\RDP Wrapper` (system component).

## SHA-256 checksums

- `RdpBotManager-v1.1.3-win-x64.zip`: `1752D4778F96D7B7FDEA434F0ECD6AFD034A4D4B62A446038FC5E4E9A5F8CD22`
- `RdpBotManager.exe`: `25E292955E97675BD08A2A3BB5957CE2B20F3A7C1EEF440E9AFEFC813E030267`

## Important

- Closing the mstsc window disconnects the session. Minimize it instead.
- Natro Macro needs 1920x1080. Performance mode keeps that resolution and enables
  smart sizing so the window can still be resized.
- After connecting, the local console may lock. Unlock it with your Windows password.
- RDP Wrapper may be detected by antivirus software as a hack tool.
- Automating Roblox may violate the Roblox Terms of Service.
- Not affiliated with Roblox Corporation, Natro, or Stas'M Corp.

Full documentation: https://github.com/nospread/RDPWrap#readme
