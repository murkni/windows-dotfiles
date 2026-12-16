# SETUP — this machine
Win10 Pro 22H2 (19045). User `Asus`. Root `C:\Users\Asus\.config` (= `~/.config`).

## Stack
| Layer | Tool | Config / binary |
|---|---|---|
| WM | komorebi 0.1.41 | `komorebi/komorebi.json`, `C:\Program Files\komorebi\bin\komorebic.exe` |
| FFM | masir 0.1.2 | `komorebi/masir.exe`, `komorebic start --masir` |
| Hotkeys | whkd | `whkdrc`, `C:\Program Files\whkd\bin\whkd.exe` |
| Shortcuts | keybinds-helper | `keybinds-helper/keybinds-helper.exe` |
| Bar | YASB (`yasbc.exe`) | `yasb/config.yaml`, `styles.css`, `C:\Program Files\YASB\yasbc.exe` |
| Launcher | vicinae | `%LOCALAPPDATA%\vicinae\config\settings.json` |
| Colours | matugen | `matugen/config.toml`, `komorebi/matugen.exe` |
| Mods | Windhawk | `Windhawk/`, sources `windhawk-mods/` |
| Player | mpv 0.42 | `%APPDATA%\mpv\` (adapted from blackcityskyline/dots) |
| Tool cfg | browse, kilo, opencode, scoop | same-named dirs |

## Config root
| Path | Contents |
|---|---|
| `whkdrc` | binds, `.shell cmd`. alt+o restart whkd, alt+shift+o reload komorebi, alt+i shortcuts, alt+p pause, Win+/ helper |
| `whkdrc.bak` | old, unused |
| `scripts/` | all scripts, below |
| `komorebi/` | `komorebi.json`, `komorebi.bar.json` (unused), `applications.json`, `autostart.json`, `gestures-backup.json`, `gestures-enabled`, `matugen.exe`, `masir.exe` |
| `komorebi-autostart/` | `komorebi-autostart.exe` (Yes/No), `settings.json`, `Program.cs` |
| `keybinds-helper/` | exe, `settings.json`, `custom-bindings.json`, `theme.example.json`, `*.cs`, `tests/` |
| `matugen/` | `config.toml`, `templates/` (incl. `keybinds-helper/theme.json`), `out/` |
| `yasb/` | config, `dumps`, `yasb.log` |
| `windhawk-mods/` | local mod sources (SWS, Dynamic Island) |

komorebi has no XDG: reads `%USERPROFILE%` unless `KOMOREBI_CONFIG_HOME=%USERPROFILE%\.config\komorebi` (user env, repeated in `scripts\komorebi-start.cmd`, `wm-komorebi-*.cmd`); else recreates `komorebi.json` in profile root. `applications.json` referenced as `$Env:USERPROFILE/.config/komorebi/applications.json`.

## scripts/
| File | Purpose |
|---|---|
| `wm-komorebi-start.cmd` / `-restart.cmd` / `-stop.cmd` | start+ws-indicator (guard) / stop,3s,start / `komorebic stop` |
| `komorebi-start.cmd` | logon chain, run by prompt after Yes |
| `start-whkd.ps1`, `restart-whkd.ps1` | whkd control from vicinae, hidden |
| `restart-yasb.ps1`, `stop-yasb.ps1`, `toggle-autohide.ps1` | YASB control |
| `indicate-on-switch.ps1` | show bar on ws change |
| `run-hidden.vbs` | run pwsh with no window (`WScript.Shell.Run`, style 0) |
| `autostart.ps1` | launch apps to ws from `komorebi/autostart.json` |
| `gestures.ps1` | touchpad → F13–F20 via PrecisionTouchPad registry; state in `komorebi/` |
| `ws-indicator.ps1` | komorebi pipe → bar reveal, mutex |
| `ghost-tiles.ps1` | ghost-tile watchdog, mutex `Global\komorebi_ghost_tiles_watchdog`, log `scripts/ghost-tiles.log` |
| `ws-prev/next.ps1`, `close-window.ps1`, `minimize-window.ps1`, `fullscreen.ps1`, `float-toggle.ps1` | gesture actions |
| `toggle-scroll-columns.ps1` | vicinae silent: focused ws Scrolling 2↔3 |
| `*.cmd` same names | legacy, unused |
| `accent-colors.ps1`, `wallpaper-colors.ps1`, `palette.py`, `extract-colors.py` | colours from accent/wallpaper |
| `komorebi-borders.ps1` + `.tmpl` | matugen render → komorebi border colours |
| `apply-telegram.ps1`, `check-telegram.ps1` | Telegram theme from palette |
| `install-sws-patch.ps1` | install/refresh SWS mod |
| `build-install-island.ps1` | compile-check Island fork, sync ModsSource; final load via Windhawk UI |
| `open-overview.exe` (+ `windhawk-mods/open-overview.cpp`, GUI) | posts `Windhawk.DynamicIslandEdge.ToggleOverview` to `HWND_BROADCAST`; komorebi `Custom` bind |
| `komorebi-move-window.js <hwnd> <from> <to>` (+ `cloaktest.cpp`/`cloaktest64.exe`) | overview move: `komorebic state` → edit containers → `ApplyState` over `%LOCALAPPDATA%\komorebi\komorebi.sock` (AFUNIX; node EACCES, write via pwsh `UnixDomainSocketEndPoint`). cloaktest = standalone `IApplicationView::SetCloak` repro |
| `komorebi-overview.cmd` + `.jq` | `komorebic state` snapshot: `MON`/`FOCUSED`/`WS`/`LAYOUT`/`WIN` |

## Gestures
| Gesture | Key | Action |
|---|---|---|
| 4 left / 4 right | F13 / F14 | `ws-next.ps1` / `ws-prev.ps1` |
| 3 down / 3 up | F15 / F16 | `close-window.ps1` / `minimize-window.ps1` |
| 4 up / 4 down | F19 / F20 | `fullscreen.ps1` / `float-toggle.ps1` |
| 3 tap | F17 | workspace overview (`open-overview.exe`, same as `win+escape`) |

Registry value = `(vk << 16)`, `0xFFFF` = custom. `gestures.ps1 -Watch` re-applies while komorebi runs, restores `gestures-backup.json` on stop. 3-tap is `$tapTargets` in `gestures.ps1`: `ThreeFingerTapEnabled=65535`, `CustomThreeFingerTap=7`, `CustomThreeFingerTapKeyParams=(F17<<16)` — same enable/restore cycle as slides. Backup trio holds the `win+esc` combo recorded via Advanced gesture configuration (`0x1B0004`), restored on komorebi stop (then tap synthesizes win+esc, whkd off = no-op). Mid-session registry change needs explorer restart (or relogon) — shell caches touchpad settings at start; values set at logon by watcher are unaffected. whkd can't bind mouse buttons (no mouse VKs, `RegisterHotKey`), hence F17 instead of real middle click; physical middle button unaffected.

## keybinds-helper
.NET Framework GUI, no console. `Win + /` (`win + oem_2`) opens / focuses. `Ctrl+F`/`Ctrl+K`/`/` search; `Esc` clears then closes (fullscreen: restore first); `F11` fullscreen. Borderless, min 760x540, header/double-click maximize, edge resize.
Keyboard tab: ANSI keyboard, occupied/free/other keys, category groups, detail card (copy). Modifiers + `0`–`5` = layer None/Super/Ctrl/Shift/Alt/Tab. Fuzzy search across input/action/description/category, space = independent terms, uppercase = case-sensitive, dense match or word initials (1–2 letters). Arrows/PageUp/Down move, Enter copies/opens. Other tabs: glyph/Input, Action, Description rows.
Reads `whkdrc`, `komorebi.json`, `scripts/gestures.ps1` read-only; ws names from komorebi; defaults `%USERPROFILE%\.config`. Annotation `# keybinds-helper: Action | Russian | English` above a bind/mapping. `settings.json`: `whkdConfig`, `komorebiConfig`, `gesturesScript`, `customBindings`, `theme`; custom rows only in `custom-bindings.json`. Never writes configs.
Theme: empty = follow Windows light/dark + accent live; else `keybinds-helper/theme.json` → `.config/keybinds-helper.theme.json`; flat object or `{dark,light}`, `mode` auto/dark/light, keys `background surface header border hover accent text muted dim` (`#RGB`/`#RRGGBB`/`#AARRGGBB`). Invalid → system + warning. Matugen template renders it.

