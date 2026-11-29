# RDP Bot Manager 1.1.2

Hotfix for cropped RDP windows.

## What's new

- RDP smart sizing is enabled again, so the window can be resized without cropping
  the 1920x1080 desktop. The configured resolution and 32-bit color are unchanged.
- Performance mode keeps the other optimizations from 1.1.1.
- Version bumped to 1.1.2.

## In the archive

- `RdpBotManager.exe` - self-contained single-file build; .NET is not required.
- `README.md`, `LICENSE`, `NOTICE`, `docs/screenshot.png`.

## Requirements

- Windows 10/11 x64 and administrator rights.
- Internet access during the first RDP Wrapper installation.
- Roblox and Natro Macro installed separately; they are not included.
- RDP Wrapper is installed to `C:\Program Files\RDP Wrapper` (system component).

## SHA-256 checksums

- `RdpBotManager-v1.1.2-win-x64.zip`: `58334169AB2FED8EDA6CA0E9DFB1BAB89EA6779E61A3E46CB1C43D742D53B5E7`
- `RdpBotManager.exe`: `84FE257B63E81972241C0D79740D525424A4EDFD17ECEE3FF4FC32F3F1BAB6A1`

## Important

- Closing the mstsc window disconnects the session. Minimize it instead.
- Natro Macro needs 1920x1080. Performance mode keeps that resolution and enables
  smart sizing so the window can still be resized.
- After connecting, the local console may lock. Unlock it with your Windows password.
- RDP Wrapper may be detected by antivirus software as a hack tool.
- Automating Roblox may violate the Roblox Terms of Service.
- Not affiliated with Roblox Corporation, Natro, or Stas'M Corp.

Full documentation: https://github.com/nospread/RDPWrap#readme
