using MaskPlaceholders.Game;
using MaskPlaceholders.Masks;
using MaskPlaceholders.Plugins;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;

namespace MaskPlaceholders.Verification;

/// <summary>Reads the built plugin back and checks its contract. Needs neither the game nor the Creation Kit.</summary>
internal static class PluginVerifier
{
    private const int Persistent = 0x400, InitiallyDisabled = 0x800;

    /// <param name="sources">Every script the mod ships, by name.</param>
    public static IReadOnlyList<string> Verify(ISkyrimModGetter plugin, IReadOnlyDictionary<string, ScriptSource> sources)
    {
        var problems = new List<string>();
        void Check(bool condition, string problem)
        {
            if (!condition)
            {
                problems.Add(problem);
            }
        }

        Check(plugin.ModHeader.Flags.HasFlag(SkyrimModHeader.HeaderFlag.Small), "drapeau ESL absent");
        Check(plugin.ModHeader.Stats.Version is > 1.695f and < 1.705f, $"en-tête {plugin.ModHeader.Stats.Version:0.00} au lieu de {PluginBuilder.HeaderVersion:0.00}");
        Check(plugin.ModHeader.MasterReferences.Select(m => m.Master).SequenceEqual([Vanilla.Skyrim]), "seul master attendu : Skyrim.esm");

        var records = plugin.EnumerateMajorRecords().ToList();
        var ids = records.Select(r => r.FormKey).ToHashSet();
        foreach (var record in records)
        {
            Check(record.FormKey.ModKey == plugin.ModKey, $"{Describe(record)} : modifie un record du jeu");
            Check(record.FormKey.ID is >= FormIds.Min and <= FormIds.Max, $"{Describe(record)} : hors de la plage ESL");
            Check(record.EditorID?.StartsWith("DPMP_", StringComparison.Ordinal) == true, $"{Describe(record)} : EditorID sans préfixe DPMP_");
            foreach (var link in record.EnumerateFormLinks().Where(l => l.FormKey.ModKey == plugin.ModKey && !ids.Contains(l.FormKey)))
            {
                Check(false, $"{Describe(record)} : lié à {link.FormKey}, absent du plugin");
            }
        }

        var statics = records.OfType<IStaticGetter>().ToDictionary(s => s.FormKey);
        var references = records.OfType<IPlacedObjectGetter>().ToDictionary(r => r.FormKey.ID);
        for (var i = 0; i < MaskCatalog.All.Count; i++)
        {
            var mask = MaskCatalog.All[i];
            if (!references.TryGetValue(FormIds.GlassReference(i), out var glass))
            {
                Check(false, $"{mask.Name} : verre absent");
                continue;
            }

            Check((glass.MajorRecordFlagsRaw & (Persistent | InitiallyDisabled)) == (Persistent | InitiallyDisabled), $"{mask.Name} : le verre doit être persistant et désactivé au départ");
            Check(
                statics.TryGetValue(glass.Base.FormKey, out var shape) && shape.Model?.File.GivenPath == Workspace.GlassModel(mask),
                $"{mask.Name} : le verre doit être un objet statique, sans rien à activer");
        }

        foreach (var (owner, script) in Scripts(records).Where(s => s.Script.Name != SkyUi.PlayerAliasScript))
        {
            if (!sources.TryGetValue(script.Name, out var source))
            {
                Check(false, $"{owner} : script {script.Name} sans source");
                continue;
            }

            var filled = script.Properties.Select(p => p.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
            foreach (var unknown in filled.Except(source.Properties, StringComparer.OrdinalIgnoreCase))
            {
                Check(false, $"{owner} : {script.Name} ne déclare pas {unknown}");
            }

            foreach (var empty in source.Properties.Except(filled, StringComparer.OrdinalIgnoreCase))
            {
                Check(false, $"{owner} : {script.Name}.{empty} n'est pas rempli");
            }
        }

        return problems;
    }

    private static IEnumerable<(string Owner, IScriptEntryGetter Script)> Scripts(IEnumerable<IMajorRecordGetter> records)
    {
        foreach (var record in records)
        {
            var scripts = record switch
            {
                IQuestGetter { VirtualMachineAdapter: { } quest } => quest.Scripts.Concat(quest.Aliases.SelectMany(a => a.Scripts)),
                IPlacedObjectGetter { VirtualMachineAdapter: { } reference } => reference.Scripts,
                _ => [],
            };
            foreach (var script in scripts)
            {
                yield return (Describe(record), script);
            }
        }
    }

    private static string Describe(IMajorRecordGetter record) => $"{record.EditorID ?? record.Registration.Name} [{record.FormKey.IDString()}]";
}
