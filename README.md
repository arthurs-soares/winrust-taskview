# winrust-taskview

A lightweight `Win+Tab` virtual desktop overview for [WinRust](https://github.com/HuhDept/WinRust) on Windows 11.

## Features

- Replaces `Win+Tab` with a live virtual desktop overview using DWM thumbnails
- Drag and drop windows between virtual desktops
- Create, switch, rename, and close virtual desktops
- Pin/unpin windows across desktops
- Keeps its `WH_KEYBOARD_LL` hook ahead of WinRust's `topbar.exe` (re-hooks on Win key down and every 15s)
- Allows non-elevated WinRust search commands (`--show`, `--exit`, `--close`) to message an elevated daemon via `ChangeWindowMessageFilterEx`
- Zero external NuGet dependencies — single C# file compiled with the built-in .NET Framework 4 `csc.exe`

## Requirements

- Windows 11 24H2 / 25H2 / 26H2 (build 26100+; uses `IVirtualDesktopManagerInternal24H2` COM interfaces)
- .NET Framework 4.x (built into Windows 11)
- [WinRust](https://github.com/HuhDept/WinRust) (optional, used for the mod store entry and search commands)

## Install

### Option 1: Prebuilt binary

1. Download `winrust-taskview.exe` from the [latest release](https://github.com/arthurs-soares/winrust-taskview/releases/latest).
2. Place it at:
   ```text
   %LOCALAPPDATA%\WinRust\winrust-taskview\winrust-taskview.exe
   ```
3. Copy `winrust-taskview.txt` into `%APPDATA%\WinRust\mods\` (or install **Task View** from the WinRust mod store).
4. Optional (recommended if `topbar.exe` runs elevated): run `install-elevated.ps1` so `Win+Tab` intercepts above `topbar.exe`. It registers a logon scheduled task named `winrust-taskview` (`RunLevel=Highest`, 3s delay).

### Option 2: Build from source

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

`build.ps1` compiles `TaskView.cs` with `C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe`, installs the binary to `%LOCALAPPDATA%\WinRust\winrust-taskview\winrust-taskview.exe`, and copies `winrust-taskview.txt` to `%APPDATA%\WinRust\mods\`.

To start it elevated at logon so `Win+Tab` works reliably over WinRust's elevated `topbar.exe`:

```powershell
powershell -ExecutionPolicy Bypass -File .\install-elevated.ps1
```

## CLI options

| Flag | Action |
|---|---|
| *(none)* | Starts the background daemon (if already running, re-hooks keyboard hook without opening the overlay) |
| `--show` | Toggles the Task View overlay |
| `--exit` / `--close` | Closes the running daemon |

## Notes

- Logs runtime errors to `%LOCALAPPDATA%\WinRust\winrust-taskview\error.log`.
- No network access, no telemetry, no external libraries.
- To uninstall, run `winrust-taskview.exe --exit`, remove the scheduled task `winrust-taskview` (if created), delete `%LOCALAPPDATA%\WinRust\winrust-taskview\`, and remove `%APPDATA%\WinRust\mods\winrust-taskview.txt`.

## License

MIT
