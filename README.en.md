# LiteReader

[![CI](https://github.com/zalexk/LiteReader/actions/workflows/ci.yml/badge.svg)](https://github.com/zalexk/LiteReader/actions/workflows/ci.yml)
[![Release](https://img.shields.io/github/v/release/zalexk/LiteReader?sort=semver)](https://github.com/zalexk/LiteReader/releases)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](LICENSE)
![Platform](https://img.shields.io/badge/platform-Windows%2010%20%7C%2011%20x64-0078D4)

[简体中文](README.md) | [繁體中文](README.zh-TW.md) | **English**

A lightweight, portable, borderless, always-on-top PDF reader for Windows 10/11 x64. One executable, double-click and read.

- **Single file**: `LiteReader.exe` is about 3.5 MB and embeds the PDF engine (PDFium). Copy it anywhere; it does not write to the registry and needs no installation.
- **Lightweight**: about 60–85 MB resident memory for a typical document, with first paint in about 0.3–0.5 s (measured at 175% DPI on a 2560×1600 display).
- **Two modes**: continuous scrolling, or presentation mode that shows one page at a time while the window matches the page aspect ratio.
- **Reading memory**: reopening a file from Recent returns to the page where you last closed it (can be turned off in Settings).
- **Global capture for AI**: with the global shortcut enabled, press `Ctrl+Q` while any app is in front to copy the current page area, then paste it into an AI chat or notes.
- **Update checks**: checks GitHub Releases on startup and while running (can be turned off from the context menu). If a new version is found, closing the window offers to download it. A manual "Check for updates…" is also available.

Stack: C# 5 (.NET Framework 4.8, included with Windows—no runtime to install) + WinForms + GDI+ + PDFium (P/Invoke). PDFium is embedded in the exe as a deflate resource and extracted to a cache directory at runtime.

## Download

Download the latest `LiteReader.exe` from [Releases](https://github.com/zalexk/LiteReader/releases/latest). Put it anywhere and double-click; there is no installer.

- Requirements: Windows 10 / 11 x64. ARM64 and 32-bit systems are not supported.
- Portable: settings live in `settings.ini` next to the exe; if that directory is not writable, they fall back to `%APPDATA%\LiteReader\`.
- Verification: every release ships `SHA256SUMS.txt`.

```powershell
Get-FileHash .\LiteReader.exe -Algorithm SHA256
```

> The exe is not code-signed, so SmartScreen may show "Windows protected your PC" on first launch. Choose "More info → Run anyway", or build from source. LiteReader does not collect data or write to the registry; update checks only access the GitHub Releases page. If a security product flags it, open an [issue](https://github.com/zalexk/LiteReader/issues) with the product name, version, and a screenshot of the warning.

## Screenshots

Continuous reading (light, page-edge layout) / dark background:

![continuous](docs/screenshots/continuous-light.png)
![dark](docs/screenshots/continuous-dark.png)

Presentation mode: a 4:3 page becomes a 4:3 window, a 16:9 page becomes a 16:9 window, and a portrait (rotated 90°) page becomes a portrait window:

![4x3](docs/screenshots/presentation-4x3.png)
![16x9](docs/screenshots/presentation-16x9.png)
![rotated](docs/screenshots/presentation-rotated.png)

Text selection:

![selection](docs/screenshots/text-selection.png)

## Features

- **Reading**: continuous scrolling and single-page/presentation modes; fit width, fit page, actual size, and cursor-centered zoom.
- **Text**: drag to highlight (auto-scrolls when you drag to the top/bottom edge), double-click to select a word, `Ctrl+C` to copy; supports 0°/90°/180°/270° rotated pages.
- **Capture**: `Ctrl+Q` copies the visible page area to the clipboard (no top bar, background, or scrollbars); with the global shortcut enabled, it works from any app, handy for pasting into an AI chat while studying or working.

## Quick start

```text
LiteReader.exe                 start the app
LiteReader.exe D:\book.pdf     open a specific file
```

You can also drag a PDF into the window. Launching the exe again hands the file to the window that is already running (single instance).

From a source checkout:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\run.ps1 samples\4x3-text.pdf
```

## Usage

After opening a PDF, scroll with the wheel, zoom with `Ctrl+wheel`, drag to select text, copy with `Ctrl+C`, and capture with `Ctrl+Q`. See [Usage](docs/usage.en.md) for the full mouse/keyboard reference, context menu, and configuration keys.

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
  MainForm.Actions.cs     Open / zoom / mode / fullscreen / maximize / always-on-top / capture
  MainForm.Menu.cs        Context menu
  MainForm.Home.cs        Home: open entry, recent files, thumbnails, drop hint
  MainForm.Theme.cs       Theme application and switching
  MainForm.Language.cs    UI language switching (Simplified / Traditional / English)
  Pdf\                    PDFium declarations, render thread, layout, rotation, tile cache
  App\                    Settings, UI strings (3 languages), single instance, DPI, theme, resource DLL, thumbnails
  Input\GlobalKeys.cs     Low-level keyboard hook + RegisterHotKey
  Ui\                     Toast / password dialog / about dialog / menu theme renderer
assets\                   Application manifest and icon
docs\                     Usage docs, screenshots, and the manual acceptance checklist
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

## Contributing

Issues and PRs are welcome. Read [CONTRIBUTING.en.md](CONTRIBUTING.en.md) first; report security issues privately through [SECURITY.en.md](SECURITY.en.md), not in public issues. By participating you agree to follow the [CODE_OF_CONDUCT.en.md](CODE_OF_CONDUCT.en.md).

## License

[MIT](LICENSE) © 2026 LiteReader contributors.

Unofficial translations of the license: [简体中文](docs/licenses/LICENSE.zh-CN.md) · [繁體中文](docs/licenses/LICENSE.zh-TW.md). The English text in `LICENSE` is the authoritative version.

The only third-party binary distributed with the app is PDFium (BSD-3-Clause). See [THIRD-PARTY-NOTICES.en.md](THIRD-PARTY-NOTICES.en.md) for its origin, version, and checksum.
