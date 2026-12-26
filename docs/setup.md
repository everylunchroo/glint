# Setting up Glint

About two minutes, start to finish. You don't need administrator rights.

[1. Download](#1-download-it) · [2. The Windows warning](#2-get-past-the-windows-warning) · [3. First capture](#3-take-your-first-capture) · [4. Make it stick](#4-make-it-stick) · [Updating](#updating) · [Removing](#removing-glint)

## 1. Download it

1. Download **[Glint.exe](https://github.com/everylunchroo/glint/releases/latest/download/Glint.exe)** from the latest release.
2. If your browser says the file isn't commonly downloaded, choose **Keep**.
3. Move it out of Downloads to a folder where it can stay. A good place is an `Apps` folder in your user folder: paste `%USERPROFILE%` into File Explorer's address bar, press <kbd>Enter</kbd>, and create it there.

Avoid Documents and the Desktop. OneDrive often syncs them, and Windows can restrict what apps do there.

Glint is that one file. There is no installer.

## 2. Get past the Windows warning

Double-click `Glint.exe`. Windows will probably show a blue **Windows protected your PC** window. It appears for apps that are new and not code signed, and Glint is both.

1. Click **More info**.
2. Click **Run anyway**.

<details>
<summary><b>Check the file before you run it</b> (optional, recommended)</summary><br>

Each release lists a SHA-256 checksum in `SHA256SUMS.txt`. In PowerShell, from the folder with your download:

```powershell
Get-FileHash .\Glint.exe
```

The long code should match the one in the release.

With the [GitHub CLI](https://cli.github.com), you can also confirm that GitHub built the file from this repository's public code:

```powershell
gh attestation verify .\Glint.exe --repo everylunchroo/glint
```

</details>

If there is no **Run anyway** button, see [Smart App Control](troubleshooting.md#windows-blocks-glint-and-theres-no-run-anyway).

## 3. Take your first capture

A message near the clock says **Glint is running**. Now:

1. Press <kbd>PrtSc</kbd>. The screen freezes and dims.
2. Drag over the part you want. Drag the edges to adjust it.
3. Draw on it if you like, using the toolbar under the selection.
4. Press <kbd>Enter</kbd> to copy, then paste with <kbd>Ctrl</kbd>+<kbd>V</kbd>.

![Glint in use, from pressing PrtSc to copying a marked-up capture](../assets/demo.gif)

The capture is also saved in `Pictures\Glint`. All the keys are in the [shortcut list](../README.md#shortcuts).

## 4. Make it stick

**Start with Windows.** Right-click the Glint icon next to the clock and tick **Start with Windows**.

**Keep the icon in view.** Windows 11 hides new icons behind the **^** arrow. Open **Settings › Personalization › Taskbar › Other system tray icons** and turn Glint on. On Windows 10, drag the icon out of the **^** menu onto the taskbar.

**Capture with Delete, too.** If <kbd>PrtSc</kbd> is awkward on your keyboard, tick **Delete key also captures** in the same menu. <kbd>Delete</kbd> then no longer deletes in other apps, but <kbd>Shift</kbd>+<kbd>Delete</kbd> and other combinations still work.

**Read text in other languages.** <kbd>Ctrl</kbd>+<kbd>T</kbd> uses the languages installed in Windows. Add more in **Settings › Time & language › Language & region**.

**Check that captures are saved.** Choose **History…** in the tray menu to see them. If Glint ever says **Copied, but not saved**, follow [these steps](troubleshooting.md#copied-but-not-saved).

## Updating

Glint never goes online, so it can't update itself.

1. Choose **Watch › Custom › Releases** on the [project page](https://github.com/everylunchroo/glint) to hear about new versions.
2. Right-click the tray icon and choose **Exit**.
3. Replace `Glint.exe` with the new download and start it.

Your settings and captures stay where they are.

If you installed it with Scoop, choose **Exit** in the tray menu, then run `scoop update` and `scoop update glint`.

If you installed it with Chocolatey, choose **Exit** in the tray menu, then run `choco upgrade glint` in a terminal opened as administrator.

## Removing Glint

1. Right-click the tray icon, untick **Start with Windows**, then choose **Exit**.
2. Delete `Glint.exe`.
3. To remove every trace, also delete these folders:
   - `%LOCALAPPDATA%\Glint` (settings and error log)
   - `%TEMP%\.net\Glint` (files .NET unpacks to run)
   - `Pictures\Glint`, but **only if you don't want your captures any more**

If you installed it with Scoop, run `scoop uninstall glint` for step 2.

If you installed it with Chocolatey, run `choco uninstall glint` for step 2, in a terminal opened as administrator.

If you installed it with `install.ps1`, run `.\install.ps1 -Uninstall` first and delete `%USERPROFILE%\.glint` as well.
