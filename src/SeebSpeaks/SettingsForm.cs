using System;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace SeebSpeaks;

/// <summary>The Settings window: rebind the push-to-talk key and tune behaviour.</summary>
public sealed class SettingsForm : Form
{
    private readonly Settings _settings;
    private readonly KeyboardHook _hook;
    private readonly WhisperTranscriber _whisper;

    private int _pendingVk;

    private readonly Label _keyValue = new();
    private readonly Button _rebindButton = new();
    private readonly Label _keyCaveat = new();
    private readonly ComboBox _language = new();
    private readonly ComboBox _model = new();
    private readonly Label _modelStatus = new();
    private readonly Button _downloadButton = new();
    private readonly CheckBox _launchAtLogin = new();
    private readonly CheckBox _trailingSpace = new();
    private readonly CheckBox _notifications = new();

    private static readonly string[] LanguageCodes = { "auto", "en", "ne" };
    private static readonly string[] ModelKeys = { "base", "small", "medium" };

    public SettingsForm(Settings settings, KeyboardHook hook, WhisperTranscriber whisper)
    {
        _settings = settings;
        _hook = hook;
        _whisper = whisper;
        _pendingVk = settings.HotkeyVk;

        Text = "Seeb Speaks — Settings";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterScreen;
        MaximizeBox = false;
        MinimizeBox = false;
        ClientSize = new Size(440, 430);
        Font = new Font("Segoe UI", 9f);

        BuildLayout();
        LoadFromSettings();
    }

    private void BuildLayout()
    {
        int x = 20;
        int y = 18;

        // --- Push-to-talk key ---
        AddHeader("Push-to-talk key", ref y);

        var keyLabel = new Label { Text = "Hold to speak:", Left = x, Top = y + 4, Width = 110, AutoSize = true };
        _keyValue.Left = x + 120;
        _keyValue.Top = y;
        _keyValue.Width = 150;
        _keyValue.Height = 26;
        _keyValue.TextAlign = ContentAlignment.MiddleLeft;
        _keyValue.BorderStyle = BorderStyle.FixedSingle;
        _keyValue.Padding = new Padding(6, 0, 0, 0);

        _rebindButton.Text = "Change…";
        _rebindButton.Left = x + 280;
        _rebindButton.Top = y - 1;
        _rebindButton.Width = 120;
        _rebindButton.Click += OnRebindClick;

        Controls.Add(keyLabel);
        Controls.Add(_keyValue);
        Controls.Add(_rebindButton);
        y += 34;

        _keyCaveat.Left = x;
        _keyCaveat.Top = y;
        _keyCaveat.Width = 400;
        _keyCaveat.Height = 32;
        _keyCaveat.ForeColor = Color.DimGray;
        _keyCaveat.Text = "Tip: pick a key you don't type with (Right Ctrl is ideal). "
                        + "Using Space or a letter will block that key while Seeb Speaks runs.";
        Controls.Add(_keyCaveat);
        y += 42;

        // --- Speech ---
        AddHeader("Speech", ref y);

        var langLabel = new Label { Text = "Language:", Left = x, Top = y + 4, Width = 110, AutoSize = true };
        _language.Left = x + 120;
        _language.Top = y;
        _language.Width = 200;
        _language.DropDownStyle = ComboBoxStyle.DropDownList;
        _language.Items.AddRange(new object[] { "Auto-detect (Nepali + English)", "English", "Nepali (नेपाली)" });
        Controls.Add(langLabel);
        Controls.Add(_language);
        y += 36;

        var modelLabel = new Label { Text = "Model:", Left = x, Top = y + 4, Width = 110, AutoSize = true };
        _model.Left = x + 120;
        _model.Top = y;
        _model.Width = 200;
        _model.DropDownStyle = ComboBoxStyle.DropDownList;
        _model.Items.AddRange(new object[]
        {
            "Base — fastest, weak Nepali (~142 MB)",
            "Small — recommended (~466 MB)",
            "Medium — best Nepali, slow (~1.5 GB)",
        });
        _model.SelectedIndexChanged += (_, _) => UpdateModelStatus();
        Controls.Add(modelLabel);
        Controls.Add(_model);
        y += 36;

        _modelStatus.Left = x + 120;
        _modelStatus.Top = y;
        _modelStatus.Width = 300;
        _modelStatus.ForeColor = Color.DimGray;
        Controls.Add(_modelStatus);

        _downloadButton.Text = "Download now";
        _downloadButton.Left = x + 120;
        _downloadButton.Top = y + 20;
        _downloadButton.Width = 140;
        _downloadButton.Click += OnDownloadClick;
        Controls.Add(_downloadButton);
        y += 56;

        // --- Behaviour ---
        AddHeader("Behaviour", ref y);

        _trailingSpace.Text = "Add a space after each dictation";
        _trailingSpace.Left = x;
        _trailingSpace.Top = y;
        _trailingSpace.Width = 400;
        Controls.Add(_trailingSpace);
        y += 28;

        _launchAtLogin.Text = "Start Seeb Speaks when I sign in to Windows";
        _launchAtLogin.Left = x;
        _launchAtLogin.Top = y;
        _launchAtLogin.Width = 400;
        Controls.Add(_launchAtLogin);
        y += 28;

        _notifications.Text = "Show tray notifications";
        _notifications.Left = x;
        _notifications.Top = y;
        _notifications.Width = 400;
        Controls.Add(_notifications);
        y += 40;

        // --- Buttons ---
        var save = new Button { Text = "Save", Left = x + 200, Top = y, Width = 100, DialogResult = DialogResult.OK };
        save.Click += OnSaveClick;
        var cancel = new Button { Text = "Cancel", Left = x + 308, Top = y, Width = 92, DialogResult = DialogResult.Cancel };
        cancel.Click += (_, _) => { _hook.CancelCapture(); Close(); };

        Controls.Add(save);
        Controls.Add(cancel);
        AcceptButton = save;
        CancelButton = cancel;
    }

