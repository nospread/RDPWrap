# RDP Bot Manager 1.2.0

Modern dark interface redesign.

## What's new

- New Apple-style dark theme with a custom borderless title bar (macOS traffic
  light buttons), rounded cards, soft shadows, and centered status pill.
- iOS-style toggle switches in Settings and the New profile dialog.
- Motion design: staggered profile list entrance, hover and press feedback,
  modal fade/scale animation, and a subtle toggle knob stretch. Windows
  "Show animations" setting is respected, with reduced-motion support.
- Redesigned Settings, Add profile, and Password dialogs, plus the status card
  with multi-session details and a full-height **Check** button.
- Log panel can be toggled from the footer.
- Version bumped to 1.2.0.

## In the archive

- `RdpBotManager.exe` - self-contained single-file build; .NET is not required.
- `README.md`, `LICENSE`, `NOTICE`, `docs/screenshot.png`.

## Requirements

- Windows 10/11 x64 and administrator rights.
- Internet access during the first RDP Wrapper installation.
- Roblox and Natro Macro installed separately; they are not included.
- RDP Wrapper is installed to `C:\Program Files\RDP Wrapper` (system component).

## SHA-256 checksums

- `RdpBotManager-v1.2.0-win-x64.zip`: `E76A2583D1CADCFBCD3A749D9B0BEC47AAB0F7FDEAD799476CD2C59F39E46F57`
- `RdpBotManager.exe`: `06FEB3EEBAF250D15446F5F80E90EC6B9EAEBED980B8D805494AD3157B5F0FA4`

## Important

- Closing the mstsc window disconnects the session. Minimize it instead.
- Natro Macro needs 1920x1080. Performance mode keeps that resolution and enables
  smart sizing so the window can still be resized.
- After connecting, the local console may lock. Unlock it with your Windows password.
- RDP Wrapper may be detected by antivirus software as a hack tool.
- Automating Roblox may violate the Roblox Terms of Service.
- Not affiliated with Roblox Corporation, Natro, or Stas'M Corp.

Full documentation: https://github.com/nospread/RDPWrap#readme
