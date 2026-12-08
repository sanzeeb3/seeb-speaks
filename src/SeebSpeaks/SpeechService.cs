using System;
using System.Globalization;
using System.Speech.Recognition;

namespace SeebSpeaks;

/// <summary>
/// Wraps the built-in Windows (SAPI) dictation recogniser. This runs fully
/// offline with no API keys, which is why Seeb Speaks 1.0 works out of the box.
/// Accuracy is modest compared with cloud models — swapping in Whisper or Azure
/// Speech is the planned next step (see the project README roadmap).
/// </summary>
public sealed class SpeechService : IDisposable
{
    private SpeechRecognitionEngine? _engine;

    /// <summary>Raised when a phrase has been recognised (already space-padded).</summary>
    public event EventHandler<string>? TextRecognized;

    /// <summary>Raised when the recogniser cannot start or fails.</summary>
    public event EventHandler<string>? Error;

    public bool IsAvailable()
    {
        try
        {
            return SpeechRecognitionEngine.InstalledRecognizers().Count > 0;
        }
        catch
        {
            return false;
        }
    }

    public bool Start()
    {
        try
        {
            if (_engine is null)
            {
                _engine = CreateEngine();
                _engine.LoadGrammar(new DictationGrammar());
                _engine.SetInputToDefaultAudioDevice();
                _engine.SpeechRecognized += OnSpeechRecognized;
            }

            _engine.RecognizeAsync(RecognizeMode.Multiple);
            return true;
        }
        catch (Exception ex)
        {
            Error?.Invoke(this, DescribeError(ex));
            return false;
        }
    }

    public void Stop()
    {
        try
        {
            _engine?.RecognizeAsyncStop();
        }
        catch
        {
            // Ignore — stopping an already-stopped engine is harmless.
        }
    }

    private static SpeechRecognitionEngine CreateEngine()
    {
        // Prefer a US-English recogniser, but fall back to whatever the system
        // has installed so non-US Windows installs still work.
        try
        {
            return new SpeechRecognitionEngine(new CultureInfo("en-US"));
        }
        catch (ArgumentException)
        {
            return new SpeechRecognitionEngine();
        }
    }

    private void OnSpeechRecognized(object? sender, SpeechRecognizedEventArgs e)
    {
        if (e.Result is null || string.IsNullOrWhiteSpace(e.Result.Text))
        {
            return;
        }

        // Append a trailing space so consecutive phrases don't run together.
        TextRecognized?.Invoke(this, e.Result.Text + " ");
    }

    private static string DescribeError(Exception ex)
    {
        if (ex is InvalidOperationException or ArgumentException)
        {
            return "No Windows speech recogniser is available. Install an English "
                 + "speech recognition language in Windows Settings > Time & Language "
                 + "> Speech, then try again.\n\n(" + ex.Message + ")";
        }

        return ex.Message;
    }

    public void Dispose()
    {
        Stop();

        if (_engine is not null)
        {
            _engine.SpeechRecognized -= OnSpeechRecognized;
            _engine.Dispose();
            _engine = null;
        }
    }
}
