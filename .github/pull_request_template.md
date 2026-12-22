## What this changes

<!-- A sentence or two. Link an issue with "Fixes #123" if there is one. -->

## Why

<!-- What problem does it solve? If it works around a Windows or game quirk, please say so in a code comment too. -->

## How it was tested

Please tick what you actually ran.

- [ ] `build.bat` builds without errors or new warnings
- [ ] The cursor can't leave the area in *Whole monitor* and *Game window* mode
- [ ] Alt+Tab, the Win key, the panic hotkey and minimizing release the cursor
- [ ] Exiting CursorCage while locked frees the cursor
- [ ] `--selftest` passes (it takes over the keyboard and cursor while it runs)
- [ ] Settings changes survive a restart

Environment:

- Windows version:
- Monitors (number, resolution, scaling):
- Game or app used:

## Checklist

- [ ] No usernames, machine names or personal paths in code, screenshots or logs
- [ ] `CHANGELOG.md` updated under *Unreleased* if users will notice the change
