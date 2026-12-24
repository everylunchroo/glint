# Troubleshooting

- [Copied, but not saved](#copied-but-not-saved)
- [Nothing happens when I press PrtSc](#nothing-happens-when-i-press-prtsc)
- [I can't find the icon](#i-cant-find-the-icon)
- [Windows blocks Glint and there's no "Run anyway"](#windows-blocks-glint-and-theres-no-run-anyway)
- [Copying text finds nothing, or the wrong letters](#copying-text-finds-nothing-or-the-wrong-letters)
- [Part of the capture is black](#part-of-the-capture-is-black)
- [Something else](#something-else)

## Copied, but not saved

Your capture is on the clipboard, so you can still paste it. Windows didn't let Glint write the copy that goes in your Pictures folder.

1. **Restart Glint.** Right-click the tray icon, choose **Exit**, and start Glint again. Take a capture and look in **History…**.
2. **If your Pictures folder is in OneDrive,** check that OneDrive is running and signed in.
3. **Check whether Windows blocked it.** Open **Windows Security › Virus & threat protection › Protection history**. If Glint is listed there as blocked by **Controlled folder access**, choose **Manage ransomware protection › Allow an app through Controlled folder access** and add `Glint.exe`. Only do this if Glint is in that list.

If none of that helps, please [open an issue](https://github.com/everylunchroo/glint/issues/new/choose) with the last lines of `%LOCALAPPDATA%\Glint\glint.log`.

## Nothing happens when I press PrtSc

- **Is Glint running?** Look for its icon next to the clock, or behind the **^** arrow.
- **Is an administrator app in front?** Windows doesn't let normal apps see keys pressed in apps that run as administrator, such as Task Manager. Click the Glint tray icon instead.
- **Does your keyboard need <kbd>Fn</kbd>?** Many laptops share <kbd>PrtSc</kbd> with another key.
- **Is another screenshot or gaming app running?** One that started after Glint can take the key first. Close it, or restart Glint.

## I can't find the icon

Click the **^** arrow on the taskbar. To keep the icon in view, see [Make it stick](setup.md#4-make-it-stick).

Starting Glint a second time does nothing, because only one copy runs at a time.

## Windows blocks Glint and there's no "Run anyway"

That is **Smart App Control**, a Windows 11 feature that blocks apps without a known signature and has no exceptions for single apps. Glint isn't signed yet, so it can't run while Smart App Control is on. We don't recommend turning off a security feature just for Glint.

On a work or school PC, the block may come from your organization instead.

## Copying text finds nothing, or the wrong letters

Select closer around the text, and make sure its language is installed in **Settings › Time & language › Language & region**. Very small, stylized or handwritten text may not be recognized.

## Part of the capture is black

Some apps and streaming services block screenshots of their windows. Glint can't get around that.

## Something else

Glint writes errors to `%LOCALAPPDATA%\Glint\glint.log`. Paste that path into File Explorer's address bar, then [open an issue](https://github.com/everylunchroo/glint/issues/new/choose) with the last few lines. Check them first: they can include folder names such as your user name.
