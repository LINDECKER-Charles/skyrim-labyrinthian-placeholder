namespace MaskPlaceholders.Masks;

/// <summary>
/// The nine busts of the altar: the eight ones by the number the base game gives them (<c>myIndex</c>), which the scripts
/// count on, then Konahrik. The place in <see cref="All"/> also gives the FormIDs (<see cref="Plugins.FormIds"/>), which
/// saves keep: never reorder.
/// </summary>
internal static class MaskCatalog
{
    public static readonly IReadOnlyList<Mask> All =
    [
        Worn("Volsung", 0x0F8486, new(0x041931, "Volskygge", (Wind.West, "Solitude")),
            "Go through the old ruin until you are out in the open again. He rests high on the mountain, in front of a word wall."),
        Worn("Vokun", 0x0F8488, new(0x0327C1, "High Gate Ruins", (Wind.West, "Dawnstar")),
            "He rests at the far end of the ruins, in his own throne room."),
        Worn("Otar", 0x0F848A, new(0x08767A, "Ragnvald", (Wind.North, "Markarth")),
            "His tomb is in the main hall, and two skull keys open it. Their guardians rest deeper in the temple."),
        Worn("Morokei", 0x0F848C, new(0x086CF4, "Labyrinthian", Quest: (0x01F257, "The Staff of Magnus")),
            "He waits deep under these ruins, but their great door stays shut until the College of Winterhold sends you there."),
        Worn("Rahgot", 0x0F848E, new(0x07E4B9, "Forelhost", (Wind.SouthEast, "Riften"), (0x035354, "Siege on the Dragon Cult")),
            "Captain Valmir, at the gate, needs help with this one. Rahgot waits at the far end of the stronghold, past the well."),
        Worn("Nahkriin", 0x0F8490, new(0x013B66, "Skuldafn", Quest: (0x046EF0, "The World-Eater's Eyrie")),
            "You go there only once, near the end of the main quest, and there is no coming back. He guards the top of the temple: take his mask before you go any further."),
        Worn("Hevnoraak", 0x0F8492, new(0x04CF61, "Valthume", (Wind.SouthEast, "Markarth"), (0x03ED82, "Evil in Waiting")),
            "A ghost keeps watch near the entrance. Bring him the three vessels he asks for, and Hevnoraak will wake."),
        Worn("Krosis", 0x0F8494, new(0x0F8A48, "Shearpoint", (Wind.NorthEast, "Whiterun")),
            "He rests under the open sky, in front of a word wall on a mountain top. A dragon lives up there too."),
        new(Konahrik, 0x0F8497, null,
            $"{Konahrik}\n\nPlace: here, inside the head of the altar\n\nIt opens by itself once the eight masks around it are all in place at the same time. You can take them back afterwards."),
    ];

    private const string Konahrik = "Konahrik";

    /// <summary>On every mask: the head of the altar is shut, and a player may never think of examining what it hides.</summary>
    private const string Together = "Once all eight masks are here together, the altar opens.";

    private static Mask Worn(string name, uint trigger, Priest priest, string body)
    {
        var from = priest.From is { } f ? $", {f.Wind.Name()} of {f.Town}" : string.Empty;
        var quest = priest.Quest is { } q ? $"\nQuest: {q.Name}" : string.Empty;
        return new(name, trigger, priest, $"{name}\n\nPlace: {priest.Place}{from}{quest}\n\n{body}\n\n{Together}");
    }
}
