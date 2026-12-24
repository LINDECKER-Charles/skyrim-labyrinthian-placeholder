namespace MaskPlaceholders.Plugins;

/// <summary>Object IDs of our records. Saves refer to them: once released, an ID never changes meaning.</summary>
internal static class FormIds
{
    /// <summary>Range of a light plugin that every version of the game reads.</summary>
    public const uint Min = 0x800, Max = 0xFFF;

    public const uint Sanctuary = 0x800;
    public const uint ShowHints = 0x801;
    public const uint Room = 0x802;
    public const uint Watcher = 0x803;
    public const uint AlreadyFoundMessage = 0x804;
    public const uint Menu = 0x805;

    /// <summary>Masks the ranges below have room for.</summary>
    public const int MostMasks = 0x10;

    public static uint GlassBase(int mask) => At(0x820, mask);

    public static uint GlassReference(int mask) => At(0x830, mask);

    public static uint Hint(int mask) => At(0x840, mask);

    private static uint At(uint start, int mask)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(mask);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(mask, MostMasks);
        return start + (uint)mask;
    }
}
