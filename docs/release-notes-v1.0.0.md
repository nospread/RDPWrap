# RDP Bot Manager 1.0.0

Run multiple Roblox Bee Swarm Simulator accounts with Natro Macro on one Windows PC.

## In the archive

- `RdpBotManager.exe` — self-contained single-file build; .NET is not required.
- `README.md`, `LICENSE`, `NOTICE`, `docs/screenshot.png`.

## Features

- One-click RDP Wrapper installation and updates, with the latest `rdpwrap.ini`.
- Creates local `RobloxBot_N` users and adds them to the Remote Desktop Users group.
- A separate `127.0.0.x` address and `.rdp` profile for every bot.
- Passwords: DPAPI in `config.json` plus Credential Manager for mstsc.
- Drive redirection, 1280x720 window, and `RemoteDesktop_SuppressWhenMinimized = 2`.
- All data stays next to the EXE; the whole folder can be moved.

## Requirements

- Windows 10/11 x64 and administrator rights.
- Internet access during the first RDP Wrapper installation.
- RDP Wrapper is installed to `C:\Program Files\RDP Wrapper` (system component).

## SHA-256 checksums

- `RdpBotManager-v1.0.0-win-x64.zip`: `DA173991E88B007312F9C032589621B41866084E12F61B1AF3B31202A67561B5`
- `RdpBotManager.exe`: `7748718C9577D56CB87F1095B8069C0FC4978DF2615C852FBCC8DC7F071EC05D`

## Important

- Closing the mstsc window disconnects the session. Minimize it instead.
- After connecting, the local console may lock. Unlock it with your Windows password.
- RDP Wrapper may be detected by antivirus software as a hack tool.
- Automating Roblox may violate the Roblox Terms of Service.
- Roblox and Natro Macro are not included.

Full documentation: https://github.com/nospread/RDPWrap#readme
