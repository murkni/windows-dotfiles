# SETUP — this machine

Windows 11, user `Asus`, config root `C:\Users\Asus\.config`.

## Stack

| Layer | Tool | Config |
|---|---|---|
| Window manager | komorebi 0.1.41 | `~/.config/komorebi/komorebi.json` |
| Focus follows mouse | masir 0.1.2 | `~/.config/komorebi/masir.exe`, launched by `komorebic start --masir` |
| Hotkeys | whkd | `~/.config/whkdrc` |
| Shortcut reference | Keybinds helper | `~/.config/keybinds-helper/keybinds-helper.exe` |
| Status bar | YASB (control via `yasbc.exe`) | `~/.config/yasb/config.yaml`, `styles.css` |
| Launcher | vicinae | `%LOCALAPPDATA%\vicinae\config\settings.json` |
| Colours | matugen (palette from wallpaper) | `~/.config/matugen/config.toml` |
| Windows mods | Windhawk (tray) | `~/.config/Windhawk` |
| Tool configs | browse, kilo, opencode, scoop | folders of the same name |

Binaries: `C:\Program Files\komorebi\bin\komorebic.exe`, `C:\Program Files\whkd\bin\whkd.exe`, `C:\Program Files\YASB\yasbc.exe`, `~/.config/komorebi/masir.exe`.

## Config root

| Path | Contents |
|---|---|
| `whkdrc` | whkd binds, `.shell cmd`. Service binds: alt+o restart whkd, alt+shift+o reload komorebi config, alt+i toggle shortcuts, alt+p pause. Win+/ opens Keybinds helper |
| `whkdrc.bak` | old copy, unused |
| `scripts/` | every script, see below |
| `komorebi/` | `komorebi.json` (WM), `komorebi.bar.json` (built-in bar, unused), `applications.json` (app-specific rules), `autostart.json`, `gestures-backup.json`, `gestures-enabled` flag, `matugen.exe`, `masir.exe` (FFM daemon) |
| `komorebi-autostart/` | `komorebi-autostart.exe` (Yes/No prompt), `settings.json`, `Program.cs` |
| `keybinds-helper/` | `keybinds-helper.exe` (old binary as `.bak`), `settings.json`, `custom-bindings.json`, `theme.example.json`, `Program.cs`, `Config.cs`, `Theme.cs`, `Views.cs`, `Search.cs`, `tests/` (fuzzy-search check) |
| `matugen/` | `config.toml`, `templates/` (including `keybinds-helper/theme.json`), `out/` |
| `yasb/` | bar config, `dumps`, `yasb.log` |
| `windhawk-mods/` | local Windhawk mod sources, installed by hand, see SWS section |

komorebi has no XDG support: it reads `%USERPROFILE%` by default. Overridden with `KOMOREBI_CONFIG_HOME=%USERPROFILE%\.config\komorebi`, set as a user environment variable and repeated with `set` inside `scripts\komorebi-start.cmd` and `scripts\wm-komorebi-*.cmd`. Without it komorebi recreates `komorebi.json` in the profile root.

`applications.json` is referenced from `komorebi.json` as `$Env:USERPROFILE/.config/komorebi/applications.json`.

## scripts/

