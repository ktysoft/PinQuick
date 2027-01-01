namespace PinQuick.Windows;

/// <summary>
/// Global kısayol olarak kullanılabilecek tuş birleşimleri.
/// </summary>
public static class HotkeyRules
{
    private const int ModAlt = 0x0001;
    private const int ModControl = 0x0002;
    private const int VkF1 = 0x70;
    private const int VkF24 = 0x87;

    /// <summary>
    /// Ctrl ya da Alt içermeyen harf, rakam ve benzeri tuşlar reddedilir: global kaydedilirse
    /// o tuş hiçbir programda yazılamaz. F1-F24 tek başına kullanılabilir.
    /// </summary>
    public static bool IsAllowed(int modifiers, int virtualKey)
        => virtualKey is >= VkF1 and <= VkF24
            || (virtualKey != 0 && (modifiers & (ModAlt | ModControl)) != 0);
}
