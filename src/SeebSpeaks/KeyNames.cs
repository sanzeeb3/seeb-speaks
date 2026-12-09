using System.Windows.Forms;

namespace SeebSpeaks;

/// <summary>Maps Win32 virtual-key codes to friendly names for the UI.</summary>
public static class KeyNames
{
    public static string Describe(int vk) => vk switch
    {
        0xA0 => "Left Shift",
        0xA1 => "Right Shift",
        0xA2 => "Left Ctrl",
        0xA3 => "Right Ctrl",
        0xA4 => "Left Alt",
        0xA5 => "Right Alt",
        0x20 => "Space",
        0x14 => "Caps Lock",
        0x13 => "Pause",
        0x2D => "Insert",
        0x23 => "End",
        0x24 => "Home",
        0x2E => "Delete",
        0x09 => "Tab",
        0x5B => "Left Win",
        0x5C => "Right Win",
        _ => Fallback(vk),
    };

    private static string Fallback(int vk)
    {
        var name = ((Keys)vk).ToString();
        return int.TryParse(name, out _) ? $"Key 0x{vk:X2}" : name;
    }
}
