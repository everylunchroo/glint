<p align="center">
  <a href="https://github.com/everylunchroo/glint/releases/latest"><img src="assets/banner.png" alt="The word Glint over a blue sea at dawn, selected with Glint's own glowing frame and toolbar" width="100%"></a>
</p>

<p align="center">
  Press <kbd>PrtSc</kbd>, drag, mark it up, paste it anywhere.<br>
  A free screenshot tool for Windows that has no account, no cloud and no uploads.
</p>

<p align="center">
  <a href="https://github.com/everylunchroo/glint/releases/latest/download/Glint.exe"><img src="https://img.shields.io/badge/Download_for_Windows-0A84FF?style=for-the-badge&logo=data:image/svg%2bxml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9IjAgMCAyNCAyNCIgZmlsbD0iI2ZmZiI+PHBhdGggZD0iTTExIDNoMnY5bDMuNS0zLjUgMS40IDEuNEwxMiAxNS44IDYuMSA5LjlsMS40LTEuNEwxMSAxMnpNNCAxOWgxNnYySDR6Ii8+PC9zdmc+" alt="Download for Windows" height="36"></a>
</p>

<p align="center">
  <a href="https://github.com/everylunchroo/glint/releases/latest"><img src="https://img.shields.io/github/v/release/everylunchroo/glint?color=0A84FF&label=version" alt="Latest version"></a>
  <a href="https://github.com/everylunchroo/glint/actions/workflows/ci.yml"><img src="https://img.shields.io/github/actions/workflow/status/everylunchroo/glint/ci.yml?branch=master&label=tests" alt="Test status"></a>
  <a href="https://github.com/everylunchroo/glint/releases"><img src="https://img.shields.io/github/downloads/everylunchroo/glint/total?color=0A84FF" alt="Total downloads"></a>
  <a href="https://github.com/everylunchroo/glint/stargazers"><img src="https://img.shields.io/github/stars/everylunchroo/glint?color=0A84FF" alt="Stars"></a>
  <a href="LICENSE"><img src="https://img.shields.io/github/license/everylunchroo/glint?color=0A84FF" alt="License: GPL-3.0"></a>
</p>

<p align="center">
  <a href="#get-started">Get started</a> ·
  <a href="#what-you-can-do">What you can do</a> ·
  <a href="#shortcuts">Shortcuts</a> ·
  <a href="docs/setup.md">Setup guide</a> ·
  <a href="docs/troubleshooting.md">Troubleshooting</a> ·
  <a href="https://github.com/everylunchroo/glint/discussions">Discussions</a>
</p>

<p align="center">
  <img src="assets/demo.gif" alt="Glint in use: PrtSc freezes the screen, a drag selects a window, an arrow and a note are added, an email address is pixelated, and the capture is copied" width="100%">
</p>

## Get started