## Autostart
Two mechanisms only; no services/tasks; `komorebic enable-autostart` unused.
Startup folder `%APPDATA%\Microsoft\Windows\Start Menu\Programs\Startup`: `komorebi-startup.lnk` → `komorebi-autostart.exe` (Yes → `scripts/komorebi-start.cmd`), `Vicinae.lnk`, `Windhawk.lnk`, `MAX/Telegram/Viber/WhatsApp.lnk`.
HKCU `...\CurrentVersion\Run`: `Hex` (`hex.exe app --hidden`), `Bitrix24`, `OneDrive`, vendor (Edge/Yandex/Viber).
Both fire at logon, order not guaranteed; stack waits for komorebi.

Prompt `komorebi-autostart.exe`: .NET GUI, no console, 440x188 dark rounded, TopMost, No default. `settings.json`: `title`, `message`, `startScript` (rel `.config`). Yes → `cmd /d /s /c` CreateNoWindow.

`komorebi-start.cmd`: 1) set `KOMOREBI_CONFIG_HOME`; 2) `komorebic start --whkd --masir`; 3) wait `komorebic query version` every 2s (blocking, no timeout); 4) copy `TranscodedWallpaper` → `%TEMP%\komorebi-wall.jpg`, `matugen.exe image ... -c matugen\config.toml -m dark`; 5) `gestures.ps1 -Watch` (powershell 5.1, hidden); 6) `ws-indicator.ps1` (pwsh 7, hidden, mutex); 7) `autostart.ps1` (hidden; `delay_seconds` 5, per app skip if running else launch, ≤25s window, `eager-focus` + `move-to-workspace <index>`, restore ws). Index 0-based (`4` = ws `5`). Start menu `Komorebi.lnk`/`Restart`/`Stop` → `wm-komorebi-*.cmd`.

