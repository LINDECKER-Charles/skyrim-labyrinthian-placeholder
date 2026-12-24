using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Aspects;
using Mutagen.Bethesda.Plugins.Cache;
using Mutagen.Bethesda.Plugins.Cache.Internals.Implementations;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;
using MaskPlaceholders.Masks;
using Noggog;

namespace MaskPlaceholders.Game;

/// <summary>What the base game knows of a bust: where it stands, its mesh, its bounds, and the base of what the player activates.</summary>
internal sealed record VanillaBust(Mask Mask, FormKey Bust, Placement Placement, FormKey Trigger, string Model, ObjectBounds Bounds);

/// <summary>Reads the altar in Skyrim.esm, and checks everything that the scripts and the hints rely on.</summary>
internal sealed class SanctuaryReader(ISkyrimModGetter game)
{
    private const int Persistent = 0x400, InitiallyDisabled = 0x800;

    private readonly ImmutableModLinkCache<ISkyrimMod, ISkyrimModGetter> _cache = game.ToImmutableLinkCache();

    private readonly Dictionary<string, P3Float> _towns = game.Worldspaces.SelectMany(w => w.TopCell?.Persistent ?? [])
        .OfType<IPlacedObjectGetter>()
        .Where(r => r.MapMarker?.Name?.String is { Length: > 0 })
        .GroupBy(r => r.MapMarker!.Name!.String!)
        .ToDictionary(g => g.Key, g => g.First().Placement!.Position, StringComparer.Ordinal);

    public IReadOnlyList<VanillaBust> ReadBusts() => [.. MaskCatalog.All.Select(Read)];

    private VanillaBust Read(Mask mask, int index)
    {
        var name = mask.Name;
        var trigger = InSanctuary(Vanilla.Form(mask.Trigger));
        var activator = _cache.Resolve<IActivatorGetter>(trigger.Base.FormKey);
        Require(activator.Name?.String?.StartsWith($"{name}'", StringComparison.Ordinal) == true, $"{name} : le buste s'appelle « {activator.Name?.String} »");

        var isMaster = mask.Priest is null;
        var properties = Properties(activator, trigger, isMaster ? Vanilla.MasterScript : Vanilla.BustScript);
        var worn = _cache.Resolve<IArmorGetter>(Target(isMaster ? "ArmorDragonPriestMaskUltraHelmet" : "myMask"));
        Require(worn.Name?.String == name, $"{name} : le buste attend le masque « {worn.Name?.String} »");
        Require(Target(Vanilla.LackProperty) == Vanilla.LackMessage, $"{name} : le message du buste n'est pas celui attendu");
        if (isMaster)
        {
            Require(trigger.FormKey == Vanilla.Master && IsPersistent(trigger), $"{name} : le buste qui garde l'état de l'autel devait être persistant");
        }
        else
        {
            Require(Target("master") == Vanilla.Master, $"{name} : l'état du buste n'est pas gardé par celui de Konahrik");
            Require((properties["myIndex"] as IScriptIntPropertyGetter)?.Data == index + 1, $"{name} : le buste ne porte pas le numéro {index + 1}");
            CheckPriest(mask, worn);
        }

        var bust = InSanctuary(isMaster ? Target("myBustActivator") : trigger.LinkedReferences.Single().Reference.FormKey);
        Require(IsPersistent(bust) && bust.EnableParent is null && (bust.MajorRecordFlagsRaw & InitiallyDisabled) == 0, $"{name} : le buste devait être persistant et toujours activé");
        Require(bust.Scale is null or 1, $"{name} : le buste n'est pas à sa taille normale");
        var shown = _cache.Resolve<IActivatorGetter>(bust.Base.FormKey);
        return new(mask, bust.FormKey, bust.Placement!.DeepCopy(), activator.FormKey, shown.Model!.File.GivenPath, shown.ObjectBounds.DeepCopy());

        FormKey Target(string property) => properties.TryGetValue(property, out var value) && value is IScriptObjectPropertyGetter target
            ? target.Object.FormKey
            : throw Unexpected($"{name} : propriété {property} absente du buste");
    }

