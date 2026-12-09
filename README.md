# Seeb Speaks

**Speak and it types — anywhere on Windows. English and Nepali.**

Seeb Speaks is a tiny system-tray app for Windows. Hold a key, talk, release — and your
words are typed straight into whatever window has focus: Slack, Google Docs, a browser,
Word, Notepad, any text field. Speech is transcribed **locally with Whisper**, so it works
offline, needs no API key, and nothing ever leaves your computer. It's a lightweight,
open-source take on the idea behind tools like [Wispr Flow](https://wisprflow.ai/).

---

## Download & install

1. Go to the [**Releases**](https://github.com/sanzeeb3/seeb-speaks/releases) page.
2. Download **`SeebSpeaks-v1.1.0-win-x64.exe`**.
3. Double-click to run. **No installer, no .NET required** — a single self-contained
   executable for 64-bit Windows 10 / 11.

> **SmartScreen note:** the build isn't code-signed, so Windows SmartScreen may warn on
> first launch. Click **More info → Run anyway**.

### First run

On first launch it downloads the Whisper speech model once (the default **Small** model is
~466 MB) into `%LOCALAPPDATA%\SeebSpeaks\models`. A tray notification shows progress. After
that it's fully offline and instant.

## Use

1. Launch the app — a microphone icon appears in your system tray.
2. **Hold `Right Ctrl`** and speak. The icon turns **red** while recording.
3. **Release** the key. The icon turns **amber** while it transcribes, then your text is
   typed where the cursor is.

Push-to-talk — hold to talk, release to type. The key is **configurable** (see Settings).

### Why Right Ctrl and not Space?

A push-to-talk key has to be swallowed while you hold it, so it can't be a key you type
with. If the key were **Space**, you couldn't type spaces while Seeb Speaks is running.
**Right Ctrl** is the default because it's comfortable to hold and you rarely type it. You
can rebind it to anything in Settings (including Space, with that caveat in mind).

## Settings

Right-click the tray icon → **Settings…** (or double-click the icon):

- **Push-to-talk key** — click *Change…* and press any key to rebind.
- **Language** — Auto-detect (Nepali + English), English, or Nepali (नेपाली).
- **Model** — Base (fastest, weak Nepali), **Small** (recommended), or Medium (best Nepali,
  large/slow). Download from the same panel.
- **Add a space after each dictation.**
- **Start Seeb Speaks when I sign in to Windows.**
- **Show tray notifications.**

Settings are saved to `%LOCALAPPDATA%\SeebSpeaks\settings.json`.

## Languages & accuracy

Whisper is multilingual and handles **Nepali and English** (plus ~90 other languages). Nepali
accuracy improves with model size — **Small** is a good balance, **Medium** is noticeably
better for Nepali but a bigger download and slower on CPU-only machines. Auto-detect lets you
mix Nepali and English without switching modes.

## How it works

| Piece | Implementation |
| --- | --- |
| Tray app (no window) | WinForms `NotifyIcon` |
| Push-to-talk | Global low-level keyboard hook (`SetWindowsHookEx`, `WH_KEYBOARD_LL`) |
| Mic capture | NAudio → 16 kHz mono WAV |
| Speech → text | [Whisper.net](https://github.com/sandrohanea/whisper.net) (whisper.cpp), fully local |
| "Type anywhere" | Win32 `SendInput` with Unicode keystrokes |

Everything runs on your machine. No audio or text is sent anywhere.

## Requirements

- 64-bit **Windows 10 or 11**, a **microphone**, and ~0.5–1.5 GB free disk for the model.

## Roadmap

- [ ] Optional cloud back ends (OpenAI / Groq) for top-tier accuracy.
- [ ] A small LLM cleanup pass (filler words, casing, punctuation).
- [ ] Tap-to-toggle mode in addition to hold.
- [ ] Code signing so SmartScreen stays quiet.

## Build from source

Requires the [.NET 8 SDK](https://dotnet.microsoft.com/download) on Windows.

```powershell
dotnet publish src/SeebSpeaks/SeebSpeaks.csproj -c Release -r win-x64 `
  --self-contained true -p:PublishSingleFile=true `
  -p:IncludeNativeLibrariesForSelfExtract=true -o publish
```

The executable lands at `publish/SeebSpeaks.exe`. Releases are built automatically on a
Windows runner by [`.github/workflows/release.yml`](.github/workflows/release.yml) whenever a
`v*` tag is pushed.

## License

[MIT](LICENSE)