1. **[Download `Glint.exe`](https://github.com/everylunchroo/glint/releases/latest/download/Glint.exe)** and move it somewhere it can stay, such as a new `Apps` folder in your user folder. There is no installer and nothing else to install.
2. **Double-click it.** The Glint icon appears next to the clock. If you don't see it, click the **^** arrow on the taskbar.
3. **Press <kbd>PrtSc</kbd>** and drag over what you want. <kbd>Enter</kbd> copies it.

To have it ready every time you sign in, right-click the tray icon and tick **Start with Windows**.

With [Scoop](https://scoop.sh), run these two lines instead of step 1, then start Glint from the Start menu:

```powershell
scoop bucket add everylunchroo https://github.com/everylunchroo/glint
scoop install everylunchroo/glint
```

With [Chocolatey](https://community.chocolatey.org/packages/glint), run this in a terminal opened as administrator instead, then start Glint from the Start menu:

```powershell
choco install glint
```

> [!NOTE]
> Windows will probably say it "protected your PC" the first time, because Glint is new and isn't code signed. Choose **More info**, then **Run anyway**. The [setup guide](docs/setup.md#2-get-past-the-windows-warning) shows how to check the file first.

Needs Windows 11, or Windows 10 version 2004 or later, on a 64-bit PC.

## What you can do

<table>
  <tr>
    <td width="50%" valign="top">
      <img src="assets/markup.png" alt="A price list with one row boxed in red, an arrow and the note 'ask about this'">
      <h3>Mark it up on the spot</h3>
      Pen, marker, lines, arrows, boxes and text, drawn right on the selection. Scroll to change the thickness.
    </td>
    <td width="50%" valign="top">
      <img src="assets/pixelate.png" alt="An email address and phone number hidden under pixelation">
      <h3>Hide what's private</h3>
      Drag the pixelate tool over names, emails or faces before you share.
    </td>
  </tr>
  <tr>
    <td valign="top">
      <img src="assets/ocr.png" alt="A capture above the same words pasted as plain text">
      <h3>Copy text out of a picture</h3>
      <kbd>Ctrl</kbd>+<kbd>T</kbd> copies the words in the selection. It runs on your PC, using the text recognition built into Windows.
    </td>
    <td valign="top">
      <img src="assets/colors.png" alt="The color palette open above the toolbar, with the sun circled in yellow">
      <h3>Pick a color once</h3>
      Glint remembers it for the next capture.
    </td>
  </tr>
</table>

It also does the small things that matter every day:

- **Freezes the screen the moment you press the key**, so menus, tooltips and videos stay put.
- **Handles several monitors with different scaling** as one surface, captured pixel for pixel.
- **Waits three seconds** on <kbd>Ctrl</kbd>+<kbd>PrtSc</kbd>, for menus that close when you press a key.
- **Lets you change your mind.** Resize or move the selection, nudge it with the arrow keys, undo any mark.
- **Keeps a history.** Every copied capture is also saved in `Pictures\Glint`, and **History…** in the tray menu shows them.

## Shortcuts

| Anywhere | |
|---|---|
| <kbd>PrtSc</kbd> | Freeze the screen and select an area |
| <kbd>Ctrl</kbd>+<kbd>PrtSc</kbd> | The same, after 3 seconds |
| <kbd>Shift</kbd>+<kbd>PrtSc</kbd> | Copy and save the whole monitor under the pointer |
| <kbd>Delete</kbd> | Same as <kbd>PrtSc</kbd>. Off until you tick **Delete key also captures** in the tray menu |

<kbd>Alt</kbd>+<kbd>PrtSc</kbd> and <kbd>Win</kbd>+<kbd>PrtSc</kbd> still belong to Windows.

Once the screen is frozen:

| Finish | | Draw and adjust | |
|---|---|---|---|
| <kbd>Enter</kbd> or double-click | Copy | <kbd>P</kbd> <kbd>M</kbd> | Pen, marker |
| <kbd>Ctrl</kbd>+<kbd>S</kbd> | Save as… | <kbd>L</kbd> <kbd>A</kbd> <kbd>R</kbd> | Line, arrow, box |
| <kbd>Ctrl</kbd>+<kbd>T</kbd> | Copy the text | <kbd>T</kbd> <kbd>B</kbd> | Text, pixelate |
| <kbd>Esc</kbd> or right-click | Cancel | Mouse wheel | Line or text size |
| <kbd>Ctrl</kbd>+<kbd>Z</kbd> | Undo | Arrow keys | Move 1 px, or 10 with <kbd>Shift</kbd> |
| <kbd>Ctrl</kbd>+<kbd>A</kbd> | Select the whole monitor | Drag an edge | Resize |

## Private by design

**There is no networking code in Glint.** It doesn't upload, sign in, check for updates or send statistics. What it writes stays on your PC:

| Where | What |
|---|---|
| `Pictures\Glint` | Your captures |
| `%LOCALAPPDATA%\Glint` | Your settings, and an error log |

An app that watches the keyboard and captures the screen should have to show its work. The part that listens for keys is [one short file](Glint/KeyboardHook.cs): it reacts to <kbd>PrtSc</kbd>, and to <kbd>Delete</kbd> if you turn that on, and passes everything else straight through.

## Questions

<details>
<summary><b>Does it replace the Windows Snipping Tool?</b></summary><br>

It takes over the <kbd>PrtSc</kbd> key while it runs, and nothing else. <kbd>Win</kbd>+<kbd>Shift</kbd>+<kbd>S</kbd> still opens the Snipping Tool, and exiting Glint gives <kbd>PrtSc</kbd> back.
</details>

<details>
<summary><b>I'm coming from Lightshot. What's different?</b></summary><br>

The flow is the same: press the key, drag, draw next to the selection, copy. Glint has no upload button and no public links. It adds pixelation, text recognition, a delay timer and a history, and you can still resize the selection after drawing it.
</details>

<details>
<summary><b>Why is the download about 58 MB?</b></summary><br>

It carries its own copy of .NET, so you don't have to install anything. If you already have the .NET 10 SDK, building from source gives you a much smaller one.
</details>

<details>
<summary><b>Can it record video or take scrolling screenshots?</b></summary><br>

No. It takes still captures of what's on the screen.
</details>

<details>
<summary><b>How do I update or remove it?</b></summary><br>

Both take a minute: see [updating](docs/setup.md#updating) and [removing](docs/setup.md#removing-glint) in the setup guide.
</details>

Something not working? Try [troubleshooting](docs/troubleshooting.md), then [open an issue](https://github.com/everylunchroo/glint/issues/new/choose).

## Build it yourself

You need Windows and the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0).

```powershell
git clone https://github.com/everylunchroo/glint
cd glint
dotnet test .\Glint.Tests
.\install.ps1              # builds, copies to ~\.glint\app, starts with Windows
.\install.ps1 -Uninstall   # stops it and removes the startup entry
```

[CONTRIBUTING.md](CONTRIBUTING.md) has a map of the code and what makes a change easy to accept.

## Help Glint along

- **Star the repo** if Glint earns a place on your PC. It helps other people find it.
- **Hear about new versions:** choose **Watch → Custom → Releases** at the top of this page.
- **Report a bug or suggest something** in [Issues](https://github.com/everylunchroo/glint/issues) or [Discussions](https://github.com/everylunchroo/glint/discussions).

## License

[GPL-3.0](LICENSE). Use it, change it and share it. If you share a changed version, share its source too.
