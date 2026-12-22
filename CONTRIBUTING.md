# Contributing to CursorCage

Thanks for helping out. Bug reports, ideas and pull requests are all welcome.
Reports from multi-monitor setups and real games are especially useful, because those haven't been tested yet.

## Build

You need Windows 10 or 11 and the [.NET SDK](https://dotnet.microsoft.com/download) (version 8 was used).
The project targets .NET Framework 4.8, which up-to-date Windows already has, so there is nothing else to install.

```bat
git clone https://github.com/PriyanshuGeTRekT/lock-mouse-to-monitor-while-gaming.git
cd lock-mouse-to-monitor-while-gaming
build.bat
```

`build.bat` runs `dotnet build -c Release` and copies the result to `dist\CursorCage.exe`.
Every push and pull request is also built by GitHub Actions (`.github/workflows/build.yml`).

To regenerate the icon: `powershell -ExecutionPolicy Bypass -File tools\make_icon.ps1`.
To regenerate the screenshots in `docs/` with your own monitors: `dist\CursorCage.exe --screenshot docs`.

## Code style

- C# with WinForms, all UI owner-drawn (`CanvasForm` and the `*Form.cs` / `Toast.cs` files). Keep it that way rather than adding stock controls.
- No NuGet runtime dependencies. The exe should stay a single small file.
- Four-space indentation, braces on their own line, `var` where the type is obvious. Match the file you are editing.
- Windows calls are declared in `src/Native.cs`. The decision to lock or release is made in `src/CageEngine.cs`; the UI only reads its state.
- Never leave the cursor confined. Every exit and error path has to end in `CageEngine.SafeRelease()`.
- No injection, no access to game memory and no changes to game files. Pull requests that add any of these won't be merged.
- Keep the app offline: no network calls, no telemetry.

## Testing

`dist\CursorCage.exe --selftest result.txt` tests the lock against a small Notepad window and writes PASS/FAIL lines to the file.
**It sends real key presses and moves the real cursor**, so save your work and don't touch the mouse or keyboard while it runs.

Before opening a pull request, please also check by hand:

- With a rule on, the cursor can't leave the monitor or window, and the toast appears.
- Alt+Tab, the Win key, the panic hotkey and minimizing release the cursor.
- Exiting CursorCage while locked frees the cursor.
- Settings changes survive a restart.

In the pull request, say which monitors, which game or app and which Windows version you tested with, and what you did not test.

## Reporting bugs

Open an issue with the [bug report form](https://github.com/PriyanshuGeTRekT/lock-mouse-to-monitor-while-gaming/issues/new?template=bug_report.yml).
Include your Windows version, the CursorCage version (right-click `CursorCage.exe` → *Properties* → *Details*), your monitors, the steps, and what you expected versus what happened.

**Privacy reminder:** paths such as `C:\Users\yourname\AppData\Roaming\CursorCage\settings.json` contain your Windows username,
and issues are public. Replace your username with `USERNAME` in anything you paste (paths, settings, screenshots).

For security problems, don't open a public issue; see [SECURITY.md](SECURITY.md).
