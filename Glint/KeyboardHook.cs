using System.ComponentModel;
using System.Runtime.InteropServices;

namespace Glint;

// Low-level hook instead of RegisterHotKey: it sees PrtSc before Windows' Snipping Tool binding or another app's hotkey,
// and swallowing it there is what stops the two from fighting over the key.
// It runs on its own thread: Windows silently drops a hook whose thread stalls past LowLevelHooksTimeout,
// and the UI thread stalls while encoding big captures.
sealed class KeyboardHook : IDisposable
{
    readonly Native.LowLevelKeyboardProc proc;
    readonly Thread thread;
    IntPtr handle;
    uint threadId;
    const long StaleHoldMs = 1500; // longer than the slowest Windows key-repeat delay (1 s)
    int heldKey;
    long lastPress;

    public volatile bool CaptureOnDelete; // set on the UI thread, read on the hook thread

    public event Action<Keys>? PrintScreen; // raised on the hook thread

    public KeyboardHook()
    {
        proc = OnKey;
        Exception? error = null;
        using var ready = new ManualResetEventSlim();
        thread = new Thread(() =>
        {
            threadId = Native.GetCurrentThreadId();
            handle = Native.SetWindowsHookEx(Native.WH_KEYBOARD_LL, proc, Native.GetModuleHandle(null), 0);
            if (handle == IntPtr.Zero)
                error = new Win32Exception(Marshal.GetLastWin32Error(), "Could not install the PrtSc keyboard hook.");
            ready.Set();
            if (error is not null) return;
            Native.PumpMessages();
            Native.UnhookWindowsHookEx(handle);
        })
        {
            IsBackground = true,
            Name = "Glint keyboard hook",
        };
        thread.Start();
        ready.Wait();
        if (error is not null) throw error;
    }

    IntPtr OnKey(int code, IntPtr wParam, IntPtr lParam)
    {
        if (code < 0) return Native.CallNextHookEx(handle, code, wParam, lParam);
        int vk = Marshal.ReadInt32(lParam);
        bool down = (int)wParam is Native.WM_KEYDOWN or Native.WM_SYSKEYDOWN;

        // Swallow the release of a key whose press we swallowed, even if Glint's overlay is in front by now.
        if (!down && vk == heldKey) { heldKey = 0; return 1; }
        if (!IsCaptureKey(vk)) return Native.CallNextHookEx(handle, code, wParam, lParam);

        if (down)
        {
            long now = Environment.TickCount64;
            // Auto-repeat keeps re-sending the press; a hold that went quiet means its release was lost (it happens), so start fresh.
            bool repeat = heldKey == vk && now - lastPress < StaleHoldMs;
            heldKey = vk;
            lastPress = now;
            if (!repeat) PrintScreen?.Invoke(Modifiers());
            return 1;
        }
        // Some keyboards only report PrtSc on release.
        if (vk == Native.VK_SNAPSHOT) { PrintScreen?.Invoke(Modifiers()); return 1; }
        return Native.CallNextHookEx(handle, code, wParam, lParam);
    }

    bool IsCaptureKey(int vk)
    {
        if (vk is not (Native.VK_SNAPSHOT or Native.VK_DELETE)) return false;
        bool altOrWin = Native.IsDown(Native.VK_MENU) || Native.IsDown(Native.VK_LWIN) || Native.IsDown(Native.VK_RWIN);
        return IsCaptureKey(vk, CaptureOnDelete, Modifiers(), altOrWin, Native.ForegroundIsOurs());
    }

    // PrtSc (any modifier but Alt/Win, which keep their Windows meaning), or plain Delete when that setting is on.
    // Delete is left alone with modifiers and inside Glint's own windows, so Shift+Del and the text tool still work.
    public static bool IsCaptureKey(int vk, bool captureOnDelete, Keys mods, bool altOrWin, bool glintInFront)
    {
        if (altOrWin) return false;
        if (vk == Native.VK_SNAPSHOT) return true;
        return vk == Native.VK_DELETE && captureOnDelete && mods == Keys.None && !glintInFront;
    }

    static Keys Modifiers() =>
        (Native.IsDown(Native.VK_SHIFT) ? Keys.Shift : Keys.None) |
        (Native.IsDown(Native.VK_CONTROL) ? Keys.Control : Keys.None);

    public void Dispose()
    {
        Native.PostThreadMessage(threadId, Native.WM_QUIT, IntPtr.Zero, IntPtr.Zero);
        thread.Join(TimeSpan.FromSeconds(1));
    }
}
