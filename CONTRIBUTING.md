# Contributing to Glint

Bug reports, ideas and pull requests are all welcome.

## Report a bug

Use the [bug form](https://github.com/everylunchroo/glint/issues/new/choose). The most useful details are your Windows version, how many monitors you have and their scaling, and the last lines of `%LOCALAPPDATA%\Glint\glint.log`.

Found a security problem? Please [report it privately](SECURITY.md) instead.

## Suggest a change

For anything bigger than a small fix, start a [discussion](https://github.com/everylunchroo/glint/discussions) first, so you don't spend an evening on something that doesn't fit. Two things won't change:

- **Glint stays offline.** No uploads, accounts or statistics.
- **Glint stays small.** It takes still captures and marks them up. It has no dependencies beyond .NET and Windows.

## Build and test

You need Windows and the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0).

```powershell
dotnet test .\Glint.Tests
dotnet run --project .\Glint
```

Only one copy of Glint runs at a time. If yours seems to exit straight away, exit the installed one from the tray first.

To build the same single file as a release:

```powershell
dotnet publish .\Glint -p:PublishProfile=release
```

## Find your way around

```mermaid
flowchart LR
  Hook["KeyboardHook<br>sees PrtSc"] --> Tray["TrayApp<br>runs a capture"]
  Tray --> Shots["Shots<br>grabs the screen"]
  Shots --> Overlay["OverlayForm<br>select and draw"]
  Overlay --> Tray
  Tray --> Out["clipboard, file or OCR"]
```

| File | What it does |
|---|---|
| `TrayApp.cs` | Tray menu, and what happens after a capture |
| `KeyboardHook.cs` | Listens for the capture keys |
| `Shots.cs` | Grabs the screen, copies and saves |
| `OverlayForm*.cs` | The frozen screen: selecting, drawing, animation, painting |
| `Toolbar*.cs`, `Icons.cs` | The toolbar and its animated icons |
| `Shapes.cs` | Pen, arrow, text, pixelate and the other marks |
| `Native.cs` | Every call into the Windows API |

Glint works in physical pixels everywhere and ignores Windows' rescaling on purpose. That is what keeps captures sharp across monitors with different scaling, so please test layout changes at 100% and at 150%.

## Open a pull request

- Keep it to one change, with a test where there is logic to test.
- Name commits like `fix: keep the toolbar on screen` or `feat: add an ellipse tool`.
- For anything visible, add a before and after picture.

By contributing, you agree that your work is released under [GPL-3.0](LICENSE).
