# RDP Bot Manager 1.1.1

Hotfix for lost profiles and a safer performance mode for Natro Macro.

## What's new

- On startup, the app checks `profiles\*.rdp` and restores missing profiles to the
  list. The username and host are read from each `.rdp` file, and existing profiles
  are not duplicated.
- If the password is not in `config.json`, the app asks for it once when the restored
  profile is started.
- Performance mode no longer changes resolution or color depth. It keeps your
  configured resolution and 32-bit color. The default is **1920x1080** for Natro Macro.
- Performance mode disables audio, clipboard redirection, font smoothing, themes,
  persistent bitmap cache, network auto-detection, and RDP compression.
- The Settings checkbox is now called **Performance mode**.
- Existing configs that still use the old 1280x720 or 1024x576 default are updated
  once to 1920x1080 for Natro Macro. Custom resolutions are kept.
- Version bumped to 1.1.1.

## In the archive

- `RdpBotManager.exe` - self-contained single-file build; .NET is not required.
- `README.md`, `LICENSE`, `NOTICE`, `docs/screenshot.png`.

## Requirements

- Windows 10/11 x64 and administrator rights.
- Internet access during the first RDP Wrapper installation.
- Roblox and Natro Macro installed separately; they are not included.
- RDP Wrapper is installed to `C:\Program Files\RDP Wrapper` (system component).

## SHA-256 checksums

- `RdpBotManager-v1.1.1-win-x64.zip`: `EC8EDEEA6FB967D986553D7FE63EC034C3BBB1AEFEB3B987D8A825CE201D9AFD`
- `RdpBotManager.exe`: `B8EE850EE9AAF2342B9395B9CC0D4333B8A0F7FCB3B9A5FED857217059FA4A8E`

## Important

- Closing the mstsc window disconnects the session. Minimize it instead.
- Natro Macro needs 1920x1080. Keep the default resolution; performance mode no
  longer changes it.
- After connecting, the local console may lock. Unlock it with your Windows password.
- RDP Wrapper may be detected by antivirus software as a hack tool.
- Automating Roblox may violate the Roblox Terms of Service.
- Not affiliated with Roblox Corporation, Natro, or Stas'M Corp.

Full documentation: https://github.com/nospread/RDPWrap#readme
