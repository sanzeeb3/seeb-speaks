using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Threading;
using System.Windows.Forms;

namespace SeebSpeaks;

/// <summary>
/// The whole application. Seeb Speaks lives in the system tray with no main
/// window: a global hotkey (Ctrl+Alt+Space) toggles dictation on and off, the
/// built-in Windows recogniser turns speech into text, and that text is typed
/// into whatever window currently has focus.
/// </summary>
public sealed class TrayApplicationContext : ApplicationContext
{
    private const string HotkeyLabel = "Ctrl + Alt + Space";

    private readonly NotifyIcon _tray;
    private readonly HotKeyManager _hotKeys = new();
    private readonly SpeechService _speech = new();
    private readonly ToolStripMenuItem _toggleItem;
    private readonly SynchronizationContext _ui;
    private readonly Icon _iconIdle;
    private readonly Icon _iconActive;

    private bool _listening;

    public TrayApplicationContext()
    {
        _ui = SynchronizationContext.Current ?? new SynchronizationContext();

        _iconIdle = BuildIcon(Color.FromArgb(0x2D, 0x6C, 0xDF));   // blue  = idle
        _iconActive = BuildIcon(Color.FromArgb(0xE5, 0x3E, 0x3E)); // red   = listening

        _toggleItem = new ToolStripMenuItem("Start Listening", null, (_, _) => Toggle());

        var menu = new ContextMenuStrip();
        menu.Items.Add(_toggleItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(new ToolStripMenuItem($"Hotkey: {HotkeyLabel}") { Enabled = false });
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(new ToolStripMenuItem("About Seeb Speaks", null, (_, _) => ShowAbout()));
        menu.Items.Add(new ToolStripMenuItem("Exit", null, (_, _) => ExitApp()));

        _tray = new NotifyIcon
        {
            Icon = _iconIdle,
            Text = "Seeb Speaks — idle",
            Visible = true,
            ContextMenuStrip = menu,
        };
        _tray.DoubleClick += (_, _) => Toggle();

        _speech.TextRecognized += (_, text) => TextInjector.TypeText(text);
        _speech.Error += (_, message) => _ui.Post(_ => Notify("Speech error", message), null);

        if (!_hotKeys.Register(HotKeyManager.MOD_CONTROL | HotKeyManager.MOD_ALT, Keys.Space))
        {
            Notify("Hotkey unavailable",
                $"Could not register {HotkeyLabel}. Another app may be using it. "
                + "You can still start dictation from the tray menu.");
        }

        _hotKeys.HotKeyPressed += (_, _) => Toggle();

        if (!_speech.IsAvailable())
        {
            Notify("Speech recogniser missing",
                "No Windows speech recogniser was found. Add an English speech "
                + "language in Windows Settings > Time & Language > Speech.");
        }

        Notify("Seeb Speaks is running",
            $"Press {HotkeyLabel} to start and stop dictation. Then just speak — it types where your cursor is.");
    }

    private void Toggle()
    {
        if (_listening)
        {
            StopListening();
        }
        else
        {
            StartListening();
        }
    }

    private void StartListening()
    {
        if (_speech.Start())
        {
            _listening = true;
            UpdateState();
        }
    }

    private void StopListening()
    {
        _speech.Stop();
        _listening = false;
        UpdateState();
    }

    private void UpdateState()
    {
        _ui.Post(_ =>
        {
            _toggleItem.Text = _listening ? "Stop Listening" : "Start Listening";
            _tray.Icon = _listening ? _iconActive : _iconIdle;
            _tray.Text = _listening ? "Seeb Speaks — listening" : "Seeb Speaks — idle";
        }, null);
    }

    private void Notify(string title, string message)
    {
        _tray.BalloonTipTitle = title;
        _tray.BalloonTipText = message;
        _tray.ShowBalloonTip(4000);
    }

    private static void ShowAbout()
    {
        MessageBox.Show(
            "Seeb Speaks 1.0.0\n\n"
            + "Speak and it types — anywhere.\n"
            + $"Press {HotkeyLabel} to toggle dictation.\n\n"
            + "https://github.com/sanzeeb3/seeb-speaks",
            "About Seeb Speaks",
            MessageBoxButtons.OK,
            MessageBoxIcon.Information);
    }

    private void ExitApp()
    {
        _tray.Visible = false;
        _speech.Dispose();
        _hotKeys.Dispose();
        _tray.Dispose();
        ExitThread();
    }

    /// <summary>
    /// Draws the tray icon at runtime (a small microphone on a coloured disc)
    /// so the project ships no binary image assets.
    /// </summary>
    private static Icon BuildIcon(Color disc)
    {
        using var bmp = new Bitmap(32, 32);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);

            using var discBrush = new SolidBrush(disc);
            g.FillEllipse(discBrush, 1, 1, 30, 30);

            using var white = new SolidBrush(Color.White);
            using var pen = new Pen(Color.White, 2f);

            // Microphone capsule.
            g.FillEllipse(white, 13, 7, 6, 7);
            g.FillRectangle(white, 13, 10, 6, 5);

            // Cradle and stand.
            g.DrawArc(pen, 10f, 9f, 12f, 12f, 25f, 130f);
            g.DrawLine(pen, 16f, 21f, 16f, 24f);
            g.DrawLine(pen, 13f, 24f, 19f, 24f);
        }

        return Icon.FromHandle(bmp.GetHicon());
    }
}
