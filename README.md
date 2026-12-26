# RDP Bot Manager

**Run multiple Roblox Bee Swarm Simulator accounts with Natro Macro on one Windows PC.**

RDP Bot Manager is built mainly for **Roblox Bee Swarm Simulator** farming with
**Natro Macro**. It gives every bot its own Windows desktop, so several accounts can
run at the same time without interfering with each other.

Modern dark interface with a custom title bar, rounded cards, and iOS-style switches.

![RDP Bot Manager](docs/screenshot.png)

[Download the latest release](https://github.com/nospread/RDPWrap/releases/latest)

## Quick start

1. Download the release ZIP and extract it to a normal folder, for example
   `C:\RDPBotManager`. Do not run it from inside the ZIP.
2. Run `RdpBotManager.exe` and approve the administrator prompt.
3. If multi-session is off, click **Enable multi-session** and wait for it to finish.
4. Click **+ Add profile**. Keep the suggested name, click **Generate**, then **Create**.
5. Click **Start**. In the new RDP window, open Roblox and Natro Macro.
6. **Minimize** the RDP window. Do not close it: closing it disconnects the session.
7. Repeat for each additional account.

## Performance mode (on by default)

- Keeps your selected resolution and **32-bit color**. The default is **1920x1080**
  because Natro Macro requires it.
- Keeps smart sizing on, so the RDP window can be resized without cropping the desktop.
- Disables audio, clipboard redirection, font smoothing, themes, persistent bitmap
  cache, network auto-detection, and RDP compression.
- Applies "best performance" visual settings to bot profiles after they sign out.
- For the biggest savings, set **Roblox graphics quality to 1** and cap **Natro FPS to 30**.
- After installing Roblox and Natro, you can turn off **Drive redirection** in
  Settings to save a little more CPU.
- RAM is the real limit: 8 GB is enough for 1-2 bots, 16 GB for 2-4, 32 GB for more.
  The RDP session is light; Roblox is the main consumer.
- Turn off performance mode in **Settings** if you need clipboard or audio.

## Requirements

- Windows 10 or Windows 11 **x64** with administrator rights.
- Internet access during the first RDP Wrapper setup.
- Roblox and Natro Macro installed separately (they are not included).
- One Roblox account per profile.

## Troubleshooting

| Problem | What to do |
|---|---|
| Multi-session is not enabled | Click **Enable multi-session**. If it still fails, click **Update INI**. |
| Stopped working after a Windows update | Click **Update INI**, then **Check**. Version 1.2.1 bundles a patch for termsrv `10.0.26100.10248` (Dec 2026 update), which the upstream ini did not have yet; **Update INI** applies it automatically. |
| RDP asks for the password on Start | Make sure the profile password was saved from **Add profile**; **Start** now signs in automatically with the saved password on the same Windows account and PC. |
| Roblox is not installed in the RDP window | Install it inside that RDP session. Each bot has its own Windows desktop. |
| Natro stops when the window is minimized | Keep **Performance mode** on and **minimize** the RDP window instead of closing it. |
| Access denied | Close the app and run `RdpBotManager.exe` as administrator. |
| Antivirus flags RDP Wrapper | RDP Wrapper is a known third-party tool. Add an exclusion only if you trust it. |

## Important

- **Minimize, do not close** the RDP window. Closing it disconnects the bot.
- **Start** signs in with the saved profile password automatically. The password
  is protected with Windows DPAPI for the current Windows account and PC.
- If `config.json` is lost, profiles are restored from `profiles/*.rdp` on startup.
  Enter the bot password once if asked.
- Upgrading from 1.1.0 updates the old 1280x720 or 1024x576 default resolution
  to 1920x1080 once. Custom resolutions are kept.
- After connecting, Windows may lock your normal screen. Unlock it with your Windows password.
- RDP Wrapper may be detected by antivirus software as a hack tool.
- Automating Roblox may violate the Roblox Terms of Service. Use at your own risk.
- Not affiliated with Roblox Corporation, Natro, or Stas'M Corp.

## Build from source (optional)

Requires .NET SDK 8.0 or newer:

```powershell
.\build.ps1
```

The portable build is written to `dist\win-x64\`. The release EXE is self-contained;
users do not need to install .NET.

## Credits and license

- [RDP Wrapper Library](https://github.com/stascorp/rdpwrap) by Stas'M Corp.
- [rdpwrap.ini](https://github.com/sebaxakerhtc/rdpwrap.ini) by sebaxakerhtc and contributors.

MIT. See [LICENSE](LICENSE) and [NOTICE](NOTICE).