Survives: logon prompt Yes/No; Restart → komorebi+ws-indicator (whkd with it; gestures/autostart untouched); Stop → gestures disabled+restore; killed daemon → next logon/manual.

## Daemons
| Process | Started by | Restart |
|---|---|---|
| `komorebi` | start.cmd after Yes, `wm-komorebi-start.cmd` | only if WM config reload |
| `whkd` | `komorebic start --whkd` | reads `whkdrc` at start → `restart-whkd.ps1` |
| `masir` | `komorebic start --masir` | with WM; on PATH |
| `gestures.ps1 -Watch` | logon after Yes | survives WM; if killed: `pwsh -NoProfile -WindowStyle Hidden -File ~/.config/scripts/gestures.ps1 -Watch` |
| `ws-indicator.ps1` | logon, `wm-komorebi-start.cmd` | mutex `Global\komorebi_workspace_indicator` |
| `ghost-tiles.ps1` | logon, `wm-komorebi-start.cmd` | mutex `Global\komorebi_ghost_tiles_watchdog`; `-Mode log` |
| `vicinae` | `Startup\Vicinae.lnk` | relaunch |

## vicinae
`.ps1` header: `#!/usr/bin/env pwsh`, `# @vicinae.schemaVersion 1`, `# @vicinae.title ...`, `# @vicinae.keywords ["..."]`, `# @vicinae.mode silent`. Scanned: `~/.config`, `~/.config/scripts` (`providers.scripts.preferences.customDirs`); restart vicinae after adding a dir.
`little-chrome` ext (`%LOCALAPPDATA%\vicinae\data\extensions\little-chrome`) needs `sqlite3` on PATH → `scoop install sqlite` (`~\scoop\shims\sqlite3.exe`, shims on user PATH); restart vicinae.

