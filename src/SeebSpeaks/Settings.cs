using System;
using System.IO;
using System.Text.Json;

namespace SeebSpeaks;

/// <summary>
/// User-configurable settings, persisted to
/// <c>%LOCALAPPDATA%\SeebSpeaks\settings.json</c>.
/// </summary>
public sealed class Settings
{
    // 0xA3 = Right Ctrl. A key you don't normally type with, so holding it for
    // push-to-talk doesn't interfere with typing. Rebindable in the UI.
    public int HotkeyVk { get; set; } = 0xA3;
    public string HotkeyDisplay { get; set; } = "Right Ctrl";

    // Whisper language: "auto" (detect), "en" (English), "ne" (Nepali), etc.
    public string Language { get; set; } = "auto";

    // Whisper model size: "base", "small", or "medium".
    public string Model { get; set; } = "small";

    public bool LaunchAtLogin { get; set; }
    public bool ShowNotifications { get; set; } = true;
    public bool AddTrailingSpace { get; set; } = true;

    private static string Dir => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SeebSpeaks");

    private static string FilePath => Path.Combine(Dir, "settings.json");

    public static Settings Load()
    {
        try
        {
            if (File.Exists(FilePath))
            {
                var loaded = JsonSerializer.Deserialize<Settings>(File.ReadAllText(FilePath));
                if (loaded is not null)
                {
                    return loaded;
                }
            }
        }
        catch
        {
            // Fall back to defaults on any read/parse error.
        }

        return new Settings();
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(Dir);
            File.WriteAllText(FilePath,
                JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch
        {
            // Saving settings is best-effort; ignore disk errors.
        }
    }
}