| File | Purpose |
|---|---|
| `wm-komorebi-start.cmd` | start komorebi + ws-indicator, double-start guard |
| `wm-komorebi-restart.cmd` | stop, 3 s pause, start |
| `wm-komorebi-stop.cmd` | `komorebic stop` |
| `komorebi-start.cmd` | full WM startup chain, run by `komorebi-autostart.exe` after Yes |
| `start-whkd.ps1`, `restart-whkd.ps1` | whkd control from vicinae, hidden start |
| `restart-yasb.ps1`, `stop-yasb.ps1`, `toggle-autohide.ps1` | YASB control |
| `indicate-on-switch.ps1` | loop: show bar on workspace change |
| `run-hidden.vbs` | run a pwsh script with no window (`WScript.Shell.Run`, style 0) |
| `autostart.ps1` | launch apps onto workspaces, reads `komorebi/autostart.json` |
| `gestures.ps1` | touchpad to F13–F20 via PrecisionTouchPad registry keys, state in `komorebi/` |
| `ws-indicator.ps1` | komorebi named pipe to bar reveal, mutex-guarded |
| `ghost-tiles.ps1` | watchdog: fixes komorebi ghost tiles (native-minimized windows stuck in the layout), mutex `Global\komorebi_ghost_tiles_watchdog`, logs to `scripts/ghost-tiles.log` |
| `ws-prev.ps1`, `ws-next.ps1`, `close-window.ps1`, `minimize-window.ps1`, `fullscreen.ps1`, `float-toggle.ps1` | gesture actions |
| `toggle-scroll-columns.ps1` | vicinae silent script: toggle focused workspace Scrolling columns 2↔3 |
| `*.cmd` with the same names | legacy wrappers, unused |
| `accent-colors.ps1`, `wallpaper-colors.ps1`, `palette.py`, `extract-colors.py` | colours from accent or wallpaper |
| `komorebi-borders.ps1` + `.tmpl` | matugen render, sends border colours to komorebi |
| `apply-telegram.ps1`, `check-telegram.ps1` | Telegram theme from palette |
| `install-sws-patch.ps1` | install/refresh the local `Simple Window Switcher (Alt+Grave)` mod, see SWS section |
| `build-install-island.ps1` | compile-check the Dynamic Island fork with Windhawk clang (both arches), sync source to ModsSource; final load needs UI "Compile and save" |
| `open-overview.exe` (+ source `windhawk-mods/open-overview.cpp`, GUI subsystem, build cmd in the source header) | CLI trigger for the workspace overview: broadcasts the registered window message `Windhawk.DynamicIslandEdge.ToggleOverview`, the island's `OverlayWndProc` toggles the overview on receipt; bind it as a komorebi `Custom` command |
| `komorebi-overview.cmd` + `.jq` | `komorebic state` snapshot for the island: `MON`/`FOCUSED`/`WS`/`WIN` lines, jq program external in `.jq` |

## Gestures

| Gesture | Key | Action |
|---|---|---|
| 4 fingers left | F13 | `ws-next.ps1` |
| 4 fingers right | F14 | `ws-prev.ps1` |
| 3 fingers down | F15 | `close-window.ps1` |
| 3 fingers up | F16 | `minimize-window.ps1` |
| 4 fingers up | F19 | `fullscreen.ps1` |
| 4 fingers down | F20 | `float-toggle.ps1` |

Registry values are `(vk << 16)`, `0xFFFF` marks a custom shortcut. `gestures.ps1 -Watch` re-applies them while komorebi runs and restores `gestures-backup.json` when it stops.

## Keybinds helper

`keybinds-helper/keybinds-helper.exe` is a .NET Framework GUI executable with no console window. `Win + /` (`win + oem_2` in `whkdrc`) opens it; a second launch activates the existing window. `Ctrl+F`, `Ctrl+K` or `/` focuses fuzzy search; `Escape` first clears a non-empty query, then closes the window, except in fullscreen where it first restores the window. `F11` toggles fullscreen.

The borderless window is freely resizable, with a 760x540 minimum. The header buttons and double-click maximize or restore it; dragging an edge resizes it. Keyboard is the first tab: a drawn 100% ANSI keyboard highlights occupied, free and other-layer keys, groups shortcuts by category, and shows the selected keybind, action and bilingual description below. Modifier buttons and `0`–`5` select None, Super, Ctrl, Shift, Alt and Tab layers. Clicking an occupied key selects its binding; the detail card can copy the shortcut.

Keybinds, Gestures and Custom provide glyph/Input, Action and Description rows. Fuzzy search ranks matches across input, action, description and category, highlights matched characters, and selects the first result. Space-separated terms match independently; uppercase makes a term case-sensitive. Matching is deliberately strict: a term must stay dense inside one field, or match word initials for one- and two-letter queries, so unrelated subsequences do not flood the list. On the Keyboard tab a non-empty query searches keybinds, gestures and custom entries together. Arrow keys and Page Up/Page Down move the result selection, and Enter copies the highlighted shortcut or opens a custom entry. Descriptions stay on one line and scroll horizontally with a touchpad, `Shift + mouse wheel`, or the custom slim scrollbar; native legacy scrollbars are hidden. Refresh re-reads the sources, and Settings changes paths and theme selection.

