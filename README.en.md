# LiteReader

[![CI](https://github.com/zalexk/LiteReader/actions/workflows/ci.yml/badge.svg)](https://github.com/zalexk/LiteReader/actions/workflows/ci.yml)
[![Release](https://img.shields.io/github/v/release/zalexk/LiteReader?sort=semver)](https://github.com/zalexk/LiteReader/releases)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](LICENSE)
![Platform](https://img.shields.io/badge/platform-Windows%2010%20%7C%2011%20x64-0078D4)

[简体中文](README.md) | [繁體中文](README.zh-TW.md) | **English**

A lightweight, portable, borderless, always-on-top PDF reader for Windows 10/11 x64. One executable, double-click and read.

- **Single file**: `LiteReader.exe` is about 3.5 MB and embeds the PDF engine (PDFium). Copy it anywhere; it does not write to the registry and needs no installation.
- **Lightweight**: about 60–85 MB resident memory for a typical document, with first paint in about 0.3–0.5 s (measured at 175% DPI on a 2560×1600 display).
- **No menu bar**: no title bar and no menu bar—every command lives in the context menu. The only chrome is a slim top bar that appears when the pointer approaches the top edge.
- **Two modes**: continuous scrolling, or presentation mode that shows one page at a time while the window snaps to the page aspect ratio.
- **Fits the page on open**: the window adopts the page aspect ratio when a file is opened; drag-resizing keeps the ratio locked by default.
- **Home screen**: a large "Open PDF" target plus recent files with thumbnails; optionally reopen the last file on launch.
- **Themes**: light / dark / follow system, also selectable with `--dark` / `--light`.
- **UI language**: Simplified Chinese / Traditional Chinese / English, switchable from Settings ▸ Language; follows the system by default.

Stack: C# 5 (.NET Framework 4.8, included with Windows—no runtime to install) + WinForms + GDI+ + PDFium (P/Invoke). PDFium is embedded in the exe as a deflate resource and extracted to a cache directory at runtime.

## Download

Download the latest `LiteReader.exe` from [Releases](https://github.com/zalexk/LiteReader/releases/latest). Put it anywhere and double-click; there is no installer.

- Requirements: Windows 10 / 11 x64. ARM64 and 32-bit systems are not supported.
- Portable: settings live in `settings.ini` next to the exe; if that directory is not writable, they fall back to `%APPDATA%\LiteReader\`.
- Verification: every release ships `SHA256SUMS.txt`.

```powershell
Get-FileHash .\LiteReader.exe -Algorithm SHA256
```

> The exe is not code-signed, so SmartScreen may show "Windows protected your PC" on first launch. Choose "More info → Run anyway", or build from source. LiteReader does not collect data or write to the registry; if a security product flags it, open an [issue](https://github.com/zalexk/LiteReader/issues) with the product name, version, and a screenshot of the warning.

## Screenshots

Continuous reading (light, page-edge layout) / dark background:

![continuous](docs/screenshots/continuous-light.png)
![dark](docs/screenshots/continuous-dark.png)

Presentation mode: a 4:3 page becomes a 4:3 window, a 16:9 page becomes a 16:9 window, and a portrait (rotated 90°) page becomes a portrait window:

![4x3](docs/screenshots/presentation-4x3.png)
![16x9](docs/screenshots/presentation-16x9.png)
![rotated](docs/screenshots/presentation-rotated.png)

Home screen (light / dark, with recent-file thumbnails):

![home light](docs/screenshots/home-light.png)
![home dark](docs/screenshots/home-dark.png)

Text selection and context menu:

![selection](docs/screenshots/text-selection.png)
![menu](docs/screenshots/context-menu.png)

## Features

- **Reading**: continuous scrolling and single-page/presentation modes; fit width, fit page, actual size, and cursor-centered zoom.
- **Window**: borderless, always on top, fullscreen, resize by dragging edges, page-ratio fit on open, and locked ratio while drag-resizing.
- **Text**: drag to highlight, double-click to select a word, `Ctrl+C` to copy; supports 0°/90°/180°/270° rotated pages.
- **Home**: up to 6 recent files, thumbnails generated in the background, and individual entries removable.
- **Global capture**: `Ctrl+Q` captures the page even when another app is in front (enable it in the context menu); `↑`/`↓` page inside the window.
- **Capture**: copies only the visible page area (no top bar, background, or scrollbars) to the clipboard at physical pixel size.
- **Other**: drag-and-drop, single-instance file forwarding, three-state theme, automatic settings save.

## Quick start

```text
LiteReader.exe                 start at the home screen
LiteReader.exe D:\book.pdf     open a specific file
```

You can also drag a PDF into the window, or right-click → Open…. Launching the exe again hands the file to the window that is already running (single instance).

From a source checkout:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\run.ps1 samples\4x3-text.pdf
```

## Usage

### Home

On launch you land on the home screen instead of reopening the last file:

- The large "Open PDF" button (`Ctrl+O`), or drop any PDF into the window.
- Recent files (up to 6) with thumbnails generated asynchronously so startup stays fast; hover the right side of a row and click `×` to remove the entry (this deletes the record, not the file).
- To reopen the last file on launch: right-click → Settings → Open last file on startup.

### Mouse

| Action | Effect |
|--------|--------|
| Wheel | Continuous mode: scroll vertically. Single-page mode: turn pages |
| Shift + wheel | Scroll horizontally |
| Ctrl + wheel | Zoom around the cursor |
| Left drag | Select text (blue highlight) |
| Double-click | Select a word |
| Right-click | Open the menu |
| Drag the top bar | Move the window (borderless mode) |
| Drag a window edge | Resize |
| Drop a file | Open that PDF |
| Home: click "Open PDF" | Choose a file to open |
| Home: click a recent entry | Open that file |
| Home: click × on an entry | Remove it from recent files |

The top bar appears only when the pointer nears the top edge and hides after 2.4 seconds. In single-page/presentation mode it is hidden by default and reappears when the pointer moves to the top. It holds the file name, page number, pin button, fullscreen toggle, minimize, and close.

### Keyboard

| Key | Effect |
|-----|--------|
| ↑ / ↓ | Single-page mode: turn pages. Continuous mode: scroll vertically |
| ← / →, PageUp / PageDown | Same as above |
| Space / Shift+Space | Next page / previous page |
| Home / End | First page / last page |
| M | Toggle continuous / single-page (presentation) mode |
| F11 | Fullscreen |
| Esc | Leave fullscreen |
| Ctrl+O | Open a file |
| Ctrl+W | Close the current document |
| Ctrl+Q | Capture (page area → clipboard) |
| Ctrl+C | Copy selected text |
| Ctrl+A | Select all text on the current page |
| Ctrl+0 | Actual size (100%) |
| Ctrl+plus / Ctrl+minus | Zoom in / zoom out |

### Global hotkeys

Enable `Ctrl+Q` capture in the context menu → Global hotkeys.

| Hotkey | Behavior |
|--------|----------|
| Ctrl+Q | Capture the currently displayed page area to the clipboard from any app. If another app owns the shortcut, LiteReader reports "Ctrl+Q is already in use"; then it works only while LiteReader is focused |

Limitation: when an **elevated window** is in front, Windows blocks global hotkey registration from lower-privilege processes (UIPI), so the shortcut stops working. This is an OS limitation.

### Presentation mode (page-by-page)

Press `M` or right-click → Single page / Presentation. The window keeps its height and changes its width to the current page's aspect ratio:

- A 4:3 PDF → a 4:3 window, with the page filling it and no letterboxing.
- A 16:9 PDF → a 16:9 window.
- A4 portrait → a tall, narrow window.

Opening a file adjusts the window to the page ratio (based on the first page). While drag-resizing, if "Lock window aspect ratio" is on (the default), the window keeps that ratio; turn it off to resize freely. If the page ratio changes on navigation, the window adjusts again. Maximized and fullscreen modes do not resize the window. `Esc`/`F11` leaves fullscreen; pressing `M` returns to continuous scrolling without changing the window size.

### Page capture

`Ctrl+Q` (or right-click → Capture) copies the **currently displayed page area** to the clipboard at physical pixel size: no top bar, background, scrollbars, or gaps exposed by scrolling. Paste it into Paint, WeChat, or Word. A toast confirms the capture dimensions.

### Context menu

```text
Open…                  Ctrl+O
Recent files ▸ (up to 8)
Close document         Ctrl+W
────────────────────
Continuous scrolling   (checked; click the active item to switch to single page)
Single page / Presentation (checked; click the active item to switch to continuous)
────────────────────
Zoom ▸  Fit width / Fit page / Actual size / Zoom in / Zoom out
Window ▸ Always on top / Borderless / Follow page ratio / Lock window aspect ratio / Fullscreen / Minimize / Close window
Global hotkeys ▸ Ctrl+Q capture
Settings ▸ Language (Follow system / 简体中文 / 繁體中文 / English) / Theme (Light / Dark / Follow system) / Open last file on startup
────────────────────
Copy selection         Ctrl+C
Capture (page area)    Ctrl+Q
────────────────────
About / Quit
```

## Configuration

Portable mode: settings live in `settings.ini` **next to the exe**; if that directory is read-only, they fall back to `%APPDATA%\LiteReader\settings.ini`. Every toggle is saved automatically and flushed on exit.

| Key | Default | Description |
|-----|---------|-------------|
| X / Y / Width / Height / Maximized | automatic | Window position and size |
| TopMost | 0 | Always on top |
| Borderless | 1 | Borderless (0 = native frame; drag the title bar / use system resize) |
| Theme | auto | auto = follow system, light, dark |
| Language | auto | UI language: auto = follow system, zh-cn, zh-tw, en |
| SinglePageMode | 0 | Start in single-page/presentation mode |
| ZoomMode | 0 | 0 = fit width, 1 = fit page, 2 = custom |
| CustomZoom | 1.0 | Custom zoom (1.0 = 100% at 96 DPI) |
| FollowPageAspect | 1 | Presentation mode resizes the window to the page ratio |
| LockAspect | 1 | Lock the window ratio while drag-resizing (0 = free resize) |
| GlobalScreenshot | 0 | Global Ctrl+Q capture |
| AutoCopySelection | 0 | Auto-copy after selecting text; 0 = highlight only, press Ctrl+C to copy |
| OpenLastOnStart | 0 | Reopen the last file on launch (0 = home screen) |
| CacheLimitMb | 192 | Render cache limit (MB), which affects memory use |
| LastFile | — | Last opened file |
| Recent0 … Recent7 | — | Recent files list |

## Build from source

No .NET SDK or Visual Studio is required. Everything ships with Windows:

- Windows 10 / 11 x64
- The .NET Framework 4.8 `csc.exe` (`C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe`; **C# 5 only**, and the source is written for C# 5)
- `vendor\pdfium.dll`: 64-bit PDFium (BSD-3-Clause); see [THIRD-PARTY-NOTICES.en.md](THIRD-PARTY-NOTICES.en.md) for its origin and checksum

```powershell
# Build to dist\LiteReader.exe (also copies THIRD-PARTY-NOTICES.md)
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\build.ps1

# Clean rebuild
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\build.ps1 -Clean

# Output to another directory (useful when dist\LiteReader.exe is running)
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\build.ps1 -OutDir out\check
```

The script compresses `vendor\pdfium.dll` into `build\pdfium.dll.deflate`, compiles `src\**\*.cs` with `csc`, embeds the manifest, icon, and PDFium resource, and writes a single exe. New `.cs` files are picked up by the wildcard; the project has no `.csproj`.

`scripts\*.ps1` is intentionally ASCII-only: Windows PowerShell 5.1 reads BOM-less scripts as ANSI, and non-ASCII characters break parsing.

To regenerate the icon:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\build-tools.ps1
out\tools\make_icon.exe assets\app.ico
```

## Testing

The tests use no framework. They compile to exes and report results through the exit code (`0` = pass).

```powershell
# Build the self-test programs into out\tests\
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\build-tests.ps1

# Engine: page sizes / text / coordinates / tile rendering (no interactive desktop needed)
out\tests\EngineTests.exe samples\4x3-text.pdf

# Selection: hit testing / highlighting / clipboard / four rotations (opens a window)
out\tests\UiSelTests.exe samples\4x3-text.pdf samples\rotated.pdf
```

The smoke test runs the engine and selection tests, launches the app, captures a screenshot, and checks memory:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\build-tools.ps1
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\smoke.ps1
```

The UI probe `out\tools\uiprobe.exe` can launch the exe, send mouse and keyboard messages from an action script, and capture screenshots:

```text
out\tools\uiprobe.exe dist\LiteReader.exe samples\4x3-text.pdf out\shot.png "M,wait:600,wheel:down,wait:700"
```

The probe deletes `settings.ini` next to the exe so every run starts from defaults. When testing `dist\LiteReader.exe`, copy it to a temporary directory or back up your settings first.

Run `EngineTests` for rendering, coordinates, rotation, and DPI changes; also run `UiSelTests` for selection, clipboard, or window-behavior changes. See [docs/manual-testing.en.md](docs/manual-testing.en.md) for the manual acceptance checklist.

## CI and releases

- [`.github/workflows/ci.yml`](.github/workflows/ci.yml): builds on `windows-latest`, runs both self-tests, and uploads the exe as a build artifact.
- [`.github/workflows/release.yml`](.github/workflows/release.yml): on a `v*` tag, builds, runs the engine tests, writes a SHA-256 checksum file, and uploads the exe, checksum, and license to a GitHub Release.

Before releasing, set `AssemblyVersion` in `src\AssemblyInfo.cs` to the tag version (for example, `1.2.3.0` for `v1.2.3`), or the release workflow fails. See [CONTRIBUTING.en.md](CONTRIBUTING.en.md) for versioning and commit conventions.

## Project structure

```text
src\                      Application source (C# 5, wildcard build)
  Program.cs              Entry: single instance, --dark/--light, exception handling
  MainForm.cs             Window / painting / layout / top bar / scrollbars / theme
  MainForm.Input.cs       Hit testing, drag-resize, mouse and keyboard, selection, global key state
  MainForm.Actions.cs     Open / zoom / mode / fullscreen / always-on-top / capture
  MainForm.Menu.cs        Context menu
  MainForm.Home.cs        Home: open entry, recent files, thumbnails, drop hint
  MainForm.Theme.cs       Theme application and switching
  MainForm.Language.cs    UI language switching (Simplified / Traditional / English)
  Pdf\                    PDFium declarations, render thread, layout, rotation, tile cache
  App\                    Settings, UI strings (3 languages), single instance, DPI, theme, resource DLL, thumbnails
  Input\GlobalKeys.cs     Low-level keyboard hook + RegisterHotKey
  Ui\                     Toast / password dialog / about dialog / menu theme renderer
assets\                   Application manifest and icon
docs\                     Screenshots and the manual acceptance checklist
samples\                  Test PDFs (generated by tools\make_samples.py)
scripts\                  Build, test, run, and smoke scripts (ASCII-only)
tests\                    Engine and selection self-test sources
tools\                    Probes, capture, and asset generators
vendor\pdfium.dll         Build input (embedded into the exe, not distributed separately)
dist\, build\, out\       Generated files (gitignored)
.github\                  CI, release, Dependabot, issue/PR templates
```

## Known limitations

- Single instance: only one window runs at a time (relaunching forwards files to it).
- No text search, bookmarks/outline, annotations, form filling, printing, or OCR—these are out of scope.
- Opening a very large PDF (thousands of pages) requires a page-size pre-scan and may take 1–3 seconds the first time.
- The window scales with the **system DPI**; mixed-DPI multi-monitor setups have not been tested.
- Global hotkeys do not work while an elevated window is focused (Windows UIPI).
- Home thumbnails are rendered only the first time a file is opened (tens of milliseconds each) and then cached; changes to the same path require reopening the file to refresh the thumbnail.

## Contributing

Issues and PRs are welcome. Read [CONTRIBUTING.en.md](CONTRIBUTING.en.md) first; report security issues privately through [SECURITY.en.md](SECURITY.en.md), not in public issues. By participating you agree to follow the [CODE_OF_CONDUCT.en.md](CODE_OF_CONDUCT.en.md).

## License

[MIT](LICENSE) © 2026 LiteReader contributors.

Unofficial translations of the license: [简体中文](docs/licenses/LICENSE.zh-CN.md) · [繁體中文](docs/licenses/LICENSE.zh-TW.md). The English text in `LICENSE` is the authoritative version.

The only third-party binary distributed with the app is PDFium (BSD-3-Clause). See [THIRD-PARTY-NOTICES.en.md](THIRD-PARTY-NOTICES.en.md) for its origin, version, and checksum.
