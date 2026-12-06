# Manual Acceptance Checklist

[简体中文](manual-testing.md) | [繁體中文](manual-testing.zh-TW.md) | **English**

Automated tests cover rendering, text selection, startup, and memory. The interactions below still need a pass on real hardware. Run them on Windows 10 and Windows 11, and at both 100% and 175% display scaling.

## Startup and Home

- [ ] Double-clicking the exe shows the home screen instead of opening the last file directly
- [ ] "Open PDF" or dropping a PDF into the window opens it
- [ ] Recent files show thumbnails; hovering and clicking `×` removes an entry (without deleting the file)
- [ ] Reopening a recent file returns to its last closed page; with Settings → Resume last reading page off, it starts on page 1
- [ ] Right-click → Settings → Open last file on startup, then restart: the last file opens directly
- [ ] Launching the exe again with another PDF forwards the file to the existing window

## Reading and Rendering

- [ ] Wheel scrolling is smooth, page gaps look right, and no white blocks or misalignment appear
- [ ] Pressing `M` enters single-page mode: a 4:3 PDF gets a 4:3 window and the page fills it without letterboxing
- [ ] 16:9 and 90°-rotated PDFs get the correct window ratio in presentation mode
- [ ] Switching between single-page and continuous modes leaves the window size unchanged
- [ ] `↑`/`↓` and the wheel both turn pages in single-page mode; `↑`/`↓` scroll smoothly in continuous mode
- [ ] `Ctrl+0` / `Ctrl+plus` / `Ctrl+minus` / `Ctrl+wheel` zoom correctly and stay sharp at high DPI

## Text Selection

- [ ] Dragging shows a blue highlight, and `Ctrl+C` pastes the correct text
- [ ] Right after the copy toast appears, another `Ctrl+C` or an arrow key still acts on the reader (the toast does not steal focus)
- [ ] Dragging to the top/bottom edge auto-scrolls and keeps extending the selection; single-page mode does not auto-scroll
- [ ] Double-clicking selects one word; with auto-copy on, it reaches the clipboard immediately
- [ ] A small drag within one character survives mouse-up as a single-character selection
- [ ] On pages rotated 90°/180°/270°, the selection still lines up with the text
- [ ] Dragging a selection across pages does not crash

## Window and Theme

- [ ] "Always on top" keeps the window in front, and the pin state stays in sync
- [ ] Borderless: drag the top bar to move, drag edges to resize; double-clicking the top bar must **not** maximize (window stays as-is and remains draggable)
- [ ] Top-bar buttons read pin, minimize, maximize, close from left to right; maximize only toggles the window state and does not enter fullscreen (use `F11` or the context menu for fullscreen)
- [ ] Right-click → Settings → Theme switches light/dark/follow-system immediately
- [ ] Right-click → Settings → Language: switching Simplified/Traditional/English updates the menu, home screen, about dialog, and engine errors, and swaps the font (YaHei / JhengHei / Segoe UI)
- [ ] "Follow system" reacts when Windows changes to dark mode
- [ ] `F11` enters fullscreen and `Esc` leaves it; toggling fullscreen and presentation mode does not jump the size
- [ ] After closing and reopening, always-on-top/global/theme/mode/locked-ratio settings persist

## Capture and Global Hotkeys

- [ ] `Ctrl+Q` capture pasted into Paint contains only page content, with no top bar or background
- [ ] With global `Ctrl+Q` enabled, pressing `Ctrl+Q` in a browser still captures the page
- [ ] Global hotkeys stop working while an elevated window is focused (expected behavior, not a defect)

## Multi-Monitor and DPI

- [ ] The window displays correctly when the primary and secondary monitors use different scaling
- [ ] Dragging the window from a 100% monitor to a 175% monitor re-renders text and tiles sharply
