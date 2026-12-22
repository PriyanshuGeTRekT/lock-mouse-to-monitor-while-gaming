<div align="center">

<img src="docs/icon.png" width="96" alt="CursorCage icon">

# CursorCage

**Lock your mouse to one monitor while gaming on Windows.**<br>
A small tray app that keeps the cursor on your game's screen while the game is in front, and frees it when you Alt+Tab.

**[Download](https://github.com/PriyanshuGeTRekT/lock-mouse-to-monitor-while-gaming/releases/latest/download/CursorCage.exe)** · [Video guide](https://youtu.be/Nv9hBFilU28) · [FAQ](#faq) · [Report a bug](https://github.com/PriyanshuGeTRekT/lock-mouse-to-monitor-while-gaming/issues/new?template=bug_report.yml)

[![Latest release](https://img.shields.io/github/v/release/PriyanshuGeTRekT/lock-mouse-to-monitor-while-gaming?style=flat-square&color=22D3EE)](https://github.com/PriyanshuGeTRekT/lock-mouse-to-monitor-while-gaming/releases/latest)
[![Downloads](https://img.shields.io/github/downloads/PriyanshuGeTRekT/lock-mouse-to-monitor-while-gaming/total?style=flat-square&color=22D3EE)](https://github.com/PriyanshuGeTRekT/lock-mouse-to-monitor-while-gaming/releases)
[![Stars](https://img.shields.io/github/stars/PriyanshuGeTRekT/lock-mouse-to-monitor-while-gaming?style=flat-square&color=22D3EE)](https://github.com/PriyanshuGeTRekT/lock-mouse-to-monitor-while-gaming)
[![Build](https://img.shields.io/github/actions/workflow/status/PriyanshuGeTRekT/lock-mouse-to-monitor-while-gaming/build.yml?branch=main&style=flat-square&label=build)](https://github.com/PriyanshuGeTRekT/lock-mouse-to-monitor-while-gaming/actions/workflows/build.yml)
[![License: MIT](https://img.shields.io/github/license/PriyanshuGeTRekT/lock-mouse-to-monitor-while-gaming?style=flat-square&color=22D3EE)](LICENSE)
<br>
![Windows 10 | 11](https://img.shields.io/badge/Windows-10%20%7C%2011-22D3EE?style=flat-square&logo=windows)
![Size 365 KB](https://img.shields.io/badge/size-365%20KB-22D3EE?style=flat-square)
![No install](https://img.shields.io/badge/no-install-22D3EE?style=flat-square)
![No admin](https://img.shields.io/badge/no-admin-22D3EE?style=flat-square)

<a href="https://github.com/PriyanshuGeTRekT/lock-mouse-to-monitor-while-gaming/releases/latest"><img src="docs/banner.png" width="100%" alt="CursorCage: lock your mouse to one monitor while gaming on Windows"></a>

</div>

## Why

In borderless or windowed games the mouse can slip onto the second monitor, and one click there takes you out of the game or minimizes it. CursorCage stops the mouse from leaving the game's screen. Add a game once, and the cursor is locked to its monitor (or just to its window) whenever that game is in front. Alt+Tab, the Win key or a panic hotkey frees it again.

## What you get

- **Automatic locking per game.** Add a game's `.exe` once. The cursor is locked whenever that game is the window in front.
- **Whole monitor or game window.** Each game can lock to its whole monitor, or only to the inside of its window.
- **Free when you leave.** Alt+Tab, clicking another app, minimizing the game or pressing the **Win** key releases the cursor.
- **A panic hotkey.** `Ctrl + Alt + Pause` releases the cursor from anywhere, even while the game has focus. You can change it.
- **A lock-now hotkey.** `Ctrl + Alt + L` locks whatever app is in front, without adding a rule. Press it again to unlock.
- **The lock comes back if it's reset.** While locked, CursorCage checks every 250 ms and puts the lock back if something removed it. A tighter lock set by the game itself is left alone.
- **The state is in the tray.** The icon is in colour while the cursor is locked and grey when it's free.

> **Not tested yet:** a real multi-monitor setup, a real game, a game running as administrator, or any anti-cheat. So far CursorCage was tested on a single-monitor Windows 11 PC with Notepad and Character Map. See [What was tested](#what-was-tested).

## Install

| System | Get it |
|---|---|
| Windows 10 / 11 (64-bit) | **[CursorCage.exe](https://github.com/PriyanshuGeTRekT/lock-mouse-to-monitor-while-gaming/releases/latest/download/CursorCage.exe)** (single ~365 KB file, no installer, no admin rights) |
| Build from source | See [Build from source](#build-from-source) |

It needs the .NET Framework 4.8, which up-to-date Windows 10 and 11 already include.

> **Windows SmartScreen:** CursorCage isn't code-signed, so the first time you run it Windows may show
> *"Windows protected your PC"*. Click **More info**, then **Run anyway**. The full source is in this repo, so you can also build it yourself.

## Watch the guide

<a href="https://youtu.be/Nv9hBFilU28"><img src="https://img.youtube.com/vi/Nv9hBFilU28/maxresdefault.jpg" width="560" alt="Watch the video guide"></a>

Prefer it short? Watch the Shorts: [Short #1](https://youtube.com/shorts/rc3a-0LDvws) · [Short #2](https://youtube.com/shorts/yf2EdAVL86E)

## Screenshots

<table>
<tr>
<td align="center" width="50%"><img src="docs/main.png" width="400" alt="CursorCage main window with the cursor locked to monitor 1 and two apps in the list"><br><sub>Main window: where the cursor can go, and the apps that lock it</sub></td>
<td align="center" width="50%"><img src="docs/window-mode.png" width="400" alt="CursorCage in Game window mode with the cursor kept inside one window"><br><sub>Game window mode: the cursor stays inside the window</sub></td>
</tr>
<tr>
<td align="center"><img src="docs/settings.png" width="400" alt="CursorCage settings with hotkeys, Win key release, toast and re-check options"><br><sub>Settings: hotkeys, release options, startup</sub></td>
<td align="center"><img src="docs/tray-menu.png" width="300" alt="CursorCage tray menu with the lock status and a switch for each app"><br><img src="docs/toast.png" width="400" alt="Cursor locked toast"><br><sub>Tray menu, and the toast when the cursor locks</sub></td>
</tr>
</table>

CursorCage renders these images itself (`--screenshot`) with the PC's real monitor. The locked state in them is a preview.

## Quick start

1. Download `CursorCage.exe` and put it somewhere permanent, for example `C:\Tools\CursorCage\`.
2. Start your game, then run CursorCage.
3. Click **Add running app** and pick the game. If the game isn't running, use **Browse .exe** and pick its `.exe` (for Steam games that's usually under `C:\Program Files (x86)\Steam\steamapps\common\...`).
4. Choose **Whole monitor** or **Game window** for that game.
5. Switch to the game. A small toast confirms *Cursor locked*.
6. Alt+Tab out and the cursor is free. Go back to the game and the lock comes back.

Close the window and CursorCage keeps running in the tray. To start it when you sign in, turn on **Start with Windows** in Settings or in the tray menu.

## Features

### Rules
- A rule matches the game by its process name (for example `game.exe`), so it keeps working if the game updates or moves to another folder.
- **Whole monitor** confines the cursor to the monitor that holds most of the game window. This is the mode for borderless fullscreen.
- **Game window** confines it to the inside of the window, without the title bar. It's useful for windowed games or a game on part of an ultrawide. If the window moves or is resized, the lock follows it.
- Each rule has an on/off switch. **Auto-lock** at the top pauses every rule at once. The lock-now hotkey still works while auto-lock is paused.

### When the cursor is released
- **Another window gets focus**: Alt+Tab, a click on another app, or the game minimizing. CursorCage listens for Windows' foreground-change event and also checks as a backup in case an event is missed.
- **Win key**: Start and Win shortcuts work without fighting the lock. You can turn this off in Settings.
- **Panic hotkey** (`Ctrl + Alt + Pause`): the game stays unlocked until you switch away and come back, so the lock doesn't snap straight back on.
- **Lock-now hotkey pressed again**, or **Release now** in the window or the tray menu.
- **Locking the PC** (`Win + L`).
- **CursorCage exits**, including after an error. The one exception is a force-kill, for example from Task Manager: **if CursorCage is force-killed while locked, the box stays until you press Alt+Tab.** Starting CursorCage again clears it too.

### Hotkeys
- **Release now (panic):** `Ctrl + Alt + Pause` by default.
- **Lock the app in front now / unlock:** `Ctrl + Alt + L` by default. The lock ends when you switch away. In Settings you choose whether it locks to the whole monitor or to the window.
- To change a hotkey, open **Settings**, click its box and press the new combination. **Esc** cancels and **Backspace** clears it. If another program already uses the combination, CursorCage shows *In use by another app*.

### Toast and tray
- A small toast in the bottom-right corner says when the cursor locks, and when a hotkey or the Win key releases it. It never takes focus and clicks pass through it. Switching away with Alt+Tab doesn't show a toast. You can turn toasts off.
- **Left-click** the tray icon to open the window. **Right-click** it for the menu: lock status, your games with on/off switches, *Release cursor now*, *Pause auto-lock*, *Settings*, *Start with Windows* and *Exit*.

### Settings
| Setting | Default |
|---|---|
| Release the cursor (panic) | `Ctrl + Alt + Pause` |
| Lock the app in front now / unlock | `Ctrl + Alt + L` |
| Hotkey lock keeps the cursor in | Whole monitor (or Window) |
| Release when I press the Win key | On |
| Show a toast when the cursor locks | On |
| Re-check the lock every | 250 ms (or 100 / 500 ms) |
| Start with Windows | Off |

### Command line
| Argument | Effect |
|---|---|
| `--background` | Start in the tray without opening the window. *Start with Windows* uses this. |
| `--quit` | Close the CursorCage that's already running. This releases the cursor. |
| `--screenshot <folder>` | Render the windows to PNG at 2x using your real monitors, then exit. It never locks the cursor. |
| `--selftest <file>` | Run the automated test described below and write the results to a file. **It takes over your keyboard and cursor while it runs**, so save your work first. |

Running `CursorCage.exe` while it's already running brings up the existing window instead of starting a second copy.

## What was tested

Tested on one **single-monitor Windows 11 PC**, with **Notepad** and **Character Map** standing in for a game.

| Tested | Not tested yet |
|---|---|
| The cursor can't leave the window in *Game window* mode | A real multi-monitor setup |
| The lock is put back after another program clears it, and a tighter one is left alone | A real game |
| The lock follows the window when it moves or is resized | A game running as administrator |
| Alt+Tab, the Win key, the panic hotkey and minimizing release the cursor | Any anti-cheat |
| The lock-now hotkey, and freeing the cursor on exit | Windows 10, or any other PC |

With one monitor, *Whole monitor* covers the entire desktop. The test could only confirm that CursorCage asks Windows for the right area, not that the mouse stays off a second screen. If you try it with two monitors or with a real game, please say how it went in [Discussions](https://github.com/PriyanshuGeTRekT/lock-mouse-to-monitor-while-gaming/discussions) or in a [bug report](https://github.com/PriyanshuGeTRekT/lock-mouse-to-monitor-while-gaming/issues/new?template=bug_report.yml).

## FAQ

**Will this get me banned?**
I can't promise anything for any anti-cheat, because CursorCage hasn't been tested with one. To lock the cursor it only calls the standard Windows `ClipCursor` function, from its own process. There is no injection, no game memory access and no changes to game files. While a lock is active it also listens for the Win key with a normal Windows keyboard hook, which you can turn off in Settings (*Release when I press the Win key*). Check your game's rules on third-party tools before you use it.

**Does it work with two or three monitors?**
That's what it was made for, but it hasn't been tested on a real multi-monitor setup yet. See [What was tested](#what-was-tested).

**Does it work in exclusive fullscreen?**
Exclusive fullscreen games usually keep the mouse on their own screen already. CursorCage is meant for **borderless windowed** and **windowed** games, where the cursor slips onto the other monitor.

**The game locks the cursor itself. Do they fight?**
They shouldn't. If the game sets a lock that's *inside* CursorCage's area (for example its own window), CursorCage leaves it alone. It only puts its lock back if that was removed or made larger.

**Why is there a lock-now hotkey if rules are automatic?**
For apps you only use once in a while, like a remote desktop window, an emulator or a game you're trying out. Press `Ctrl + Alt + L` in it and the cursor stays put until you switch away.

**Does it use CPU while I play?**
Very little. While a game is locked, CursorCage does one quick check every 250 ms. When nothing is locked, it waits for Windows' focus events, with a single check every 500 ms as a backup.

**Does it need admin rights?**
No. It runs as your normal user. For games that run as administrator, see [Troubleshooting](#troubleshooting).

## Troubleshooting

- **The cursor is stuck in a box after CursorCage was force-killed.** Press Alt+Tab, or start CursorCage again. Either one clears it.
- **A hotkey shows "In use by another app".** Another program registered that combination first. Pick a different one in Settings.
- **`Ctrl + Alt + Pause` doesn't work on my keyboard.** Some compact keyboards have no Pause key or hide it behind Fn. Set another panic hotkey, for example `Ctrl + Alt + F12`.
- **The game doesn't lock.** Check that its rule is switched on and that **Auto-lock** is on. Some launchers start a second `.exe` for the real game. If so, start the game, then use **Add running app** and pick the entry that appears while you're in the game.
- **The cursor locks to the wrong monitor.** *Whole monitor* follows the monitor that holds most of the game window. Move the game to the right screen, or use *Game window* mode.
- **The game runs as administrator.** This hasn't been tested. Windows doesn't let a normal app see key presses in an elevated window, so the Win-key release may not work there. If it doesn't, try running CursorCage as administrator too.
- **"Windows protected your PC".** See the SmartScreen note under [Install](#install).
- **Reset everything.** Exit CursorCage and delete the folder `%APPDATA%\CursorCage`.

## Privacy

- **What it reads:** the name and path of the program in front, so it can match your rules, plus window sizes and your monitor layout. **Add running app** lists the programs that have a window open. It doesn't read window titles or contents.
- **Keyboard:** while a lock is active, and only with the Win-key option on, it uses a low-level keyboard hook that looks for the Win key. It doesn't record, store or block any keys.
- **What it stores:** your rules (program names and paths) and settings in `%APPDATA%\CursorCage\settings.json`. If a `settings.json` sits next to the exe, it uses that file instead (portable mode).
- **What it changes:** the area Windows lets the cursor move in. *Start with Windows* adds one value named `CursorCage` under `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`, and turning it off removes it. It never changes games or their files.
- **What it doesn't do:** it makes no network connections, has no telemetry and doesn't check for updates.

## Build from source

You need the [.NET SDK](https://dotnet.microsoft.com/download) (version 8 was used) on Windows. It builds a .NET Framework 4.8 exe with no NuGet runtime dependencies.

```bat
git clone https://github.com/PriyanshuGeTRekT/lock-mouse-to-monitor-while-gaming.git
cd lock-mouse-to-monitor-while-gaming
build.bat
```

The exe ends up in `dist\CursorCage.exe`. To regenerate the icon, run `powershell -ExecutionPolicy Bypass -File tools\make_icon.ps1`.

Project layout: `src/` holds the code (`CageEngine.cs` for the lock, `Native.cs` for the Windows calls, `AppController.cs` for the tray and hotkeys, `*Form.cs` and `Toast.cs` for the owner-drawn UI), and `docs/` holds the screenshots, icon and banner.

## More free tools by PriyanshuGeTRekT

| Tool | What it does | Platform |
|---|---|---|
| [SoundFlip](https://github.com/PriyanshuGeTRekT/SoundFlip) | Switch audio output (headset ↔ speakers) with one hotkey | Windows |
| [MicLock](https://github.com/PriyanshuGeTRekT/lock-microphone-volume-windows) | Lock your microphone volume so apps can't change it ([video](https://youtu.be/GFwVHY64STI)) | Windows |
| [EarGuard](https://github.com/PriyanshuGeTRekT/windows-max-volume-limiter-headphones) | Set a max volume limit per headphone or speaker | Windows |
| [PingPulse](https://github.com/PriyanshuGeTRekT/PingPulse) | Live ping, jitter & packet-loss monitor: is it your Wi-Fi or your ISP? | Windows |
| [ShortsCut](https://github.com/PriyanshuGeTRekT/ShortsCut) | Turn horizontal videos into 9:16 Shorts, TikToks & Reels | Windows |
| [MonitorPin](https://github.com/PriyanshuGeTRekT/open-app-on-specific-monitor-windows) | Make any app always open on the monitor you choose | Windows |
| [DingDetective](https://github.com/PriyanshuGeTRekT/find-usb-device-disconnect-sound-windows) | Find the device behind the random USB disconnect sound | Windows |
| [SleepWhenDone](https://github.com/PriyanshuGeTRekT/shutdown-pc-when-download-finishes) | Shut down or sleep when a download or program finishes | Windows |
| [SleepSleuth](https://github.com/PriyanshuGeTRekT/why-wont-my-pc-sleep-windows) | Find out why your PC won't sleep and what woke it | Windows |
| [WinClicker](https://github.com/PriyanshuGeTRekT/WinClicker) | Auto clicker that clicks in the background | Windows |
| [Brightness Tray](https://github.com/PriyanshuGeTRekT/Universal-Monitor-Brightness-control) | Brightness slider for every monitor | Windows |
| [Solstice](https://github.com/PriyanshuGeTRekT/solstice-pc-game-streaming-sunshine-moonlight) | One-click PC game streaming to a ROG Ally / handheld | Windows |
| [Claude Profile Switcher](https://github.com/PriyanshuGeTRekT/Claude-Code-Desktop-Switcher) | Several Claude desktop accounts at once (unofficial) | Win · Mac · Linux |
| [AgentDeck](https://github.com/PriyanshuGeTRekT/AI-harness-Character-creator) | One GUI to configure your AI coding agents | Win · Mac · Linux |
| [Clash Rekt Bot](https://github.com/PriyanshuGeTRekT/Clashofclans-REKTBOT) | Free Clash of Clans farming bot | Win · Mac · Linux |
| [Warden](https://github.com/PriyanshuGeTRekT/warden-mac-safety-check-scam-shield) | Safety check + tech-support scam shield | macOS |
| [Hearth](https://github.com/PriyanshuGeTRekT/hearth-simple-mac-for-seniors) | Simple big-button Mac for seniors | macOS |
| [Mulligan](https://github.com/PriyanshuGeTRekT/mulligan-undo-deleted-files-mac) | Undo deleted files on Mac | macOS |
| [MacMate](https://github.com/PriyanshuGeTRekT/macmate-macos-all-in-one-tool) | All-in-one menu bar app | macOS |

More videos on the [GET REKT YouTube channel](https://www.youtube.com/channel/UCMAALSgiUMjkYTxhzrQhMsg).

## Contributing

Bug reports, ideas and pull requests are welcome. See [CONTRIBUTING.md](CONTRIBUTING.md) for how to build and test, and [SECURITY.md](SECURITY.md) for reporting a vulnerability privately.

## License

[MIT](LICENSE) © 2026 PriyanshuGeTRekT
