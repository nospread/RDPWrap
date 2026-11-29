# RDP Bot Manager 1.1.0

Low resource mode for Roblox Bee Swarm Simulator farming with Natro Macro.

## What's new

- **Low resource mode** is enabled by default.
- RDP desktops now run at 1024x576 with 16-bit color.
- Low resource mode disables audio, clipboard redirection, font smoothing, themes,
  persistent bitmap cache, and network auto-detection.
- Bot Windows profiles receive "best performance" visual settings after they sign out.
- README rewritten for regular users and focused on Roblox Bee Swarm Simulator + Natro Macro.

## In the archive

- `RdpBotManager.exe` - self-contained single-file build; .NET is not required.
- `README.md`, `LICENSE`, `NOTICE`, `docs/screenshot.png`.

## Requirements

- Windows 10/11 x64 and administrator rights.
- Internet access during the first RDP Wrapper installation.
- Roblox and Natro Macro installed separately; they are not included.
- RDP Wrapper is installed to `C:\Program Files\RDP Wrapper` (system component).

## SHA-256 checksums

- `RdpBotManager-v1.1.0-win-x64.zip`: `FD65E937366DDBA237F2BE6E82E8781D79B4AE2677172F128877FFAE66B445E1`
- `RdpBotManager.exe`: `823A8801575267D19DF6657A21F31F9424AAF31D674ADE51607596EC68E488EB`

## Important

- Closing the mstsc window disconnects the session. Minimize it instead.
- After connecting, the local console may lock. Unlock it with your Windows password.
- RDP Wrapper may be detected by antivirus software as a hack tool.
- Automating Roblox may violate the Roblox Terms of Service.
- Not affiliated with Roblox Corporation, Natro, or Stas'M Corp.

Full documentation: https://github.com/nospread/RDPWrap#readme