    /// <summary>The hint is true: he wears this mask, he is at this place, and the map shows it on that side of the town.</summary>
    private void CheckPriest(Mask mask, IArmorGetter worn)
    {
        var priest = mask.Priest!;
        var context = _cache.ResolveContext<IPlacedNpc, IPlacedNpcGetter>(Vanilla.Form(priest.Reference));
        var npc = _cache.Resolve<INpcGetter>(context.Record.Base.FormKey);
        Require(npc.Name?.String?.StartsWith(mask.Name, StringComparison.Ordinal) == true, $"{mask.Name} : son prêtre s'appelle « {npc.Name?.String} »");
        Require(Wears(npc, worn.FormKey) || IsGivenByQuest(npc, worn.FormKey, priest.Quest?.Form), $"{mask.Name} : son prêtre ne porte pas ce masque");

        var places = Places(context).ToList();
        Require(places.Contains(priest.Place), $"{mask.Name} : son prêtre est à « {string.Join(" / ", places)} », pas à « {priest.Place} »");
        if (priest.From is var (wind, town))
        {
            var (here, there) = (Town(priest.Place), Town(town));
            var real = Winds.Towards(here.X - there.X, here.Y - there.Y);
            Require(real == wind, $"{mask.Name} : {priest.Place} est au {real.Name()} de {town}, pas au {wind.Name()}");
        }

        if (priest.Quest is var (form, name))
        {
            var real = _cache.Resolve<IQuestGetter>(Vanilla.Form(form)).Name?.String;
            Require(real == name, $"{mask.Name} : la quête s'appelle « {real} », pas « {name} »");
        }
    }

    private bool Wears(INpcGetter npc, FormKey mask) =>
        _cache.TryResolve<IOutfitGetter>(npc.DefaultOutfit.FormKey, out var outfit) && outfit.Items?.Any(i => i.FormKey == mask) == true;

    /// <summary>Rahgot gets his mask from an alias of the quest, which creates it on him.</summary>
    private bool IsGivenByQuest(INpcGetter npc, FormKey mask, uint? quest)
    {
        var aliases = quest is { } form ? _cache.Resolve<IQuestGetter>(Vanilla.Form(form)).Aliases : [];
        return aliases.Any(a => a.CreateReferenceToObject is { } created && created.Object.FormKey == mask
            && aliases.Any(owner => owner.ID == created.AliasID && owner.UniqueActor.FormKey == npc.FormKey));
    }

    /// <summary>Names of the locations that hold him, from his cell or from its worldspace.</summary>
    private IEnumerable<string> Places(IModContext context)
    {
        FormKey? location = null;
        for (var parent = context.Parent; parent is not null && location is null; parent = parent.Parent)
        {
            location = parent.Record switch
            {
                ICellGetter cell => cell.Location.FormKeyNullable,
                IWorldspaceGetter world => world.Location.FormKeyNullable,
                _ => null,
            };
        }

        while (location is { } key && _cache.TryResolve<ILocationGetter>(key, out var place))
        {
            yield return place.Name?.String ?? string.Empty;
            location = place.ParentLocation.FormKeyNullable;
        }
    }

    private P3Float Town(string name) => _towns.TryGetValue(name, out var position) ? position : throw Unexpected($"« {name} » n'est pas sur la carte");

    private IPlacedObjectGetter InSanctuary(FormKey key)
    {
        var context = _cache.ResolveContext<IPlacedObject, IPlacedObjectGetter>(key);
        Require((context.Parent?.Record as IMajorRecordGetter)?.FormKey == Vanilla.Sanctuary, $"{key} devait être dans le sanctuaire");
        return context.Record;
    }

    /// <summary>Properties of the script of a bust: those of the reference replace those of its base.</summary>
    private static Dictionary<string, IScriptPropertyGetter> Properties(IActivatorGetter activator, IPlacedObjectGetter trigger, string script)
    {
        var entries = new[] { activator.VirtualMachineAdapter?.Scripts, trigger.VirtualMachineAdapter?.Scripts }
            .SelectMany(s => s ?? [])
            .Where(s => s.Name.Equals(script, StringComparison.OrdinalIgnoreCase))
            .ToList();
        Require(entries.Count > 0, $"{activator.Name?.String} : script {script} absent");
        return entries.SelectMany(s => s.Properties).GroupBy(p => p.Name, StringComparer.OrdinalIgnoreCase).ToDictionary(g => g.Key, g => g.Last(), StringComparer.OrdinalIgnoreCase);
    }

    private static bool IsPersistent(IPlacedObjectGetter reference) => (reference.MajorRecordFlagsRaw & Persistent) != 0;

    private static void Require(bool condition, string problem)
    {
        if (!condition)
        {
            throw Unexpected(problem);
        }
    }

    private static BuildException Unexpected(string problem) => new($"Skyrim.esm inattendu : {problem}.");
}