It reads `whkdrc`, `komorebi.json` and `scripts/gestures.ps1` read-only; workspace names come from Komorebi. Defaults are under `%USERPROFILE%\.config`. The Settings dialog can point to other files. Action and Description annotations use `# keybinds-helper: Action | Russian description | English description` on the line immediately above a `whkdrc` bind or a `gestures.ps1` registry mapping. The helper displays both description languages in that order. If an annotation is missing or malformed, the helper falls back to its command descriptions; unknown commands show the raw command. Glyphs and categories remain command-derived.

`settings.json` stores `whkdConfig`, `komorebiConfig`, `gesturesScript`, `customBindings` and `theme`. Relative source-config paths resolve from `.config`; relative custom-store and theme paths resolve from `keybinds-helper/`. Custom rows are stored only in `custom-bindings.json` and can be added, edited or deleted in the GUI. Neither `whkdrc` nor Komorebi config files are modified by the helper.

### Helper themes

With an empty `theme` setting, the helper follows Windows app light/dark mode and accent colour live. The default `theme.json` selects `keybinds-helper/theme.json`; if that file is absent, `.config/keybinds-helper.theme.json` is used when present. A custom theme can be a flat colour object or contain `dark` and `light` objects. `mode` accepts `auto`, `dark` or `light`; `name` is shown as the theme source. Supported colour keys are `background`, `surface`, `header`, `border`, `hover`, `accent`, `text`, `muted` and `dim`, as `#RGB`, `#RRGGBB` or `#AARRGGBB`. Missing colours inherit the system palette. Invalid JSON falls back to system colours and adds a warning. File changes reload the theme automatically.

`theme.example.json` demonstrates nested `auto` dark/light palettes. The registered Matugen template `matugen/templates/keybinds-helper/theme.json` renders the current palette to `keybinds-helper/theme.json` through `matugen/config.toml`.

## Autostart

Two Windows mechanisms only. No services, no third-party logon tasks, `komorebic enable-autostart` is not used; the komorebi-related Startup entry is the prompt shortcut below.

### 1. Startup folder — `%APPDATA%\Microsoft\Windows\Start Menu\Programs\Startup`

| Entry | Runs |
|---|---|
| `komorebi-startup.lnk` | `komorebi-autostart.exe`; Yes runs `scripts/komorebi-start.cmd`, No exits |
| `Vicinae.lnk` | launcher |
| `Windhawk.lnk` | Windhawk tray |
| `MAX.lnk`, `Telegram.lnk`, `Viber.lnk`, `WhatsApp.lnk` | messengers |

### 2. HKCU `...\CurrentVersion\Run`

| Value | Program |
|---|---|
| `Hex` | `hex.exe app --hidden` |
| `Bitrix24` | `Bitrix24.exe --from-startup` |
| `OneDrive` | `OneDrive.exe /background` |
| others | Edge updater, Yandex browser, Viber autolaunch — vendor entries, not this setup |

Startup folder and Run key both fire at logon, order is not guaranteed. The stack does not depend on that order: it waits for komorebi itself.

### Komorebi prompt

`komorebi-autostart/komorebi-autostart.exe` is a .NET Framework GUI executable with no console window. It shows a centered 440x188 dark rounded dialog with `TopMost=true`, a neutral No button, and an accent Yes button. `settings.json` controls `title`, `message`, and `startScript`; the script path is relative to `.config`. No is the default answer and exits immediately. Yes starts the script through `cmd /d /s /c` with `CreateNoWindow`, then the utility exits. Source is in `Program.cs`.

### komorebi-start.cmd, step by step

This is the former `Startup/komorebi-startup.cmd`, moved into `scripts/` so the prompt can own the logon decision.

