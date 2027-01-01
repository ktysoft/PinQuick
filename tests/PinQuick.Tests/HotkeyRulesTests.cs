using PinQuick.Windows;

namespace PinQuick.Tests;

public sealed class HotkeyRulesTests
{
    [Theory]
    [InlineData(0, 0x41, false)]      // A
    [InlineData(4, 0x41, false)]      // Shift + A
    [InlineData(2, 0, false)]         // Ctrl
    [InlineData(2, 0x20, true)]       // Ctrl + Space
    [InlineData(1, 0x41, true)]       // Alt + A
    [InlineData(0, 0x78, true)]       // F9
    public void IsAllowed_RejectsKeysUsedForTyping(int modifiers, int virtualKey, bool expected)
        => Assert.Equal(expected, HotkeyRules.IsAllowed(modifiers, virtualKey));
}
