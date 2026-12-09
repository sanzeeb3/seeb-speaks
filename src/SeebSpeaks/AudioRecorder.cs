using System;
using System.IO;
using System.Threading.Tasks;
using NAudio.Utils;
using NAudio.Wave;

namespace SeebSpeaks;

/// <summary>
/// Captures microphone audio into an in-memory 16 kHz mono 16-bit WAV, which is
/// exactly the format Whisper expects. Call <see cref="Start"/> on push-to-talk
/// down and <see cref="StopAsync"/> on release to get the recorded WAV bytes.
/// </summary>
public sealed class AudioRecorder : IDisposable
{
    private WaveInEvent? _waveIn;
    private MemoryStream? _buffer;
    private WaveFileWriter? _writer;
    private TaskCompletionSource<byte[]>? _completion;

    public bool IsRecording { get; private set; }

    public void Start()
    {
        if (IsRecording)
        {
            return;
        }

        _buffer = new MemoryStream();
        _waveIn = new WaveInEvent
        {
            WaveFormat = new WaveFormat(16000, 16, 1),
            BufferMilliseconds = 50,
        };
        _writer = new WaveFileWriter(new IgnoreDisposeStream(_buffer), _waveIn.WaveFormat);
        _completion = new TaskCompletionSource<byte[]>(TaskCreationOptions.RunContinuationsAsynchronously);

        _waveIn.DataAvailable += OnDataAvailable;
        _waveIn.RecordingStopped += OnRecordingStopped;
        _waveIn.StartRecording();
        IsRecording = true;
    }

    public Task<byte[]> StopAsync()
    {
        if (!IsRecording || _waveIn is null || _completion is null)
        {
            return Task.FromResult(Array.Empty<byte>());
        }

        IsRecording = false;
        _waveIn.StopRecording(); // asynchronously raises RecordingStopped
        return _completion.Task;
    }

    private void OnDataAvailable(object? sender, WaveInEventArgs e)
    {
        _writer?.Write(e.Buffer, 0, e.BytesRecorded);
    }

    private void OnRecordingStopped(object? sender, StoppedEventArgs e)
    {
        try
        {
            // Dispose the writer first so it finalises the WAV header/chunk
            // sizes; IgnoreDisposeStream keeps the underlying buffer open.
            _writer?.Dispose();
            _writer = null;

            byte[] wav = _buffer?.ToArray() ?? Array.Empty<byte>();
            _completion?.TrySetResult(wav);
        }
        catch (Exception ex)
        {
            _completion?.TrySetException(ex);
        }
        finally
        {
            _buffer?.Dispose();
            _buffer = null;
            _waveIn?.Dispose();
            _waveIn = null;
        }
    }

    public void Dispose()
    {
        try { _writer?.Dispose(); } catch { /* ignore */ }
        try { _waveIn?.Dispose(); } catch { /* ignore */ }
        try { _buffer?.Dispose(); } catch { /* ignore */ }
    }
}
