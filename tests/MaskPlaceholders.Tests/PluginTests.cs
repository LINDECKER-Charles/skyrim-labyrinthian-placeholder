using MaskPlaceholders.Game;
using MaskPlaceholders.Masks;
using MaskPlaceholders.Papyrus;
using MaskPlaceholders.Plugins;
using MaskPlaceholders.Verification;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using Noggog;

namespace MaskPlaceholders.Tests;

public class PluginTests
{
    private static readonly Workspace Repo = Workspace.Locate();
    private static readonly IReadOnlyDictionary<string, ScriptSource> Sources =
        ScriptCompiler.Sources(Repo).Select(ScriptSource.Read).ToDictionary(s => s.Name, StringComparer.OrdinalIgnoreCase);

    private static SkyrimMod Build() => PluginBuilder.Build([.. MaskCatalog.All.Select((m, i) => new VanillaBust(
        m, Bust(i), new Placement { Position = new P3Float(i, 0, 0) }, Trigger(i), $@"Clutter\{m.Name}.nif", new ObjectBounds()))]);

    private static FormKey Bust(int index) => Vanilla.Form(0x081000 + (uint)index);

    private static FormKey Trigger(int index) => Vanilla.Form(0x0F1000 + (uint)index);

    private static IScriptEntryGetter Sanctuary(ISkyrimModGetter plugin) =>
        Assert.Single(plugin.Quests.Single(q => q.FormKey.ID == FormIds.Sanctuary).VirtualMachineAdapter!.Scripts);

    [Fact]
    public void A_built_plugin_keeps_its_contract() => Assert.Empty(PluginVerifier.Verify(Build(), Sources));

    /// <summary>The one of the repository, which the release ships.</summary>
    [Fact]
    public void The_committed_plugin_keeps_its_contract()
    {
        using var plugin = SkyrimMod.CreateFromBinaryOverlay(new ModPath(Repo.PluginPath), SkyrimRelease.SkyrimSE);

        Assert.Empty(PluginVerifier.Verify(plugin, Sources));
        Assert.Equal(PluginBuilder.Sequence(plugin), File.ReadAllBytes(Repo.SequencePath));
        Assert.Equal(
            MaskCatalog.All.Select(m => m.Hint.ReplaceLineEndings("\r\n")),
            Enumerable.Range(0, MaskCatalog.All.Count).Select(i => plugin.Messages.Single(m => m.FormKey.ID == FormIds.Hint(i)).Description.String));
    }

    [Fact]
    public void The_committed_scripts_come_from_the_current_sources() => Assert.All(ScriptCompiler.Sources(Repo), source =>
    {
        Assert.True(File.Exists(ScriptCompiler.PexPath(Repo, source)));
        Assert.Equal(File.ReadLines(source), File.ReadLines(Path.Combine(Repo.ScriptSourcesDirectory, Path.GetFileName(source))));
    });

    /// <summary>One number stands for the glass, the bust and the hint of the same mask.</summary>
    [Fact]
    public void The_lists_of_the_script_follow_the_same_order()
    {
        var plugin = Build();
        var script = Sanctuary(plugin);
        FormKey[] List(string name) => [.. script.Properties.OfType<IScriptObjectListPropertyGetter>().Single(p => p.Name == name).Objects.Select(o => o.Object.FormKey)];
        var glass = plugin.EnumerateMajorRecords<IPlacedObjectGetter>().ToDictionary(r => r.FormKey);
        var messages = plugin.Messages.ToDictionary(m => m.FormKey);

        Assert.All(MaskCatalog.All, (mask, i) =>
        {
            Assert.Equal(i, glass[List("Glasses")[i]].Placement!.Position.X);
            Assert.Equal(Bust(i), List("Busts")[i]);
            Assert.Equal($"DPMP_{mask.Name}Hint", messages[List("Hints")[i]].EditorID);
        });
        Assert.Equal(Enumerable.Range(0, 8).Select(Trigger), List("Triggers"));
        Assert.Equal(
            MaskCatalog.All.Take(8).Select(m => (int)m.Trigger),
            script.Properties.OfType<IScriptIntListPropertyGetter>().Single(p => p.Name == "TriggerIds").Data);
        Assert.Contains($"Int Property Konahrik = {MaskCatalog.All.Count - 1} AutoReadOnly", File.ReadAllText(Path.Combine(Repo.PapyrusSourceDirectory, "DPMP_Sanctuary.psc")), StringComparison.Ordinal);
    }

    [Fact]
    public void The_hints_are_on_by_default() => Assert.True(Assert.Single(Build().Globals) is IGlobalShortGetter { Data: 1 });

    [Fact]
    public void Both_quests_start_in_a_save_already_in_progress() =>
        Assert.Equal([0x00, 0x08, 0x00, 0x01, 0x05, 0x08, 0x00, 0x01], PluginBuilder.Sequence(Build()));

    [Fact]
    public void An_edit_of_the_game_is_reported()
    {
        var plugin = Build();
        plugin.Statics.Add(new Static(Vanilla.Form(0x0905DF), SkyrimRelease.SkyrimSE) { EditorID = "DPMP_Edit" });

        Assert.Contains(PluginVerifier.Verify(plugin, Sources), p => p.Contains("modifie un record du jeu", StringComparison.Ordinal));
    }

    /// <summary>An activator takes the click meant for the bust.</summary>
    [Fact]
    public void Glass_that_can_be_activated_is_reported()
    {
        var plugin = Build();
        var id = new FormKey(PluginBuilder.Key, FormIds.GlassBase(2));
        plugin.Statics.Remove(id);
        plugin.Activators.Add(new Mutagen.Bethesda.Skyrim.Activator(id, SkyrimRelease.SkyrimSE) { EditorID = "DPMP_OtarGlass" });

        Assert.Contains("Otar", Assert.Single(PluginVerifier.Verify(plugin, Sources)), StringComparison.Ordinal);
    }

    [Fact]
    public void A_link_to_nothing_is_reported()
    {
        var plugin = Build();
        plugin.Messages.Remove(new FormKey(PluginBuilder.Key, FormIds.AlreadyFoundMessage));

        Assert.Contains(PluginVerifier.Verify(plugin, Sources), p => p.Contains("absent du plugin", StringComparison.Ordinal));
    }

    [Fact]
    public void A_property_that_a_script_lost_or_gained_is_reported()
    {
        var sources = Sources.ToDictionary(StringComparer.OrdinalIgnoreCase);
        sources["DPMP_Watcher"] = new("DPMP_Watcher", new HashSet<string> { "Other" });

        var problems = PluginVerifier.Verify(Build(), sources);

        Assert.Contains(problems, p => p.Contains("ne déclare pas Sanctuary", StringComparison.Ordinal));
        Assert.Contains(problems, p => p.Contains("DPMP_Watcher.Other n'est pas rempli", StringComparison.Ordinal));
    }

    [Fact]
    public void Only_auto_properties_count()
    {
        var source = ScriptSource.Parse("ScriptName A Extends Quest\nInt[] Property One Auto\nFloat Property Two = 1.0 Auto\nFloat Property Three = 5.0 AutoReadOnly\nInt Four\n");

        Assert.Equal("A", source.Name);
        Assert.Equal(["One", "Two"], source.Properties.Order());
    }
}