1. `set KOMOREBI_CONFIG_HOME=%USERPROFILE%\.config\komorebi` — inherited by every child process, so whkd, komorebic and gestures all read the `.config` copy.
2. `komorebic start --whkd --masir` — starts `komorebi.exe`, `whkd` and `masir` (FFM daemon from `~/.config/komorebi`, on PATH). `--masir` replaces the removed `--ffm`; the native `"Windows"` Xmouse is EOL and breaks native alt-tab reconciliation, so FFM is provided by masir instead (komorebi.json has no `focus_follows_mouse`).
3. Wait loop: `komorebic query version` every 2 s until it answers. Blocking, no timeout — if komorebi never starts, steps 4-6 never run.
4. `copy TranscodedWallpaper` to `%TEMP%\komorebi-wall.jpg`, then `matugen.exe image ... -c matugen\config.toml -m dark`. Blocking: renders `scripts\komorebi-borders.ps1`, sends `border-colour`, writes the Telegram theme.
5. `scripts\gestures.ps1 -Watch` — background, `powershell.exe` 5.1, hidden. Keeps PrecisionTouchPad values applied while komorebi runs.
6. `scripts\ws-indicator.ps1` — background, `pwsh` 7, hidden, mutex-guarded. Shows the bar on workspace change.
7. `scripts\autostart.ps1` — background, hidden. Reads `komorebi/autostart.json`: `delay_seconds` 5, then per app: skip if running, else launch, wait up to 25 s for a window, `eager-focus` and `move-to-workspace <index>`, then restore the original focused workspace.

Workspace numbers in `autostart.json` are 0-based komorebi indexes: `4` is the workspace named `5`, `3` is `4`.

Start menu shortcuts `Komorebi.lnk`, `Komorebi Restart.lnk`, `Komorebi Stop.lnk` run `scripts\wm-komorebi-start.cmd`, `-restart.cmd`, `-stop.cmd`.

### What survives what

| Event | Effect |
|---|---|
| logon | prompt appears; Yes starts the WM stack, No skips it; independent Startup/Run apps still launch |
| `wm-komorebi-restart.cmd`, `Komorebi Restart.lnk` | restarts komorebi + ws-indicator; `whkd` restarts with it; `gestures.ps1 -Watch` and `autostart.ps1` are not restarted and not killed |
| `Komorebi Stop.lnk` | komorebi stops, `gestures.ps1 -Watch` disables gestures and restores `gestures-backup.json` |
| killed daemon | returns only at next logon or by manual start, see Daemons |

## Daemons

| Process | Started by | Restart rule |
|---|---|---|
| `komorebi` | `komorebi-start.cmd` after prompt Yes, `wm-komorebi-start.cmd` | restart only if config needs a reload of the WM itself |
| `whkd` | inherits from `komorebic start --whkd` | `whkdrc` is read at start, so edit → `scripts\restart-whkd.ps1` |
| `masir` | inherits from `komorebic start --masir` | FFM daemon; restarts with the WM, `masir.exe` in `~/.config/komorebi` (on PATH) |
| `gestures.ps1 -Watch` | logon line in `komorebi-start.cmd` after prompt Yes | survives WM restarts; if killed, start `pwsh -NoProfile -WindowStyle Hidden -File ~/.config/scripts/gestures.ps1 -Watch` |
| `ws-indicator.ps1` | logon line, `wm-komorebi-start.cmd` | mutex `Global\komorebi_workspace_indicator` makes duplicates exit |
| `ghost-tiles.ps1` | logon line, `wm-komorebi-start.cmd` | survives WM restarts; mutex `Global\komorebi_ghost_tiles_watchdog`; `-Mode log` to only log |
| `vicinae` | `Startup\Vicinae.lnk` | relaunch from Start menu |

## vicinae scripts

A vicinae script is a `.ps1` file with a header:

```powershell
#!/usr/bin/env pwsh
# @vicinae.schemaVersion 1
# @vicinae.title ...
# @vicinae.keywords ["..."]
# @vicinae.mode silent
```

Scanned dirs: `C:\Users\Asus\.config` and `C:\Users\Asus\.config\scripts` (`providers.scripts.preferences.customDirs`). Restart vicinae after adding a directory.

## SWS patched mod (Alt+Grave)

