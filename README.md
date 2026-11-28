# RDP Bot Manager

**Run multiple Roblox Bee Swarm Simulator accounts with Natro Macro on one Windows PC.**

RDP Bot Manager creates a separate local Windows desktop for each bot. You can run
Roblox and Natro Macro in each desktop, minimize the window, and keep farming in the
background.

> For Windows 10/11 x64. Roblox and Natro Macro are **not** included.
> This project is not affiliated with Roblox, Natro, or RDP Wrapper.

![RDP Bot Manager](docs/screenshot.png)

## What it does

- Creates a separate local Windows user for every bot.
- Opens a separate RDP window for every user, so the bots do not interfere.
- Keeps the RDP session rendering when you minimize the window, so Natro Macro can
  continue to see the game screen.
- Saves passwords encrypted on your PC.
- Installs and updates RDP Wrapper for you (one click).

## What you need

- Windows 10 or Windows 11 **x64** (Pro or Enterprise is recommended).
- Administrator rights on the PC.
- Internet access for the first RDP Wrapper setup.
- Roblox and Natro Macro installed (download them separately).
- One Roblox account per bot.

## Quick start

1. Download the latest release ZIP and extract it to a normal folder, for example
   `C:\RDPBotManager` or your Desktop. Do not run it from inside the ZIP.
2. Run `RdpBotManager.exe` and approve the administrator prompt.
3. If the status says **Multi-session is not enabled**, click **Enable multi-session**
   and wait for it to finish. This installs RDP Wrapper and the latest configuration.
4. Click **+ Add profile**. Keep the suggested username, click **Generate** for a
   password, and click **Create**. The app creates a local Windows account for the bot.
5. Click **Start**. A separate RDP window opens for that account.
6. Inside the RDP window, open Roblox and Natro Macro and start farming.
7. **Minimize** the RDP window. Do not close it: closing the window disconnects the
   session and stops the game rendering.
8. Repeat steps 4–7 for each additional account.

> After the first RDP connection, Windows may lock your normal local screen. Unlock it
> with your usual Windows password. The RDP sessions keep running in the background.

## Important tips

- **Use one Roblox account per profile.** Do not log in to the same account twice.
- **Install Roblox and Natro inside each RDP session.** A new Windows user has its own
  desktop and its own installed programs.
- **Use the redirected drive.** In Settings you can choose a drive (for example `D`).
  Inside the RDP session it appears as `\\tsclient\D`, so you can keep installers there.
- **Minimize, do not close.** Closing the RDP window disconnects the session. If you
  need to stop a bot, use the **Stop** button.
- **Keep the manager open** if you want to see live session status. Closing the manager
  does not close the RDP windows, but you will lose the status view.
- **Passwords stay on this PC.** They are encrypted with your Windows account (DPAPI).
  If you move `config.json` to another PC, you will need to enter the passwords again.

## Troubleshooting

| Problem | What to do |
|---|---|
| Status says multi-session is not enabled after installation | Click **Check**. If it still fails, click **Update INI**. |
| Multi-session stopped working after a Windows update | Click **Update INI**, then **Check**. |
| RDP window opens but Roblox is not installed | Install Roblox inside that RDP session. Each Windows user has a separate desktop. |
| Natro Macro stops when the window is minimized | Open **Settings** and make sure **Keep rendering while minimized** is enabled. Then minimize the window instead of closing it. |
| "Access denied" or cannot create a user | Close the app and run `RdpBotManager.exe` as administrator. |
| Username is rejected | Use up to 20 characters: Latin letters, digits, dot, hyphen, or underscore. Do not use reserved names such as `Administrator` or `Guest`. |
| Antivirus flags RDP Wrapper | RDP Wrapper is a known third-party tool that changes Windows remote desktop behavior. Add an exclusion only if you trust it. |
| Windows Home | It may work, but Windows Home is not officially supported. |

## How it works

Windows client editions normally allow only one remote desktop session at a time.
RDP Wrapper removes that limit. RDP Bot Manager installs RDP Wrapper, downloads the
latest community `rdpwrap.ini`, creates a local user for each bot, and opens a separate
`mstsc` window for that user.

The app does not modify Roblox or Natro Macro. It only prepares the Windows sessions.

## Portable folder

Everything the app creates stays next to `RdpBotManager.exe`:

- `config.json` — settings and profiles (passwords are encrypted).
- `profiles\` — generated `.rdp` connection files.
- `logs\` — application logs.
- `tools\` — cached RDP Wrapper files.
- `backup\` — backups made before RDP Wrapper updates.

You can move the whole folder to another location. Do not delete files while the app
or an RDP session is running.

## Build from source (optional)

You need the .NET SDK 8.0 or newer.

```powershell
.\build.ps1
```

The portable build is written to `dist\win-x64\`. The release EXE is self-contained;
users do not need to install .NET.

## Notes

- RDP Wrapper is a third-party system component. Some antivirus programs may flag it.
  Use it at your own risk.
- Automating Roblox may violate the Roblox Terms of Service. Use it at your own risk.
- Natro Macro is a separate third-party program. Download it from its official source.
- This project is not affiliated with Roblox Corporation, Natro, or Stas'M Corp.

## Credits

- [RDP Wrapper Library](https://github.com/stascorp/rdpwrap) by Stas'M Corp.
- [rdpwrap.ini](https://github.com/sebaxakerhtc/rdpwrap.ini) by sebaxakerhtc and contributors.
- Built with .NET 8 and Windows Forms.

## License

MIT. See [LICENSE](LICENSE). Third-party components are described in [NOTICE](NOTICE).
