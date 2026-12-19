# Glint

A tray screenshot tool for Windows that replaces Lightshot.

## Keys

| Key | Action |
|---|---|
| Delete or PrtSc | Freeze the screen and select a region. Delete only counts on its own (Shift+Del etc. pass through) and is left alone while a Glint window is in front. |
| Ctrl+PrtSc | Same, after a 3 s delay (for menus and hovers) |
| Shift+PrtSc | Capture the monitor under the cursor, copy it and save it |
| Alt+PrtSc, Win+PrtSc | Left to Windows |

In the overlay:

- Select an area by dragging. Drag the handles to resize, drag inside to move, or use the arrow keys (Shift for 10 px).
- Ctrl+A selects the whole monitor.
- Tools: P pen, M marker, L line, A arrow, R rectangle, T text, B pixelate. Hover the pen button for the marker, and the line button for the arrow and rectangle. Scroll the mouse wheel to change the stroke size.
- Text: click to type, Enter to finish (Shift+Enter for a new line).
- The color you pick is remembered for the next capture (`%LOCALAPPDATA%\Glint\settings.json`).
- Ctrl+Z undoes the last change.
- Enter, Ctrl+C or a double-click copies the capture. Ctrl+S opens Save as. Ctrl+T copies the text in the capture (OCR). Esc or a right-click closes.

## How it fixes Lightshot's problems

- **Multi-monitor and DPI.** Glint uses Per-Monitor-V2 DPI awareness. It draws one overlay across the whole virtual desktop in physical pixels, 1:1 with the capture. It ignores the WM_DPICHANGED rescale that causes offset or blurry captures on scaled and secondary monitors.
- **PrtSc conflicts.** A low-level keyboard hook takes PrtSc before Windows' Snipping Tool binding or another app's hotkey does. The screen is frozen on key-down, so the first press always works.
- **Public uploads.** Glint never uploads anything. Captures are copied to the clipboard as PNG and DIB, and saved to `Pictures\Glint`. That folder is also the history (tray menu → History…).
- **Missing features.** Glint adds a delay timer, offline OCR (Windows.Media.Ocr), a pixelate tool, history, post-capture crop and resize, a marker and multi-line text.

## Build, test, install

```powershell
dotnet test .\Glint.Tests
.\install.ps1            # publishes to ~\.glint\app and starts it at logon
.\install.ps1 -Uninstall # removes the logon task
```

Errors are logged to `%LOCALAPPDATA%\Glint\glint.log`.

## Known limits

- OCR uses the Windows OCR language packs that are installed (Settings → Time & language → Language).
