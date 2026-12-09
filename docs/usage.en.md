# Usage

[简体中文](usage.md) | [繁體中文](usage.zh-TW.md) | **English**

This is the operation reference for LiteReader. See the [README](../README.md) for download, build, and project overview.

## Usage

### Home

On launch you land on the home screen instead of reopening the last file:

- The large "Open PDF" button (`Ctrl+O`), or drop any PDF into the window.
- Recent files (up to 6) with thumbnails generated asynchronously so startup stays fast; hover the right side of a row and click `×` to remove the entry (this deletes the record, not the file).
- Reopening a file from Recent jumps back to the page you were on when it was closed; turn this off with Settings → Resume last reading page (on by default).
- To reopen the last file on launch: right-click → Settings → Open last file on startup.

![Home (light)](screenshots/home-light.png)
![Home (dark)](screenshots/home-dark.png)

### Mouse

| Action | Effect |
|--------|--------|
| Wheel | Continuous mode: scroll vertically. Single-page mode: turn pages |
| Shift + wheel | Scroll horizontally |
| Ctrl + wheel | Zoom around the cursor |
| Left drag | Select text (blue highlight); drag to the top/bottom edge to auto-scroll and keep selecting; the highlight stays after release. It is not copied by default—press `Ctrl+C`; enable Settings → Auto-copy selected text to copy on release |
| Double-click | Select a word; with auto-copy enabled, the word is copied immediately |
| Right-click | Open the menu |
| Drag the top bar | Move the window (borderless mode) |
| Drag a window edge | Resize |
| Drop a file | Open that PDF |
| Home: click "Open PDF" | Choose a file to open |
| Home: click a recent entry | Open that file |
| Home: click × on an entry | Remove it from recent files |

The top bar appears only when the pointer nears the top edge and hides after 2.4 seconds. In single-page/presentation mode it is hidden by default and reappears when the pointer moves to the top. It holds the file name, page number, pin button, minimize, maximize/restore, and close.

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

Enable `Ctrl+Q` capture in the context menu → Global hotkeys. Once enabled, it is handy for pasting the captured page into an AI chat or notes.

| Hotkey | Behavior |
|--------|----------|
| Ctrl+Q | Capture the currently displayed page area to the clipboard from any app. If another app owns the shortcut, LiteReader reports "Ctrl+Q is already in use"; then it works only while LiteReader is focused |

Limitation: when an **elevated window** is in front, Windows blocks global hotkey registration from lower-privilege processes (UIPI), so the shortcut stops working. This is an OS limitation.

### Presentation mode (page-by-page)

Press `M` or right-click → Single page / Presentation. The window keeps its height and changes its width to the current page's aspect ratio:

- A 4:3 PDF → a 4:3 window, with the page filling it and no letterboxing.
- A 16:9 PDF → a 16:9 window.
- A4 portrait → a tall, narrow window.

Opening a file adjusts the window to the page ratio (based on the first page). While drag-resizing: in single-page presentation mode, "Lock window aspect ratio" (on by default) keeps the page ratio; in continuous scrolling the window always resizes freely, without a ratio lock. If the page ratio changes on navigation, the window adjusts again. Maximized and fullscreen modes do not resize the window. `Esc`/`F11` leaves fullscreen; pressing `M` returns to continuous scrolling without changing the window size.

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
Settings ▸ Language (Follow system / 简体中文 / 繁體中文 / English) / Theme (Light / Dark / Follow system) / Open last file on startup / Check for updates automatically
────────────────────
Copy selection         Ctrl+C
Capture (page area)    Ctrl+Q
────────────────────
Check for updates…
About / Quit
```

Automatic update checks are on by default: one check at startup, then every 6 hours while LiteReader stays open. A new version does not interrupt reading; when you close the window, LiteReader asks whether to open the GitHub download page. Turn off "Settings → Check for updates automatically" to keep only the manual "Check for updates…" command. Update checks only access the GitHub Releases page and upload nothing.

![Update prompt when closing](screenshots/update-dialog-dark.png)

![Context menu](screenshots/context-menu.png)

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
| CustomZoom | 1.0 | Custom zoom (1.0 = 100% at 96 DPI; values outside 0.1-8.0 are clamped) |
| FollowPageAspect | 1 | Presentation mode resizes the window to the page ratio |
| LockAspect | 1 | Lock the page ratio while drag-resizing in single-page mode (continuous scrolling always resizes freely; 0 = fully free) |
| GlobalScreenshot | 0 | Global Ctrl+Q capture |
| AutoCopySelection | 0 | Auto-copy after selecting text; 0 = highlight only, press Ctrl+C to copy |
| OpenLastOnStart | 0 | Reopen the last file on launch (0 = home screen) |
| RestoreLastPage | 1 | Reopen at the page where the document was last closed, including Recent files and startup reopen (0 = always start on page 1) |
| AutoCheckUpdate | 1 | Check GitHub Releases at startup and while running (0 = manual checks only) |
| LastUpdateCheck | — | Last check time (Unix seconds), used to throttle automatic checks |
| CacheLimitMb | 192 | Render cache limit (MB), which affects memory use |
| LastFile | — | Last opened file |
| Recent0 … Recent7 | — | Recent files list |
| RecentPage0 … RecentPage7 | — | Last reading page for each Recent entry (internal; used only when RestoreLastPage=1) |
