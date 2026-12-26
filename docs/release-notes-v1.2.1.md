# RDP Bot Manager 1.2.1

Automatic sign-in and UI polish for the modern dark interface.

## What's new

- **Automatic sign-in on Start.** The saved profile password is embedded in the
  generated `.rdp` file as a DPAPI-protected `password 51:b:` value, so `mstsc`
  signs in without asking. The encrypted value is tied to the current Windows
  account and PC.
- The `.rdp` username is now qualified as `COMPUTERNAME\user`, matching the
  Credential Manager entry used by the session.
- The interface is locked to 100% scale (`SystemAware` with auto-scaling
  disabled), so layout and text stay sharp and aligned on high-DPI displays.
- New custom numeric and A-Z stepper fields in Settings for resolution, RDP
  port, and drive letter, replacing the native `NumericUpDown` and `ComboBox`.
- Refined dark UI: compact 32 px controls, macOS-style rounded cards in
  Settings, smaller switches, improved button hover/press/focus states,
  keyboard accessibility labels, and cleaner dialogs, status card, and footer.
- Self-test now covers qualified usernames and the DPAPI `.rdp` password
  round-trip.
- Version bumped to 1.2.1.

## In the archive

- `RdpBotManager.exe` - self-contained single-file build; .NET is not required.
- `README.md`, `LICENSE`, `NOTICE`, `docs/screenshot.png`.

## Requirements

- Windows 10/11 x64 and administrator rights.
- Internet access during the first RDP Wrapper installation.
- Roblox and Natro Macro installed separately; they are not included.
- RDP Wrapper is installed to `C:\Program Files\RDP Wrapper` (system component).

## SHA-256 checksums

- `RdpBotManager-v1.2.1-win-x64.zip`: `3A3E86331283A6E994D80A7B95AA69D1EC785D3C3B29C415863FD15E4A1DF810`
- `RdpBotManager.exe`: `CF980CB8CF5DEA4E1F28D4429DE809A20408870FDFDCBF34140E3B990D956AA2`

## Important

- Closing the mstsc window disconnects the session. Minimize it instead.
- Natro Macro needs 1920x1080. Performance mode keeps that resolution and enables
  smart sizing so the window can still be resized.
- After connecting, the local console may lock. Unlock it with your Windows password.
- RDP Wrapper may be detected by antivirus software as a hack tool.
- Automating Roblox may violate the Roblox Terms of Service.
- Not affiliated with Roblox Corporation, Natro, or Stas'M Corp.

Full documentation: https://github.com/nospread/RDPWrap#readme
