# Seeb Speaks

**Speak and it types — anywhere on Windows.**

Seeb Speaks is a tiny system-tray app for Windows. Press a hotkey, start talking, and
your words are typed straight into whatever window has focus — Slack, Google Docs, a
browser address bar, Word, Notepad, any text field. It is a lightweight, open-source
take on the idea behind tools like [Wispr Flow](https://wisprflow.ai/).

---

## Download & install

1. Go to the [**Releases**](https://github.com/sanzeeb3/seeb-speaks/releases) page.
2. Download **`SeebSpeaks-v1.0.0-win-x64.exe`**.
3. Double-click to run. There is **no installer** and **no .NET install required** — it is a
   single self-contained executable for 64-bit Windows 10 / 11.

> **SmartScreen note:** the build is not code-signed, so Windows Defender SmartScreen may
> show a blue warning on first launch. Click **More info → Run anyway**. (Code signing
> requires a paid certificate; it's on the roadmap.)

## Use

1. Launch the app — a microphone icon appears in your system tray (near the clock).
2. Press **`Ctrl + Alt + Space`** to start listening (the tray icon turns red).
3. Speak. The recognised text is typed where your cursor is.
4. Press **`Ctrl + Alt + Space`** again to stop.

You can also start/stop from the tray icon's right-click menu, or by double-clicking it.

## How it works

| Piece | Implementation |
| --- | --- |
| Tray app (no window) | WinForms `NotifyIcon` |
| Global hotkey | Win32 `RegisterHotKey` via a hidden message window |
| Speech → text | Built-in Windows recogniser (`System.Speech`, offline, no API keys) |
| "Type anywhere" | Win32 `SendInput` with Unicode keystrokes |

Everything runs locally on your machine. No audio or text leaves your computer.

## Requirements

- 64-bit **Windows 10 or 11**.
- A **microphone**.
- A Windows **speech recognition language** installed (English is present on most
  systems). If dictation won't start, add one under
  *Settings → Time & Language → Speech*.

## Accuracy & roadmap

Version 1.0 uses the recogniser that ships with Windows. It works everywhere with zero
setup, but its accuracy and punctuation are modest next to modern cloud models. Planned
next steps:

- [ ] Optional **Whisper** (local `whisper.cpp`) or **Azure Speech** back end for much
      better accuracy and automatic punctuation.
- [ ] A small LLM cleanup pass (remove filler words, fix casing/grammar).
- [ ] Press-and-hold mode and a configurable hotkey.
- [ ] Code signing so SmartScreen stays quiet.
- [ ] Launch-at-login option.

## Build from source

Requires the [.NET 8 SDK](https://dotnet.microsoft.com/download) on Windows.

```powershell
dotnet publish src/SeebSpeaks/SeebSpeaks.csproj -c Release -r win-x64 `
  --self-contained true -p:PublishSingleFile=true `
  -p:IncludeNativeLibrariesForSelfExtract=true -o publish
```

The executable lands at `publish/SeebSpeaks.exe`.

Releases are built automatically on a Windows runner by
[`.github/workflows/release.yml`](.github/workflows/release.yml) whenever a `v*` tag is
pushed.

## License

[MIT](LICENSE)
