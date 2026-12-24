namespace MaskPlaceholders.Masks;

/// <summary>One bust of the altar, and the mask made for it. Object IDs are those of Skyrim.esm.</summary>
/// <param name="Name">Name of the mask in the game. The glass mesh takes it too.</param>
/// <param name="Trigger">Reference that the player activates on the bust.</param>
/// <param name="Priest">Who wears the mask. Null for Konahrik, whose mask the altar itself gives.</param>
/// <param name="Hint">What the bust says while the mask is missing.</param>
internal sealed record Mask(string Name, uint Trigger, Priest? Priest, string Hint);

/// <summary>A dragon priest, and what the hint tells of him.</summary>
/// <param name="Reference">Where the game places him.</param>
/// <param name="Place">Name of the location.</param>
/// <param name="From">Direction from a town, as the map shows it. Null when the hint gives none.</param>
/// <param name="Quest">Quest that the hint names: its form, and the name it has in the game.</param>
internal sealed record Priest(uint Reference, string Place, (Wind Wind, string Town)? From = null, (uint Form, string Name)? Quest = null);

/// <summary>Eight winds, counter-clockwise from the east as angles go.</summary>
internal enum Wind
{
    East,
    NorthEast,
    North,
    NorthWest,
    West,
    SouthWest,
    South,
    SouthEast,
}

internal static class Winds
{
    public static string Name(this Wind wind) => wind switch
    {
        Wind.NorthEast => "north-east",
        Wind.NorthWest => "north-west",
        Wind.SouthEast => "south-east",
        Wind.SouthWest => "south-west",
        _ => wind.ToString().ToLowerInvariant(),
    };

    /// <summary>The nearest of the eight winds. On the map, X grows to the east and Y to the north.</summary>
    public static Wind Towards(float x, float y) => (Wind)(((int)MathF.Round(MathF.Atan2(y, x) / (MathF.PI / 4)) + 8) % 8);
}
