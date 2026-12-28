namespace InventoryAutoSorter.Core.Native;

/// <summary>
/// Finds the game's check that a tag has at most 16 characters. The limit is a constant inside the
/// compiled <c>TagComponent.Set</c>, so it cannot be changed through the game's own classes.
/// </summary>
public static class TagLengthCheck
{
    /// <summary>The longest tag the game accepts by itself.</summary>
    public const int GameLimit = 16;

    /// <summary>"Jump if short enough" (0F 8E) becomes "jump always" (nop, E9). Size and destination stay the same.</summary>
    public static ReadOnlySpan<byte> AlwaysPass => [0x90, 0xE9];

    /// <summary>Position of the jump in the method's code, or -1 when it is not there exactly once.</summary>
    public static int FindJump(ReadOnlySpan<byte> code)
    {
        // cmp dword [register + string length], 16; jle ...
        int found = -1;
        for (int i = 0; i + 10 <= code.Length; i++)
        {
            bool matches = code[i] == 0x83 && code[i + 1] is >= 0x78 and <= 0x7F && code[i + 2] == 0x10 && code[i + 3] == GameLimit
                && code[i + 4] == 0x0F && code[i + 5] == 0x8E;
            if (!matches) continue;
            if (found >= 0) return -1;
            found = i + 4;
        }
        return found;
    }
}