Goal: native `Alt+Tab`, switcher on `Alt+``.

The catalog mod `simple-window-switcher` (Windhawk, author Lone, v2.1) always grabs `Alt+Tab`, `Alt+Shift+Tab`, `Alt+Ctrl+Tab`, `Alt+Win+Tab` and blocks Explorer's own `RegisterHotKey` for those. No setting disables it.

Patching the compiled catalog DLL in `AppData/Engine/Mods/{32,64}` does not work: Windhawk loads it into `explorer.exe` but marks it `Unloaded` in its own `windhawk.exe` process, and the switcher window lives in that process (tool mod host `windhawk.exe -tool-mod ...`). Result: no switcher at all. Verified.

### Portability

| Path | Role |
|---|---|
| `~/.config/windhawk-mods/simple-window-switcher-altgrave.wh.cpp` | patched mod source, id `simple-window-switcher-altgrave` |
| `~/.config/windhawk-mods/prebuilt/` | working DLLs (`64/`, `32/`) and `local@<id>.ini`, produced by the Windhawk UI |
| `~/.config/scripts/install-sws-patch.ps1` | installer: prefers `prebuilt/`, falls back to building, backs up and rolls back |

Fresh machine:

1. Install Windhawk.
2. Run `pwsh -NoProfile -File ~/.config/scripts/install-sws-patch.ps1`. With `prebuilt/` present it only copies files, disables the catalog mod and restarts Windhawk. Verified to work.
3. If `prebuilt/` is missing it builds the DLL with Windhawk's own clang. That build lands in the engine as `Unloaded` even with a valid ini, so the script rolls back and says what to do.

Only DLLs compiled by the Windhawk UI are trusted. So after changing the source: bump `@version`, Windhawk → Mods → `local@simple-window-switcher-altgrave` → paste the source → Compile/Save, then `install-sws-patch.ps1 -Capture` to refresh `prebuilt/` for the dotfiles commit.

`SettingsChangeTime` in the mod ini is Unix **seconds**; milliseconds make the engine mark the mod `Unloaded`. The ini is UTF-16LE with CRLF, one `Key=value` per line. Do not rewrite it with PowerShell string building - a corrupted file makes every field in the settings UI show up empty. Write it with an explicit UTF-16LE encoder and verify by decoding it back.

`Win+Tab` cannot be used for this: Windows reserves it (Task View), `RegisterHotKey` fails, and the shell handles the combination before whkd sees it. `win+tab` in `whkdrc` only works as a *held modifier* (`win + tab + h` = Tab down while h pressed), which fights Task View.

## Dynamic Island fork (edge trigger + shelf)

Fork of the catalog mod `dynamic-island-for-windows` 1.4.0, id `dynamic-island-edge`, version 1.9.0, source `~/.config/windhawk-mods/dynamic-island-edge.wh.cpp`.

Changed against the catalog mod:

| Change | Detail |
|---|---|
| `Behavior.TriggerMode` | `hover` (default, old behaviour) or `edge` |
| `Behavior.EdgeTriggerPx` | 1-24 px, default 3; vertical thickness of the activation point |
| `Modules.FileTrayModule` | default `true` (ships the shelf on) |
| `WorkspaceBar.*` (2nd settings block, since 1.6.0) | standalone komorebi workspace bar edge module, see below |
| `Themes.ThemePreset` = `gruvbox` | Gruvbox palette (#282828/#EBDBB2) + `Themes.GruvboxAccent` (yellow/green/aqua/purple/orange), applied to island and bar via forced custom accent |

Edge trigger: activation is limited to a small point about 32 px wide (scaled with the island), centered horizontally on the island dock and only `EdgeTriggerPx` thick at the monitor edge. The docked edge is chosen by comparing the dock rectangle to the top and bottom of the work area. In edge mode, ordinary pill/dock hover cannot activate a collapsed island; once open, the pointer can move onto the island and it stays open until the pointer leaves. The parked-overlay mouse hook uses the same small activation point.

Shelf: the mod already implements it as the **File Tray** module, no new code was needed. Drag any file or folder onto the island, the island jumps to the shelf card. Click a row to open the item, drag a row out into an app or folder, `x` removes one row, the bin button clears everything. Files are only referenced, never copied or moved. Capacity `Modules.FileTrayMaxItems` (default 10), persistence `Modules.FileTrayPersist`.

Workspace bar (settings block `WorkspaceBar`, second block in the UI, default `Enabled=false`): a separate always-on layered window (own thread, Direct2D + `UpdateLayeredWindow`, same visual pipeline as the island) that shows komorebi workspaces as cells, like the YASB bar. Focused workspace is filled with the accent colour. Settings: `Position` (8 anchors: top/bottom left/center/right, left/right center), `OffsetX`/`OffsetY` (pushed inward from the anchor edge), `CellWidthPx` (12-96, along the bar) and `CellHeightPx` (12-96, across the bar), `BackgroundOpacity` (0-100, multiplies the pill background; down to 0 renders nothing but the cell contents, the drop shadow fades with it), `OccupiedStyle` (`text`/`underline`/`dot`/`ring`/`fill` - how workspaces with windows are highlighted), `Shape` (pill/rounded/square) + `Radius`, `Scale`, `Orientation` (horizontal/vertical), `ShowNumbers` (on: komorebi workspace name with number fallback; off: dots), `LayoutButton` (default `true` - a trailing button; left-click opens a dropdown of the 9 komorebi layouts plus a divider and two toggle rows for the focused workspace: `Floating` (`workspace-tiling 0 <ws> enable|disable` followed by `retile` on enable - paused tiling keeps window geometry and lets drags stick; komorebi's `toggle-workspace-layer` was tried and abandoned, it only flips a flag and the next drag re-tiles existing windows) and `Monocle` (`toggle-monocle`); toggling keeps the menu open, the current layout / active toggles are marked with an accent dot), `Osd` (`off`/`full`/`short`, default `full` - a pill at the screen pops on every workspace switch: `Workspace 3` / `WS 3`, plus the workspace name when it has one; `OsdPosition` picks the anchor: bottom-center (default), top-center, bottom-left/right, left-center, right-center, top-left/right, 48 px inward from the work-area edge), `Blur` (off/blur/acrylic - the island's DWM backdrop machinery on a dedicated slot stacked under the bar pill, tint strength from `Themes.BackdropTint`), `OverviewPosition` (`island` default / `center` / `from-bar` - where the expanded workspace overview appears; on activation the stage snaps to the spot (grows out of the bar, no slide from the island) and the pill's rest anchor moves to the stage edge nearest the bar; collapse eases back; `from-bar` falls back to center when the bar is hidden). Cell markers: floated workspace (tiling paused or `layer == Floating` - parsed as one flag) = hollow square, monocle = dot, both in accent. Interactions: left-click cell = plain `focus-workspace` (no layer toggling), wheel = prev/next workspace, right-click on empty bar = opens the island workspace overview (sets the overview open state, wakes the island render thread, unparks the island if manually hidden; the expanded island holds until a normal dismiss or 20 s without the pointer), right-click on the layout button = `workspace-tiling disable/enable` on the focused workspace, the real per-workspace float (while it floats, the button draws a hollow-square glyph in the accent colour over a soft accent highlight instead of the 2x2 grid). All clicks apply optimistic state and redraw from cache (`WsBarDraw`); the blocking `komorebic state` poll runs only on the 700 ms timer, so hover/click response is immediate. The dropdown grabs the mouse while open: click-away closes it, Esc closes it (short-lived low-level keyboard hook), plus the 6 s auto-close timer. Cell hit-testing snaps to the nearest slot along the bar and the band check uses the full pill rect, so the gaps and pad strips have no dead zones. Input caveat: per-pixel alpha of a layered window masks the mouse, so the bar DIB is always cleared with alpha 1/255 (invisible but hit-testable) - without that floor, at low `BackgroundOpacity` only the opaque digit glyphs could receive hover/click. Poll focus-change detection triggers the OSD for hotkey switches without double-pop. The readers fall back `WorkspaceBar.X` → `Modules.WorkspaceBarX` → `Appearance.WorkspaceBarX`, so pre-1.6.0 ini keys keep working. It polls the same `komorebi-overview.cmd` every 700 ms (`WS` + `LAYOUT` lines). The bar hides itself when komorebi is not running or the module is off.

Workspace overview (`Modules.WorkspaceOverview`, default `true`): the dedicated **Workspaces** tab draws a 2x5 grid of komorebi workspaces, and clicking the expanded **Time** page zooms into the same grid. While the overview is shown the fixed stage grows to its own 1320x480 content size (`kOverviewStage*`, 1.5x of the compact 880x320) via `g_overviewShown`, consistently in `ComputeStageLayout`, the `Renderer::Render` pill clamp and the tick's spring target (still capped at 94%/92% of the work area); every other island view keeps the compact stage. Each card shows its number in muted text and the window thumbnails scaled from the real `rect` values of `komorebic state`. Drag a thumbnail onto another card to move that window there (`focus-workspace` + `eager-focus <exe>` + `send-to-workspace` + return), the snapshot is re-read after the move. Click a card without dragging to focus that workspace. Scrolling away from Time or collapsing the island closes the zoom; Calendar, Weather, Hardware, File Tray and media clicks never open it. Real-desktop previews (`WorkspaceBar.Previews`, default `true`, since 1.8.0): a dedicated background thread duplicates the primary monitor via DXGI desktop duplication (loaded dynamically from d3d11.dll/dxgi.dll, silent, no WGC consent UI) and caches the last frame per komorebi workspace, tagged with the focused workspace at capture time. Requests come from both state parsers: immediately on a focus change (plus a 1500 ms settle repeat) and every 5 s for the current desktop; skipped while the overview is on screen so a card never screenshots the grid itself. Frames are halved past 1920x1080 into BGRA buffers under `g_deskFrameMutex`; the renderer converts a changed version to an `ID2D1Bitmap` and draws it cover-fit into the card, clipped by a rounded `PushLayer` mask, with a light dim over it; the window wireframes draw as accent outlines only (no fill) so they mark drag targets without obscuring the photo. Unvisited workspaces fall back to the wireframe-only card. Windows never renders unfocused desktops, so previews are honest "last seen" frames, not live. Since 1.9.0 the overview also opens from the keyboard: `OverlayWndProc` listens for the registered window message `Windhawk.DynamicIslandEdge.ToggleOverview` (registered in `RenderThreadProc` next to `SHELLHOOK`) and toggles - open via `OpenOverviewFromBar()`, dismiss via the plain outside-click state clear. `scripts/open-overview.exe` posts it to `HWND_BROADCAST`, so a komorebi `Custom` bind needs no mouse.

Data comes from `~/.config/scripts/komorebi-overview.cmd`, which prints `MON`, `FOCUSED`, `WS` (index, name, window count), `LAYOUT` (index, layout kind from `.layout.Default // "Floating"`, layer, monocle 0/1, tile 0/1) and `WIN` lines from `komorebic state | jq -r -f komorebi-overview.jq`. The jq program lives in `scripts/komorebi-overview.jq`: an inline program must not contain extra quote pairs (cmd toggles its quote state on every `"`, which exposes `|` as a real pipe), and `2>nul` breaks the script when the mod runs it without a console. Boolean jq fields must be tested as `== false`, never via `$v.field // true` - the alternative operator treats `false` as absent and silently reports every paused workspace as tiled. The mod runs it through `cmd /c` with `CREATE_NO_WINDOW` and polls it every 1.2 s while the overview is open, every 700 ms for the bar. Only monitor index 0 is covered.

