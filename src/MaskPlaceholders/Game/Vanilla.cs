using Mutagen.Bethesda.Plugins;

namespace MaskPlaceholders.Game;

/// <summary>Records of Skyrim.esm that the mod reads or links to. It overrides none of them.</summary>
internal static class Vanilla
{
    public static readonly ModKey Skyrim = new("Skyrim", ModType.Master);

    public static readonly FormKey PlayerRef = Form(0x000014);
    public static readonly FormKey XMarker = Form(0x00003B);

    /// <summary>Bromjunaar Sanctuary, in Labyrinthian.</summary>
    public static readonly FormKey Sanctuary = Form(0x081D5B);

    /// <summary>What the player activates on Konahrik's bust. Its script holds the state of the nine busts.</summary>
    public static readonly FormKey Master = Form(0x0F8497);

    /// <summary>defaultLackTheItemMSG: "You lack the required item".</summary>
    public static readonly FormKey LackMessage = Form(0x0F8487);

    public const string BustScript = "dunLabyrinthianMaskBustSCRIPT", MasterScript = "dunLabyrinthianUltraMaskBustSCRIPT";

    /// <summary>Property of both scripts that names what the bust says when the player lacks the mask.</summary>
    public const string LackProperty = "defaultLackTheItemMSG";

    public static FormKey Form(uint id) => new(Skyrim, id);
}
