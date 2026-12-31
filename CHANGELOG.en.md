# Changelog

[简体中文](CHANGELOG.md) | [繁體中文](CHANGELOG.zh-TW.md) | **English**

This project follows [Semantic Versioning](https://semver.org/). The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/).

## [Unreleased]

### Fixed

- In single-page mode, turning from a landscape page (for example 4:3) to a portrait page (for example a 3:4 page rotated 90°) left the window at its old size with black bars on both sides; the window now reliably resizes to the current page ratio on page turns.
- Rapidly opening another PDF could let late tile results from the previous document land in the new document's render cache, showing stale pages indefinitely; late tiles from an older document generation are now discarded.
- With "follow page aspect" turned off but "lock aspect ratio" left on (the default), turning pages still resized the window; "follow page aspect" now controls only automatic resizing on page turns, while "lock aspect ratio" applies only to manual drag-resizing (locked to the current page's ratio).
- Clicking a deleted or moved file in "Recent" only flashed a 1.8-second toast at the bottom of the window, which was easy to miss and looked like nothing happened; clicking now shows a clear warning dialog (with an option to remove the entry) and marks missing entries in the list with a dimmed name and a "Deleted or moved" label.

## [1.3.1] - 2026-12-18

### Fixed

- Home thumbnails for recent files kept their document open, so lingering on the home screen accumulated PDFium memory and file handles; each thumbnail now closes its document right after rendering.
- Hand-editing `settings.ini` with an out-of-range zoom (for example `CustomZoom=1E308`) could make the window compute invalid sizes; `ZoomMode` is now clamped to 0-2 and `CustomZoom` to 0.1-8.0.
- Opening a file from the command line or Explorer while another instance was running could silently drop it when forwarding failed; it is now retried and logged.
- The global screenshot hotkey (`Ctrl+Q`) could stop working and window rounding could stop appearing after switching theme or border mode; both are now re-registered and retried.
- In the light theme, header button hover and the maximize button flashed a dark square; the color now follows the theme.
- Shortcut hints in the About dialog and on the home screen now come from the shared localized strings (`Ctrl O` was shown instead of `Ctrl+O`), and very long toast messages no longer run off screen.
- Minimizing the window in continuous scrolling mode and restoring it returned to the first page instead of the previous reading position; the scroll position is now preserved, and single-page mode still stays on the same page.

## [1.3.0] - 2026-12-06

### Added

- Recent files now remember the page where each document was closed, and reopening one (including the startup "open last file" path) returns to that page. Disable it with Settings → Resume last reading page.

### Fixed

- Dragging a text selection to the top or bottom edge did not scroll, so selecting beyond the viewport was impossible; the view now auto-scrolls and keeps extending the selection.
- With "Auto-copy selected text" enabled, double-clicking a word did not write it to the clipboard; it now copies immediately.
- Dragging within a single character was treated as a click and cleared the selection; single-character selections now survive mouse-up.
- The copy toast took foreground focus away from the main window, so `Ctrl+C` and arrow keys immediately afterwards did nothing; the toast no longer steals focus.

## [1.2.0] - 2026-12-03

### Changed

- Top-bar buttons now read pin, minimize, maximize, and close from left to right. The maximize button only toggles the window state; fullscreen stays on the context menu and `F11`.

### Fixed

- Leaving fullscreen from a maximized window did not restore the maximized state.

## [1.1.0] - 2026-12-03

### Added

- GitHub release update check: checks at startup and periodically while running (on by default; can be disabled in Settings). A new release does not interrupt reading; closing the window asks whether to open the download page. "Check for updates…" runs a check on demand.
- UI language switching between Simplified Chinese, Traditional Chinese, and English: Settings ▸ Language offers Follow system / 简体中文 / 繁體中文 / English, and the menu, home screen, about, password dialog, and engine errors switch immediately. Each language uses the matching system font (YaHei, JhengHei, Segoe UI) with automatic fallback.
- Documentation is now available in Simplified Chinese, Traditional Chinese, and English: README, contribution guide, security policy, changelog, manual acceptance checklist, and GitHub issue/PR templates.
- README now explains security-software false positives and points to the issue tracker for reports.

### Changed

- README now focuses on core selling points: removed UI minutiae such as the no-menu-bar and home-screen blurbs, moved operation, shortcut, and configuration details to `docs/usage*`, and added the global `Ctrl+Q` capture workflow for asking AI.
- The bundled PDFium is no longer extracted to `%TEMP%`; `.cache` next to the exe and `%LOCALAPPDATA%\LiteReader` take precedence, and the `SetDllDirectory` call is gone.
- Resizing the window in continuous scrolling no longer keeps the page aspect ratio; "Lock window aspect ratio" and "Follow page ratio" apply only in single-page presentation mode (their menu items are grayed out in continuous scrolling).
- Removed global arrow-key paging and its keyboard hook: it clashed with other applications and was not worth it; arrow keys still page inside the window, and global `Ctrl+Q` capture remains toggleable via `RegisterHotKey`.

### Planned

- Text search and bookmarks/outline (not scheduled)
- Mixed-DPI multi-monitor support

## [1.0.0] - 2026-12-01

The first open-source release.

### Added

- Single-file portable build: the PDF engine (PDFium) is embedded as a compressed resource and extracted at runtime, with no installation or extra DLLs.
- Continuous scrolling and single-page/presentation reading modes; in presentation mode the window adjusts to the page aspect ratio.
- The window fits the page ratio when a file is opened; drag-resizing locks the ratio by default.
- Home screen: a large open entry, recent files with thumbnails (up to 6, individually removable), and an option to reopen the last file on launch.
- Borderless window, an auto-hiding top bar, always-on-top, fullscreen, and a native-frame toggle.
- Three-state theme (light / dark / follow system), plus `--dark` / `--light` launch flags.
- Text selection, copy, and select-all; highlighting and hit testing on rotated pages.
- Global arrow-key paging and global `Ctrl+Q` page capture (separately toggleable in the menu).
- Page-area capture to the clipboard (no top bar, background, or scrollbars).
- Portable `settings.ini` (falls back to `%APPDATA%\LiteReader` when the exe directory is read-only).
- Single instance: relaunching forwards the file to the running window.
- Build, self-test, and developer-probe scripts; GitHub Actions CI and tag-driven releases.

### Known Limitations

- Windows 10 / 11 x64 only.
- No text search, bookmarks, annotations, forms, printing, or OCR.
- Global hotkeys are limited by Windows UIPI while an elevated window is focused.
- Large documents with thousands of pages need a page-size pre-scan on first open, which may take 1–3 seconds.

[Unreleased]: https://github.com/zalexk/LiteReader/compare/v1.3.1...HEAD
[1.3.1]: https://github.com/zalexk/LiteReader/releases/tag/v1.3.1
[1.3.0]: https://github.com/zalexk/LiteReader/releases/tag/v1.3.0
[1.2.0]: https://github.com/zalexk/LiteReader/releases/tag/v1.2.0
[1.1.0]: https://github.com/zalexk/LiteReader/releases/tag/v1.1.0
[1.0.0]: https://github.com/zalexk/LiteReader/releases/tag/v1.0.0
