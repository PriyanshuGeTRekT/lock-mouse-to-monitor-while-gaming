# Security policy

## Supported versions

| Version | Supported |
|---|---|
| 1.0.x (latest release) | Yes |
| Older builds | No, please update to the latest release |

## Reporting a vulnerability

Please **don't** open a public issue for security problems.

Report it privately through GitHub Security Advisories:
[Report a vulnerability](https://github.com/PriyanshuGeTRekT/lock-mouse-to-monitor-while-gaming/security/advisories/new)
(the **Security** tab → **Report a vulnerability**).

Include what you found, how to reproduce it, and which version you used. You'll get a reply as soon as possible,
and a fix will be released before the details are made public. Credit is given in the release notes if you want it.

## Scope

CursorCage runs as your normal user (no admin rights) and makes no network connections. It limits where the cursor can move,
listens for the Win key with a low-level keyboard hook while a lock is active (if that option is on), writes its settings in
`%APPDATA%\CursorCage\` (or next to the exe in portable mode) and, if you turn on *Start with Windows*, sets one value under
`HKCU\Software\Microsoft\Windows\CurrentVersion\Run`.

Release builds are not code-signed. Only download `CursorCage.exe` from this repository's
[Releases page](https://github.com/PriyanshuGeTRekT/lock-mouse-to-monitor-while-gaming/releases).
