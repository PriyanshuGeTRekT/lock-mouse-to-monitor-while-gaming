# Changelog

All notable changes to CursorCage are listed here.
The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project uses [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

## [1.0.1] - 2026-12-22

### Changed
- The note in Settings now also mentions the keyboard hook that spots the Win key. The old text said CursorCage uses *only* `ClipCursor`, which left that out. The hook runs only while a lock is active and can be turned off with *Release when I press the Win key*.

## [1.0.0] - 2026-12-22

### Added
- Rules that lock the cursor automatically while a chosen game or app is in front.
- Two modes for each rule: *Whole monitor* and *Game window*. The lock follows the window when it moves or is resized.
- The cursor is released on Alt+Tab, when another app gets focus, when the game is minimized, when the PC is locked and, optionally, on the Win key.
- Panic hotkey (`Ctrl + Alt + Pause`) and lock-now hotkey (`Ctrl + Alt + L`), both changeable.
- The lock is checked while it's active (every 250 ms by default) and put back if something reset it. A tighter lock set by the game is left alone.
- Tray icon that shows the state, a tray menu and an optional click-through toast.
- Start with Windows, and the `--background`, `--quit`, `--screenshot <folder>` and `--selftest <file>` command-line options.

### Known limits
- Tested on a single-monitor Windows 11 PC with Notepad and Character Map.
- Not tested yet: a real multi-monitor setup, a real game, a game running as administrator, or any anti-cheat.
- If CursorCage is force-killed while locked, the box stays until you press Alt+Tab or start CursorCage again.

[Unreleased]: https://github.com/PriyanshuGeTRekT/lock-mouse-to-monitor-while-gaming/compare/v1.0.1...HEAD
[1.0.1]: https://github.com/PriyanshuGeTRekT/lock-mouse-to-monitor-while-gaming/compare/v1.0.0...v1.0.1
[1.0.0]: https://github.com/PriyanshuGeTRekT/lock-mouse-to-monitor-while-gaming/releases/tag/v1.0.0