    private void AddHeader(string text, ref int y)
    {
        var header = new Label
        {
            Text = text,
            Left = 16,
            Top = y,
            Width = 408,
            Height = 22,
            Font = new Font("Segoe UI Semibold", 9.5f, FontStyle.Bold),
            ForeColor = Color.FromArgb(0x2D, 0x6C, 0xDF),
        };
        Controls.Add(header);
        y += 26;
    }

    private void LoadFromSettings()
    {
        _keyValue.Text = KeyNames.Describe(_settings.HotkeyVk);
        _language.SelectedIndex = Math.Max(0, Array.IndexOf(LanguageCodes, _settings.Language));
        _model.SelectedIndex = Math.Max(0, Array.IndexOf(ModelKeys, _settings.Model));
        _trailingSpace.Checked = _settings.AddTrailingSpace;
        _launchAtLogin.Checked = _settings.LaunchAtLogin;
        _notifications.Checked = _settings.ShowNotifications;
        UpdateModelStatus();
    }

    private string SelectedModel() => ModelKeys[Math.Max(0, _model.SelectedIndex)];

    private void UpdateModelStatus()
    {
        bool ready = WhisperTranscriber.IsModelReady(SelectedModel());
        _modelStatus.Text = ready ? "✓ Downloaded" : "Not downloaded yet";
        _modelStatus.ForeColor = ready ? Color.ForestGreen : Color.DimGray;
        _downloadButton.Enabled = !ready;
    }

    private void OnRebindClick(object? sender, EventArgs e)
    {
        _keyValue.Text = "Press any key…";
        _rebindButton.Enabled = false;
        _hook.BeginCapture(vk =>
        {
            void Apply()
            {
                _pendingVk = vk;
                _keyValue.Text = KeyNames.Describe(vk);
                _rebindButton.Enabled = true;
            }

            if (InvokeRequired)
            {
                BeginInvoke((Action)Apply);
            }
            else
            {
                Apply();
            }
        });
    }

    private async void OnDownloadClick(object? sender, EventArgs e)
    {
        string model = SelectedModel();
        _downloadButton.Enabled = false;
        var progress = new Progress<double>(p => _modelStatus.Text = $"Downloading… {p:P0}");
        try
        {
            await _whisper.EnsureModelAsync(model, progress);
        }
        catch (Exception ex)
        {
            _modelStatus.Text = "Download failed: " + ex.Message;
            _modelStatus.ForeColor = Color.Firebrick;
        }
        finally
        {
            UpdateModelStatus();
        }
    }

    private void OnSaveClick(object? sender, EventArgs e)
    {
        _hook.CancelCapture();
        _settings.HotkeyVk = _pendingVk;
        _settings.HotkeyDisplay = KeyNames.Describe(_pendingVk);
        _settings.Language = LanguageCodes[Math.Max(0, _language.SelectedIndex)];
        _settings.Model = SelectedModel();
        _settings.AddTrailingSpace = _trailingSpace.Checked;
        _settings.LaunchAtLogin = _launchAtLogin.Checked;
        _settings.ShowNotifications = _notifications.Checked;
    }
}
