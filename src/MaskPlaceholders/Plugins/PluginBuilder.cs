using MaskPlaceholders.Game;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Binary.Parameters;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;
using static MaskPlaceholders.Plugins.ScriptProperties;

namespace MaskPlaceholders.Plugins;

/// <summary>
/// Makes the plugin: new records only. Our glass stands in a room of our own, at the coordinates of the busts, and
/// DPMP_Sanctuary moves it to them in game. Placing it in the sanctuary itself would take an override of its cell
/// record, and undo the light and the music another mod gives it.
/// </summary>
internal static class PluginBuilder
{
    /// <summary>Every version of the game reads it. Our FormIDs do not need the longer range of 1.71.</summary>
    public const float HeaderVersion = 1.70f;

    public const string Description = "Glass placeholders for the masks of the dragon priests in Bromjunaar Sanctuary, with hints.";

    private const string AlreadyFound = "You have already brought this mask here once.\n\nIts bust keeps its place, should you want to put it back.";

    private const int Persistent = 0x400, InitiallyDisabled = 0x800;

    /// <summary>Mutagen gives no name to the second flag. The Creation Kit sets it on the quests of the game that start by themselves.</summary>
    private const Quest.Flag StartsWithTheGame = Quest.Flag.StartGameEnabled | (Quest.Flag)0x10;

    public static readonly ModKey Key = new(Workspace.PluginName, ModType.Plugin);

    /// <param name="busts">In the order of the catalogue, which the scripts count on.</param>
    public static SkyrimMod Build(IReadOnlyList<VanillaBust> busts)
    {
        var plugin = new SkyrimMod(Key, SkyrimRelease.SkyrimSE, HeaderVersion);
        plugin.ModHeader.Flags |= SkyrimModHeader.HeaderFlag.Small;
        plugin.ModHeader.Description = Description;
        plugin.ModHeader.MasterReferences.Add(new MasterReference { Master = Vanilla.Skyrim });

        plugin.Globals.Add(new GlobalShort(Form(FormIds.ShowHints), SkyrimRelease.SkyrimSE) { EditorID = "DPMP_ShowHints", Data = 1 });
        AddBox(plugin, FormIds.AlreadyFoundMessage, "DPMP_AlreadyFoundMessage", AlreadyFound);

        var room = AddRoom(plugin);
        room.Persistent.Add(Reference(FormIds.Watcher, "DPMP_WatcherRef", Vanilla.XMarker, busts[0].Placement, 0, Script("DPMP_Watcher", Object("Sanctuary", Form(FormIds.Sanctuary)))));
        for (var i = 0; i < busts.Count; i++)
        {
            AddGlass(plugin, room, busts[i], i);
        }

        AddSanctuary(plugin, busts);
        AddMenu(plugin);
        return plugin;
    }

    private static void AddGlass(SkyrimMod plugin, Cell room, VanillaBust bust, int index)
    {
        var name = bust.Mask.Name;
        AddBox(plugin, FormIds.Hint(index), $"DPMP_{name}Hint", bust.Mask.Hint);

        // A static, and no activator: it has no name, nothing to click, and leaves the bust to the game.
        plugin.Statics.Add(new Static(Form(FormIds.GlassBase(index)), SkyrimRelease.SkyrimSE)
        {
            EditorID = $"DPMP_{name}Glass",
            Model = new Model { File = Workspace.GlassModel(bust.Mask) },
            ObjectBounds = bust.Bounds.DeepCopy(),
        });
        room.Persistent.Add(Reference(FormIds.GlassReference(index), $"DPMP_{name}GlassRef", Form(FormIds.GlassBase(index)), bust.Placement, InitiallyDisabled));
    }

    private static void AddSanctuary(SkyrimMod plugin, IReadOnlyList<VanillaBust> busts)
    {
        var worn = busts.Where(b => b.Mask.Priest is not null).ToList();
        AddQuest(
            plugin,
            FormIds.Sanctuary,
            "DPMP_Sanctuary",
            Script(
                "DPMP_Sanctuary",
                Object("Master", Vanilla.Master),
                Objects("Glasses", busts.Select((_, i) => Form(FormIds.GlassReference(i)))),
                Objects("Busts", busts.Select(b => b.Bust)),
                Objects("Triggers", worn.Select(b => b.Trigger)),
                Ints("TriggerIds", worn.Select(b => (int)b.Mask.Trigger)),
                Objects("Hints", busts.Select((_, i) => Form(FormIds.Hint(i)))),
                Object("AlreadyFound", Form(FormIds.AlreadyFoundMessage)),
                Object("GameMessage", Vanilla.LackMessage),
                Object("Watcher", Form(FormIds.Watcher)),
                Object("ShowHints", Form(FormIds.ShowHints)),
                Object("Menu", Form(FormIds.Menu))),
            "DPMP_Player");
    }