Install: same trust rule as the window switcher - the engine only loads DLLs compiled by the Windhawk UI. After editing the source: bump `@version`, sync it to `AppData/ModsSource/local@dynamic-island-edge.wh.cpp` (or run the script below, which does), then in Windhawk → Mods → `local@dynamic-island-edge` press **Compile and save**. `scripts/build-install-island.ps1` (pwsh) additionally builds both arches with `Windhawk/Compiler/bin/clang++.exe` against `Windhawk/Engine/1.7.3/{64,32}/windhawk.lib` as a syntax/link check and can write the DLL + ini, but such a clang-built DLL loads as `Unloaded`; use it to validate and to sync ModsSource, not as the final deploy step. Old DLLs are never deleted; restart Windhawk to reload.

## Gotchas

- A console-subsystem exe launched with `Start-Process` gets a visible console window. Use `-WindowStyle Hidden`. Running with `&` inherits the hidden console, so no window appears.
- `whkd` must be started hidden when launched from vicinae, otherwise a terminal window appears.
- komorebi's built-in bar is off: `--bar` was removed from the logon command and `komorebi.bar.json` is kept unused.
- `border_colours` in `komorebi.json` are overridden by matugen: on logon `komorebi-borders.ps1` renders the palette and sends `border-colour`. Change the matugen palette, not the JSON.
- YASB is controlled only through `yasbc.exe`.
- Ghost tiles: komorebi 0.1.41 keeps a container for a window minimized natively (titlebar/taskbar/Win+D) instead of via `komorebic minimize`, so visible windows split around an invisible tile (e.g. 50/25). `scripts/ghost-tiles.ps1` detects this on the focused workspace and applies restore + `komorebic minimize`; `komorebic retile` does not clear ghosts.
- The Scrolling layout uses 2 columns via `layout_defaults.Scrolling` in `komorebi.json`, so two windows split 50/50 (default is 3 columns = 1/3 each). `animation.movement` is enabled (50 ms, Linear) so the strip glides instead of jumping when focus/FFM moves it at the screen edge (animations default to off, which made the strip jump instantly and overshoot).
- Messengers are not pinned to a workspace: workspace `5` has no `workspace_rules`. `scripts/autostart.ps1` moves each messenger to index `4` once at logon (or when it is already running), after that komorebi treats them like any other window and new windows open on the focused workspace.
- After editing `whkdrc` restart whkd; after editing `komorebi.json` run `komorebic reload-configuration`.
- OS is Windows 10 Pro 22H2 (build 19045). `Win + W` is the native **Windows Ink Workspace** hotkey (Whiteboard / Fullscreen Snip — the «доска») and cannot be reliably reassigned to whkd on 19045 (disabling Ink Workspace via `AllowWindowsInkWorkspace=0` frees the shell but makes `Win+W` unregistrable by any app). So move-to-workspace is bound to `alt + w + number`. `win + 1..0` = focus-workspace; `alt + w + number` = move-to-workspace. `win + a + number` was tried and rejected: `Win + A` is the shell Action Center hotkey (RegisterHotKey for Win+A is refused by the shell), so Action Center opens and the bind is unreliable. `win + alt + number` and `win + tab + number` are retired duplicates. No Ink Workspace / Widgets policy is applied. whkd ignores injected (`SendInput`) keys, so a bind can only be confirmed with a real keypress.
- `.lnk` files are edited through `WScript.Shell` (no CLI tool for them).
- Files are UTF-8 without BOM. New files use LF, `.cmd`/`.bat`/`.ps1` scripts use CRLF as they already do.
- Text files in this repo are written in English.
- FFM is provided by masir (`komorebic start --masir`), not by komorebi. Do not set `focus_follows_mouse` in komorebi.json: the native `"Windows"` value turns on EOL Xmouse (`SPI_SETACTIVEWINDOWTRACKING`), which re-focuses the window under the cursor and makes native alt-tab unreliably skip the workspace switch (komorebi reconciles alt-tab on Uncloak/Show events). The old custom `--ffm` flag was removed in 0.1.41; `--masir` is the replacement. masir.exe lives in `~/.config/komorebi` (on the user PATH) and only focuses windows managed by komorebi.
- The Dynamic Island workspace overview is not a global click target any more. It opens only from the Time page (click zooms the island), from the dedicated **Workspaces** page in the idle tab loop, or from a right-click on the workspace bar; Calendar, Weather, Hardware, File Tray and the media view never open it. While the overview is open it has priority in `ChooseActivities`: `IslandKind::Idle` is forced to the primary slot, so a bar right-click always opens the grid even when media is playing or an alert pill is active; every dismissal path clears the flag and the media/alert views resume. Since 1.7.1 neither overview-open path (`OpenOverviewFromBar`, the Time-page click) polls `komorebi-overview.cmd` synchronously on the clicking thread: they set `g_overviewLastPoll = 0` and the island tick refreshes the snapshot on the next frame, so a busy komorebi cannot stall the bar or island UI thread mid-click. Scrolling away from the Time page closes the zoom. The Workspaces page is a real tab (`settings.workspaceOverview`), so the overview grid is also reachable without the zoom.

## Checks

```bash
komorebic state | jq '.monitors.elements[0].workspaces.elements[4].layout'
komorebic query focused-workspace-index
yasbc monitor-information
Get-Process komorebi, whkd, yasb
Get-Process keybinds-helper -ErrorAction SilentlyContinue
```
