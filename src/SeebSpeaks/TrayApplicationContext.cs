using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace SeebSpeaks;

/// <summary>
/// The whole application. Seeb Speaks lives in the system tray with no main
/// window. Hold the push-to-talk key (default Right Ctrl) to record, release to
/// transcribe with local Whisper, and the recognised text — English or Nepali —
/// is typed into whatever window has focus.
/// </summary>
public sealed class TrayApplicationContext : ApplicationContext
{
    private enum State { Idle, Recording, Transcribing }

    private readonly Settings _settings;
    private readonly NotifyIcon _tray;
    private readonly SynchronizationContext _ui;
    private readonly KeyboardHook _hook;
    private readonly AudioRecorder _recorder = new();
    private readonly WhisperTranscriber _whisper = new();

    private readonly ToolStripMenuItem _hintItem;
    private readonly Icon _iconIdle;
    private readonly Icon _iconRecording;
    private readonly Icon _iconBusy;

    private SettingsForm? _settingsForm;
    private bool _busy;

    public TrayApplicationContext()
    {
        _settings = Settings.Load();
        _ui = SynchronizationContext.Current ?? new SynchronizationContext();

        _iconIdle = BuildIcon(Color.FromArgb(0x2D, 0x6C, 0xDF));      // blue  = idle
        _iconRecording = BuildIcon(Color.FromArgb(0xE5, 0x3E, 0x3E)); // red   = recording
        _iconBusy = BuildIcon(Color.FromArgb(0xF5, 0xA6, 0x23));      // amber = transcribing

        _hintItem = new ToolStripMenuItem(HintText()) { Enabled = false };

        var menu = new ContextMenuStrip();
        menu.Items.Add(_hintItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(new ToolStripMenuItem("Settings…", null, (_, _) => OpenSettings()));
        menu.Items.Add(new ToolStripMenuItem("About Seeb Speaks", null, (_, _) => ShowAbout()));
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(new ToolStripMenuItem("Exit", null, (_, _) => ExitApp()));

        _tray = new NotifyIcon
        {
            Icon = _iconIdle,
            Text = "Seeb Speaks — idle",
            Visible = true,
            ContextMenuStrip = menu,
        };
        _tray.DoubleClick += (_, _) => OpenSettings();

        _whisper.Status += (_, message) => _ui.Post(_ => Notify("Seeb Speaks", message), null);

        _hook = new KeyboardHook(_settings.HotkeyVk);
        _hook.PushToTalkDown += OnPushToTalkDown;
        _hook.PushToTalkUp += OnPushToTalkUp;
        _hook.Install();

        LaunchManager.Apply(_settings.LaunchAtLogin);

        Notify("Seeb Speaks is running",
            $"Hold {_settings.HotkeyDisplay} and speak — release to type it wherever your cursor is.");

        // Fetch the speech model in the background so the first dictation is instant.
        _ = EnsureModelReadyAsync();
    }

    private string HintText() => $"Hold  {_settings.HotkeyDisplay}  to speak";

    private async Task EnsureModelReadyAsync()
    {
        try
        {
            await _whisper.EnsureModelAsync(_settings.Model);
        }
        catch (Exception ex)
        {
            _ui.Post(_ => Notify("Model download failed",
                ex.Message + "  You can retry from Settings."), null);
        }
    }

    private void OnPushToTalkDown(object? sender, EventArgs e)
    {
        if (_busy)
        {
            return; // still transcribing the previous clip
        }

        if (!WhisperTranscriber.IsModelReady(_settings.Model))
        {
            Notify("Still getting ready",
                "The speech model is still downloading. Try again in a moment, or check Settings.");
            return;
        }

        _recorder.Start();
        SetState(State.Recording);
    }

    private async void OnPushToTalkUp(object? sender, EventArgs e)
    {
        if (!_recorder.IsRecording)
        {
            return;
        }

        _busy = true;
        byte[] wav = await _recorder.StopAsync();
        SetState(State.Transcribing);

        try
        {
            string text = await Task.Run(() =>
                _whisper.TranscribeAsync(wav, _settings.Language, _settings.Model));

            if (!string.IsNullOrWhiteSpace(text))
            {
                TextInjector.TypeText(_settings.AddTrailingSpace ? text + " " : text);
            }
        }
        catch (Exception ex)
        {
            Notify("Transcription failed", ex.Message);
        }
        finally
        {
            _busy = false;
            SetState(State.Idle);
        }
    }

    private void SetState(State state)
    {
        _ui.Post(_ =>
        {
            switch (state)
            {
                case State.Recording:
                    _tray.Icon = _iconRecording;
                    _tray.Text = "Seeb Speaks — listening";
                    break;
                case State.Transcribing:
                    _tray.Icon = _iconBusy;
                    _tray.Text = "Seeb Speaks — transcribing";
                    break;
                default:
                    _tray.Icon = _iconIdle;
                    _tray.Text = "Seeb Speaks — idle";
                    break;
            }
        }, null);
    }

    private void OpenSettings()
    {
        if (_settingsForm is { IsDisposed: false })
        {
            _settingsForm.Activate();
            return;
        }

        _settingsForm = new SettingsForm(_settings, _hook, _whisper);
        if (_settingsForm.ShowDialog() == DialogResult.OK)
        {
            _settings.Save();
            _hook.SetTarget(_settings.HotkeyVk);
            _hintItem.Text = HintText();
            LaunchManager.Apply(_settings.LaunchAtLogin);
            _ = EnsureModelReadyAsync();
            Notify("Settings saved", $"Hold {_settings.HotkeyDisplay} to speak.");
        }

        _settingsForm.Dispose();
        _settingsForm = null;
    }

    private void Notify(string title, string message)
    {
        if (!_settings.ShowNotifications)
        {
            return;
        }

        _tray.BalloonTipTitle = title;
        _tray.BalloonTipText = message;
        _tray.ShowBalloonTip(4000);
    }

    private void ShowAbout()
    {
        MessageBox.Show(
            "Seeb Speaks 1.1.0\n\n"
            + "Speak and it types — anywhere. English and Nepali.\n"
            + $"Hold {_settings.HotkeyDisplay} to dictate.\n\n"
            + "Speech is transcribed locally with Whisper. Nothing leaves your PC.\n\n"
            + "https://github.com/sanzeeb3/seeb-speaks",
            "About Seeb Speaks",
            MessageBoxButtons.OK,
            MessageBoxIcon.Information);
    }

    private void ExitApp()
    {
        _tray.Visible = false;
        _hook.Dispose();
        _recorder.Dispose();
        _whisper.Dispose();
        _tray.Dispose();
        ExitThread();
    }

    /// <summary>Draws the tray icon at runtime so no binary image assets ship.</summary>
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

            g.FillEllipse(white, 13, 7, 6, 7);
            g.FillRectangle(white, 13, 10, 6, 5);
            g.DrawArc(pen, 10f, 9f, 12f, 12f, 25f, 130f);
            g.DrawLine(pen, 16f, 21f, 16f, 24f);
            g.DrawLine(pen, 13f, 24f, 19f, 24f);
        }

        return Icon.FromHandle(bmp.GetHicon());
    }
}
