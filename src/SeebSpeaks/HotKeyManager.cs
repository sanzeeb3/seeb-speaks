using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace SeebSpeaks;

/// <summary>
/// Registers a system-wide hotkey so dictation can be toggled from any
/// application. Uses the Win32 RegisterHotKey API and a hidden message-only
/// window to receive WM_HOTKEY notifications.
/// </summary>
public sealed class HotKeyManager : IDisposable
{
    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    private const int WM_HOTKEY = 0x0312;

    public const uint MOD_ALT = 0x0001;
    public const uint MOD_CONTROL = 0x0002;
    public const uint MOD_SHIFT = 0x0004;
    public const uint MOD_WIN = 0x0008;
    private const uint MOD_NOREPEAT = 0x4000;

    private readonly MessageWindow _window = new();
    private int _id;
    private bool _registered;

    public event EventHandler? HotKeyPressed;

    public HotKeyManager()
    {
        _window.HotKeyPressed += (_, _) => HotKeyPressed?.Invoke(this, EventArgs.Empty);
    }

    public bool Register(uint modifiers, Keys key)
    {
        _id++;
        _registered = RegisterHotKey(_window.Handle, _id, modifiers | MOD_NOREPEAT, (uint)key);
        return _registered;
    }

    public void Dispose()
    {
        if (_registered)
        {
            UnregisterHotKey(_window.Handle, _id);
            _registered = false;
        }
        _window.Dispose();
    }

    /// <summary>Hidden window that only exists to receive WM_HOTKEY messages.</summary>
    private sealed class MessageWindow : NativeWindow, IDisposable
    {
        public event EventHandler? HotKeyPressed;

        public MessageWindow()
        {
            CreateHandle(new CreateParams());
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_HOTKEY)
            {
                HotKeyPressed?.Invoke(this, EventArgs.Empty);
            }

            base.WndProc(ref m);
        }

        public void Dispose() => DestroyHandle();
    }
}
