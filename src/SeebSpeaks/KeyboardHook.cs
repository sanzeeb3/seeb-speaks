using System;
using System.Runtime.InteropServices;

namespace SeebSpeaks;

/// <summary>
/// A global low-level keyboard hook that provides push-to-talk: it raises
/// <see cref="PushToTalkDown"/> when the configured key is pressed and
/// <see cref="PushToTalkUp"/> when it is released, swallowing those key events
/// so the key never leaks into the focused application while held.
///
/// It can also capture the next key press (used by Settings to rebind the key).
///
/// The hook callback runs on the thread that installed it, which must be
/// pumping a Windows message loop — here that is the WinForms UI thread.
/// Keep callback work tiny; heavy work (transcription) is offloaded elsewhere.
/// </summary>
public sealed class KeyboardHook : IDisposable
{
    private const int WH_KEYBOARD_LL = 13;
    private const int WM_KEYDOWN = 0x0100;
    private const int WM_KEYUP = 0x0101;
    private const int WM_SYSKEYDOWN = 0x0104;
    private const int WM_SYSKEYUP = 0x0105;

    private delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr SetWindowsHookEx(int idHook, LowLevelKeyboardProc lpfn, IntPtr hMod, uint dwThreadId);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnhookWindowsHookEx(IntPtr hhk);

    [DllImport("user32.dll")]
    private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr GetModuleHandle(string? lpModuleName);

    [StructLayout(LayoutKind.Sequential)]
    private struct KBDLLHOOKSTRUCT
    {
        public uint vkCode;
        public uint scanCode;
        public uint flags;
        public uint time;
        public IntPtr dwExtraInfo;
    }

    // Keep a reference so the delegate is not garbage collected while hooked.
    private readonly LowLevelKeyboardProc _proc;
    private IntPtr _hook = IntPtr.Zero;

    private int _targetVk;
    private bool _held;
    private Action<int>? _captureCallback;

    public event EventHandler? PushToTalkDown;
    public event EventHandler? PushToTalkUp;

    public KeyboardHook(int targetVk)
    {
        _targetVk = targetVk;
        _proc = HookCallback;
    }

    public void Install()
    {
        if (_hook == IntPtr.Zero)
        {
            _hook = SetWindowsHookEx(WH_KEYBOARD_LL, _proc, GetModuleHandle(null), 0);
        }
    }

    public void SetTarget(int vk)
    {
        _targetVk = vk;
        _held = false;
    }

    /// <summary>Capture the next key press once, then invoke <paramref name="callback"/> with its vk code.</summary>
    public void BeginCapture(Action<int> callback) => _captureCallback = callback;

    public void CancelCapture() => _captureCallback = null;

    private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0)
        {
            int msg = wParam.ToInt32();
            int vk = (int)Marshal.PtrToStructure<KBDLLHOOKSTRUCT>(lParam).vkCode;
            bool isDown = msg == WM_KEYDOWN || msg == WM_SYSKEYDOWN;
            bool isUp = msg == WM_KEYUP || msg == WM_SYSKEYUP;

            // Rebind capture takes priority over push-to-talk.
            if (_captureCallback is not null && isDown)
            {
                var callback = _captureCallback;
                _captureCallback = null;
                callback(vk);
                return 1; // swallow the captured key
            }

            if (vk == _targetVk)
            {
                if (isDown)
                {
                    if (!_held)
                    {
                        _held = true;
                        PushToTalkDown?.Invoke(this, EventArgs.Empty);
                    }

                    return 1; // swallow while held
                }

                if (isUp)
                {
                    if (_held)
                    {
                        _held = false;
                        PushToTalkUp?.Invoke(this, EventArgs.Empty);
                    }

                    return 1;
                }
            }
        }

        return CallNextHookEx(_hook, nCode, wParam, lParam);
    }

    public void Dispose()
    {
        if (_hook != IntPtr.Zero)
        {
            UnhookWindowsHookEx(_hook);
            _hook = IntPtr.Zero;
        }
    }
}