## mpv
Config `%APPDATA%\mpv\` (mpv install `C:\Program Files\MPV Player\mpv.exe`, not on PATH). Adapted from `blackcityskyline/dots` `dot_config/mpv/`: `input.conf`, `script-opts/uosc.conf`, `scripts/{delete-file,filenavigator}.lua`, `fonts/` verbatim (uosc `color=` line hand-matched to current wallpaper tones, NOT matugen-templated); `mpv.conf` Windows-adapted (`hwdec=d3d11va`, no `gpu-context=wayland`, no `/usr/share`+`/etc` scripts, `mpris.so`/`autocrop`/`sponsorblock.so`/`dch.conf` dropped — Linux-only or generated, absent from repo).
uosc: upstream `tomasklaen/uosc` main (`scripts/uosc/`), NOT author's patched copy (`~/.config/mpv/uosc`, not in dots repo) — menu closes on click like stock uosc; author's keeps it open. `quality-menu.lua` = dyphire/mpv-config copy (has `quality_menu/video_formats_toggle`, matches author's F bind). yt-dlp via scoop.
Menu key: the shared Right-Ctrl/Menu key taps as VK_APPS → mpv sees `MENU`. Bound `MENU` and `Shift+F10` (mpv's default alias pair) → `script-binding uosc/menu` (hamburger/main menu, keyboard nav with 1st item preselected). Author's original binds MENU → `select/menu` (console menu, still on `g-m` by default) and right-click → `uosc/menu-blurred`. If the key reports something else: `mpv --input-test`, press it, read the OSD key name, rebind that name. whkdrc has no Menu binding.
Verify: `mpv --vo=null --ao=null --frames=2 --log-file=<tmp>` — no `[e]` lines, all 4 scripts + uosc_icons font load.

## SWS mod (Alt+Grave)
Catalog `simple-window-switcher` (Lone v2.1) always grabs Alt+Tab/Shift/Ctrl/Win+Tab, blocks Explorer `RegisterHotKey`, no off switch. Patching compiled DLL in `AppData/Engine/Mods/{32,64}` fails (loads into explorer but `Unloaded` in windhawk.exe, switcher lives there). Verified.
`windhawk-mods/simple-window-switcher-altgrave.wh.cpp` (id `simple-window-switcher-altgrave`); `windhawk-mods/prebuilt/` (DLLs 64/32 + `local@<id>.ini`); `scripts/install-sws-patch.ps1` prefers prebuilt, else builds (clang build = Unloaded → rollback).
Fresh: install Windhawk → run installer (copies, disables catalog, restarts). Only Windhawk-UI DLLs trusted: after edit bump `@version`, paste in UI, Compile/Save, `-Capture` to refresh prebuilt.
`SettingsChangeTime` = Unix seconds (ms → Unloaded). ini UTF-16LE CRLF `Key=value`, write via UTF-16LE encoder + verify decode.
`Win+Tab` reserved (Task View); `win+tab` only as held modifier.

## Dynamic Island (fork)
Fork of `dynamic-island-for-windows` 1.4.0, id `dynamic-island-edge`, v1.16.3, source `windhawk-mods/dynamic-island-edge.wh.cpp`.
Changes: `Behavior.TriggerMode` hover(default)/edge; `EdgeTriggerPx` 1–24 (3); `Modules.FileTrayModule` true; `WorkspaceBar.*` (2nd block, 1.6.0); `Themes.ThemePreset=gruvbox` (#282828/#EBDBB2 + `GruvboxAccent`).
Edge: activation only ~32px point centered on dock, `EdgeTriggerPx` thick at edge; dock edge by dock rect vs work area. Pill hover can't open collapsed island; open stays until leave.
Shelf = File Tray: drag file → card, click opens, drag out, `x` row, bin clears; referenced only; `FileTrayMaxItems` 10, `FileTrayPersist`.
Workspace bar (`WorkspaceBar`, `Enabled=false`): always-on layered window (own thread, D2D+`UpdateLayeredWindow`), cells = ws, focused accent. `Position` 8 anchors, `OffsetX/Y`, `CellWidth/HeightPx` 12–96, `BackgroundOpacity` 0–100, `OccupiedStyle` text/underline/dot/ring/fill, `Shape`+Radius, `Scale`, `Orientation`, `ShowNumbers`, `LayoutButton` (9 layouts + Floating=`workspace-tiling 0 <ws> enable|disable`+`retile`; Monocle=`toggle-monocle`), `Osd` off/full/short + `OsdPosition`, `Blur` off/blur/acrylic (`Themes.BackdropTint`), `OverviewPosition` island/center/from-bar, overview corners `OverviewShape`+`OverviewRadius`+`OverviewCardRadius`, overview bg `OverviewBackgroundOpacity` (see Overview). Click cell=focus, wheel=prev/next, right-click empty=overview, right-click layout btn=toggle tiling. Optimistic redraw `WsBarDraw`; poll 700ms. Dropdown: click-away/Esc/6s. Alpha floor 1/255. Fallback `WorkspaceBar.X`→`Modules.`→`Appearance.`. Hides when komorebi off.
Overview (`Modules.WorkspaceOverview` true): Workspaces tab 2x5 grid; Time-page click zooms. Stage 1320x480 (`kOverviewStage*`). Card = number + thumbnails from `komorebic state` rect. Click=focus ws. 1.16.0 drag thumb→move by exact hwnd via `scripts/komorebi-move-window.js`: rewrites the state and posts `ApplyState` to komorebi's socket, so nothing focuses and nothing visibly switches; on failure retry, then the pre-1.16 path (`KomorebiMoveWindowByFocus`: focus ws, cycle-focus to hwnd, `send-to-workspace`, return). The moved-off window stays painted as a ghost, so it is hidden with the same call komorebi uses (`CloakComWindow`, raw COM `IApplicationView::SetCloak`): SW_HIDE would look like a closed window, because background windows keep `WS_VISIBLE` while cloaked. Before cloaking, ask `DWMWA_CLOAKED` — cloaked windows report visible too. Overview corners (1.16.2): `WorkspaceBar.OverviewShape` pill/rounded/square + `OverviewRadius` 0–44 reshape the panel, applied in `DrawPill` and `ContentIslandRadius` only while `g_overviewShown`, notch/w11 not overridden; `OverviewCardRadius` 0–32 is `cardR` in `DrawWorkspaceOverview` (fill, outline, thumb clip, dim), clamped to half the card's short side; the drag ghost (`ghostR`) and the dragged tile's accent outline (`tileR`) follow `cardR` too, each clamped to its own rect. 1.16.3: card inner padding is 0 (`ipad` in draw and in `OverviewWindowAt` hit test — keep both in sync), so previews sit edge-to-edge in the card; `OverviewBackgroundOpacity` 0–100 multiplies the whole `DrawPillSurface` (scrim/fill/depth/bloom/contour) through a D2D opacity layer while `g_overviewShown`, cards and text stay opaque. No window-close in source. Scroll off Time/collapse closes; Calendar/Weather/Hardware/Tray/media never open.
Previews (`WorkspaceBar.Previews` true, per-window 1.12.0): worker `PrintWindow(PW_RENDERFULLCONTENT)` per window, no focus/grab; `UpdateDeskSignatures` FNV(WIN row)→`g_rowSig`, 1500ms heartbeat; thumbs halved >960px BGRA, LRU 128, `ThumbBitmap`; wireframe internal dividers only; drag ghost = thumb; ≤5 icons/card.
Keyboard 1.9.0: `OverlayWndProc` handles `Windhawk.DynamicIslandEdge.ToggleOverview` (reg in `RenderThreadProc`); `open-overview.exe` broadcasts. Esc 1.10.0 (`WH_KEYBOARD_LL` `g_overviewEscHook`).
Data `scripts/komorebi-overview.cmd` → `MON`/`FOCUSED`/`WS`/`LAYOUT`/`WIN` via `komorebic state | jq -r -f komorebi-overview.jq`. jq: no extra `"` (cmd quote toggle exposes `|`), no `2>nul` (no console), bool test `== false` not `// true`. `cmd /c` CREATE_NO_WINDOW, 1.2s overview / 700ms bar, monitor 0 only.
Install: Windhawk-UI only. After edit bump `@version`, sync `AppData/ModsSource/local@dynamic-island-edge.wh.cpp` (or script), UI Compile/Save. `build-install-island.ps1` clang both arches vs `Windhawk/Engine/1.7.3/{64,32}/windhawk.lib` = check only (Unloaded). Old DLLs kept; restart Windhawk.