    /// <summary>On its own quest: without SkyUI its script does not load, and nothing else must depend on it.</summary>
    private static void AddMenu(SkyrimMod plugin) => AddQuest(
        plugin,
        FormIds.Menu,
        "DPMP_Menu",
        Script("DPMP_Menu", Object("ShowHints", Form(FormIds.ShowHints))),
        SkyUi.PlayerAliasScript);

    /// <summary>A quest that starts with the game, and an alias of the player that hears when a save is loaded.</summary>
    private static void AddQuest(SkyrimMod plugin, uint id, string editorId, ScriptEntry script, string playerScript)
    {
        var quest = new Quest(Form(id), SkyrimRelease.SkyrimSE)
        {
            EditorID = editorId,
            Flags = StartsWithTheGame,
            Type = Quest.TypeEnum.Misc,
            NextAliasID = 1,
        };
        quest.Aliases.Add(new QuestAlias
        {
            ID = 0,
            Name = "Player",
            Type = QuestAlias.TypeEnum.Reference,
            ForcedReference = new FormLinkNullable<IPlacedGetter>(Vanilla.PlayerRef),
        });
        quest.VirtualMachineAdapter = new QuestAdapter
        {
            Scripts = [script],
            Aliases =
            [
                new QuestFragmentAlias
                {
                    Property = new ScriptObjectProperty { Object = quest.ToLink(), Alias = 0, Name = string.Empty },
                    Scripts = [Script(playerScript)],
                },
            ],
        };
        plugin.Quests.Add(quest);
    }

    /// <summary>Interior cells are filed under the last two decimal digits of their ID.</summary>
    private static Cell AddRoom(SkyrimMod plugin)
    {
        var room = new Cell(Form(FormIds.Room), SkyrimRelease.SkyrimSE)
        {
            EditorID = "DPMP_Room",
            Flags = Cell.Flag.IsInteriorCell,
            Lighting = new CellLighting(),
        };
        var subBlock = new CellSubBlock { BlockNumber = (int)(FormIds.Room / 10 % 10), GroupType = GroupTypeEnum.InteriorCellSubBlock };
        subBlock.Cells.Add(room);
        var block = new CellBlock { BlockNumber = (int)(FormIds.Room % 10), GroupType = GroupTypeEnum.InteriorCellBlock };
        block.SubBlocks.Add(subBlock);
        plugin.Cells.Add(block);
        return room;
    }

    private static PlacedObject Reference(uint id, string editorId, FormKey what, Placement place, int flags, params ScriptEntry[] scripts) => new(Form(id), SkyrimRelease.SkyrimSE)
    {
        EditorID = editorId,
        Base = new FormLinkNullable<IPlaceableObjectGetter>(what),
        Placement = place.DeepCopy(),
        MajorRecordFlagsRaw = Persistent | flags,
        VirtualMachineAdapter = scripts.Length == 0 ? null : new VirtualMachineAdapter { Scripts = [.. scripts] },
    };

    /// <summary>A box with a button, as the message of the game that it takes the place of.</summary>
    private static void AddBox(SkyrimMod plugin, uint id, string editorId, string text) =>
        plugin.Messages.Add(new Message(Form(id), SkyrimRelease.SkyrimSE)
        {
            EditorID = editorId,
            // The messages of the game use no other line break.
            Description = text.ReplaceLineEndings("\r\n"),
            Flags = Message.Flag.MessageBox,
            INAM = new byte[sizeof(uint)],
        });

    private static FormKey Form(uint id) => new(Key, id);

    /// <summary>FormIDs of the quests that start by themselves, as the plugin writes them: our own index comes after the one of our only master.</summary>
    public static byte[] Sequence(ISkyrimModGetter plugin) =>
    [
        .. plugin.Quests.Where(q => q.Flags.HasFlag(Quest.Flag.StartGameEnabled)).Select(q => q.FormKey.ID).Order()
            .SelectMany(id => BitConverter.GetBytes(0x0100_0000 | id)),
    ];

    /// <summary>Written aside under its real name, which Mutagen checks, then moved into place.</summary>
    public static void Write(SkyrimMod plugin, Workspace workspace)
    {
        workspace.Fs.CreateDirectory(workspace.BuildDirectory);
        var staging = Path.Combine(workspace.BuildDirectory, Workspace.PluginFileName);
        plugin.WriteToBinary(staging, new BinaryWriteParameters
        {
            MastersListContent = MastersListContentOption.NoCheck,
            MastersListOrdering = MastersListOrderingOption.NoCheck,
            NextFormID = NextFormIDOption.Iterate,
        });
        workspace.Fs.WriteAllBytes(workspace.PluginPath, File.ReadAllBytes(staging));
        workspace.Fs.DeleteFile(staging);
        workspace.Fs.WriteAllBytes(workspace.SequencePath, Sequence(plugin));
    }
}
