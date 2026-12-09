using System;
using System.IO;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Whisper.net;

namespace SeebSpeaks;

/// <summary>
/// Local, offline speech-to-text with Whisper (via Whisper.net / whisper.cpp).
/// Models are downloaded once to %LOCALAPPDATA%\SeebSpeaks\models and cached.
/// No API key, no account, nothing leaves the machine.
/// </summary>
public sealed class WhisperTranscriber : IDisposable
{
    private readonly SemaphoreSlim _gate = new(1, 1);
    private WhisperFactory? _factory;
    private string? _loadedModelPath;

    public event EventHandler<string>? Status;

    public static string ModelsDir => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SeebSpeaks", "models");

    public static string ModelPath(string model) => Path.Combine(ModelsDir, $"ggml-{model}.bin");

    public static bool IsModelReady(string model) => File.Exists(ModelPath(model));

    /// <summary>Downloads the ggml model if it isn't already present.</summary>
    public async Task EnsureModelAsync(string model, IProgress<double>? progress = null, CancellationToken ct = default)
    {
        string path = ModelPath(model);
        if (File.Exists(path))
        {
            return;
        }

        Directory.CreateDirectory(ModelsDir);
        string url = $"https://huggingface.co/ggerganov/whisper.cpp/resolve/main/ggml-{model}.bin";
        string temp = path + ".part";

        Status?.Invoke(this, $"Downloading the {model} speech model — this happens once.");

        using var http = new HttpClient { Timeout = TimeSpan.FromMinutes(60) };
        using (var response = await http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, ct))
        {
            response.EnsureSuccessStatusCode();
            long? total = response.Content.Headers.ContentLength;

            await using var source = await response.Content.ReadAsStreamAsync(ct);
            await using var destination = File.Create(temp);

            var buffer = new byte[81920];
            long readTotal = 0;
            int read;
            while ((read = await source.ReadAsync(buffer, ct)) > 0)
            {
                await destination.WriteAsync(buffer.AsMemory(0, read), ct);
                readTotal += read;
                if (total is > 0)
                {
                    progress?.Report((double)readTotal / total.Value);
                }
            }
        }

        File.Move(temp, path, overwrite: true);
        Status?.Invoke(this, "Speech model ready.");
    }

    /// <summary>Transcribes a 16 kHz mono WAV byte buffer to text.</summary>
    public async Task<string> TranscribeAsync(byte[] wav, string language, string model, CancellationToken ct = default)
    {
        if (wav.Length == 0)
        {
            return string.Empty;
        }

        await _gate.WaitAsync(ct);
        try
        {
            string path = ModelPath(model);
            if (_factory is null || _loadedModelPath != path)
            {
                _factory?.Dispose();
                _factory = WhisperFactory.FromPath(path);
                _loadedModelPath = path;
            }

            await using var processor = _factory.CreateBuilder()
                .WithLanguage(string.IsNullOrWhiteSpace(language) ? "auto" : language)
                .Build();

            using var stream = new MemoryStream(wav);
            var builder = new StringBuilder();
            await foreach (var segment in processor.ProcessAsync(stream, ct))
            {
                builder.Append(segment.Text);
            }

            return builder.ToString().Trim();
        }
        finally
        {
            _gate.Release();
        }
    }

    public void Dispose()
    {
        _factory?.Dispose();
        _factory = null;
        _gate.Dispose();
    }
}