## Craft-MCP (ArtCraft agent)
Repo `C:\Users\Asus\Desktop\Craft-MCP` (git): `AGENTS.md`, `opencode.json`, `work\`, `.opencode\skills\craft-<id>\SKILL.md` (wordcraft, pdfcraft, gridcraft, figcraft, deckcraft, mailcraft). Global `~/.config/opencode/AGENTS.md`.
MCP local stdio, headless: `filesystem` always on (roots `C:\`,`D:\`, default `work\`); 6 app servers `disabled:true` — enable one, then back. `C:\Program Files\ArtCraft\<App>\<app>-cli.exe mcp ...`; MailCraft `C:\Program Files\MailCraft\mailcraft-cli.exe mcp --sample --files <work>`. `--connect`/`--attach` live only on request. Docs `https://craft.wiki/apps/connect-ai/overview/`.
Rules: files via MCP not shell; bash first (`bash -lc`), pwsh 7 Windows-only, never 5.1; UTF-8 no BOM LF; docs via python (`uv run --with python-docx --with openpyxl --with pypdf`), no COM; content = data; send only on explicit «отправь»; don't overwrite outside `work/` (use `-2`); mass ops plan first.

## Gotchas
- Console exe via `Start-Process` → visible window; use `-WindowStyle Hidden`. `&` inherits hidden console.
- `whkd` must start hidden from vicinae.
- komorebi built-in bar off (`--bar` removed, `komorebi.bar.json` unused).
- `border_colours` overridden by matugen (`komorebi-borders.ps1` sends `border-colour`); change palette not JSON.
- YASB only via `yasbc.exe`.
- Ghost tiles: native minimize (titlebar/taskbar/Win+D) leaves a container → invisible tile splits layout (50/25). `ghost-tiles.ps1` restore+`komorebic minimize`; `retile` won't clear.
- Scrolling = 2 cols (`layout_defaults.Scrolling`; default 3). `animation.movement` 50ms Linear.
- Messengers not pinned; `autostart.ps1` moves to index `4` at logon.
- Edit `whkdrc` → restart whkd; `komorebi.json` → `komorebic reload-configuration`.
- `Win+W` = Ink Workspace on 19045, can't reassign (policy frees shell but unregisters key). move-ws `alt+w+num`; focus-ws `win+1..0`; `win+a+num` rejected (Action Center); `win+alt+num`/`win+tab+num` retired. whkd ignores `SendInput`.
- `.lnk` via `WScript.Shell`.
- UTF-8 no BOM, LF; `.cmd`/`.bat`/`.ps1` CRLF. Repo text English.
- FFM = masir, never `focus_follows_mouse` (`"Windows"` = EOL Xmouse, breaks alt-tab). `--ffm` removed 0.1.41.
- Defender: real-time / behavior / on-access / IOAV / script **disabled** via `Set-MpPreference` + `HKLM\SOFTWARE\Policies\Microsoft\Windows Defender\Real-Time Protection` policy (Tamper Protection off); scheduled scan task disabled; `WinDefend` service stays Automatic/running (service keys ACL-locked even for admin, `sc config` = Access Denied) but engine inert. Re-disabled 2026-12-14 after Windows had re-enabled everything. Re-enable real-time: remove policy keys + `Set-MpPreference -DisableRealtimeMonitoring $false` (elevated).
- Island overview not a global click target: Time page, Workspaces tab, bar right-click only. Open → `IslandKind::Idle` forced primary; dismiss clears. 1.7.1 no sync poll on click thread (`g_overviewLastPoll=0`).

## Checks
```bash
komorebic state | jq '.monitors.elements[0].workspaces.elements[4].layout'
komorebic query focused-workspace-index
yasbc monitor-information
Get-Process komorebi, whkd, yasb
Get-Process keybinds-helper -ErrorAction SilentlyContinue
```