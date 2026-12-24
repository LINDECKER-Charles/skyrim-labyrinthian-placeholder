using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using MaskPlaceholders.Deployment;
using MaskPlaceholders.Game;
using MaskPlaceholders.Masks;
using MaskPlaceholders.Meshes;
using MaskPlaceholders.Packaging;
using MaskPlaceholders.Papyrus;
using MaskPlaceholders.Plugins;
using MaskPlaceholders.Verification;

namespace MaskPlaceholders.Cli;

internal sealed record CliArguments(string? Game, string? Mods);

/// <summary>One method for each verb of the command line.</summary>
internal sealed class Commands(Workspace workspace, CliArguments arguments)
{
    /// <summary>An expected failure is a message and exit code 1.</summary>
    public static int Run(CliArguments arguments, Func<Commands, int> verb)
    {
        try
        {
            return verb(new Commands(Workspace.Locate(), arguments));
        }
        catch (BuildException ex)
        {
            Log.Error(ex.Message);
            return 1;
        }
    }

    public int Build()
    {
        var game = GameFolder.Locate(arguments.Game);
        using var master = game.OpenMaster();

        Log.Step("Autel de Bromjunaar");
        var busts = new SanctuaryReader(master).ReadBusts();
        Log.Ok($"{busts.Count} bustes lus dans {Vanilla.Skyrim.FileName}, indices contrôlés");

        Log.Step("Meshes en verre");
        var meshes = game.ReadMeshes(busts.Select(b => b.Model));
        workspace.Fs.RecreateDirectory(workspace.GlassDirectory);
        foreach (var bust in busts)
        {
            workspace.Fs.WriteAllBytes(workspace.GlassPath(bust.Mask), GlassMesh.Make(meshes[bust.Model]));
        }

        Log.Ok($"{busts.Count} meshes dans {Relative(workspace.GlassDirectory)}");

        Log.Step("Plugin");
        PluginBuilder.Write(PluginBuilder.Build(busts), workspace);
        Log.Ok(Relative(workspace.PluginPath));

        Log.Step("Scripts Papyrus");
        Log.Ok($"{ScriptCompiler.Build(workspace, game)} scripts compilés");
        return Verify();
    }

    /// <summary>Checks the built mod folder. Needs no game.</summary>
    public int Verify()
    {
        Log.Step("Vérification");
        ReleasePackager.Files(workspace);
        using var plugin = SkyrimMod.CreateFromBinaryOverlay(new ModPath(workspace.PluginPath), SkyrimRelease.SkyrimSE);
        var sources = ScriptCompiler.Sources(workspace);
        var problems = PluginVerifier.Verify(plugin, sources.Select(ScriptSource.Read).ToDictionary(s => s.Name, StringComparer.OrdinalIgnoreCase))
            .Concat(MaskCatalog.All.SelectMany(m => GlassVerifier.Verify(m.Name, File.ReadAllBytes(workspace.GlassPath(m)))))
            .Concat(sources.SelectMany(s => ScriptRules.Verify(Path.GetFileName(s), File.ReadAllText(s))))
            .Concat(ScriptCompiler.Foreign(workspace).Select(s => $"{Relative(s)} : script étranger au mod"))
            .Concat(File.ReadAllBytes(workspace.SequencePath).SequenceEqual(PluginBuilder.Sequence(plugin)) ? [] : [$"{Relative(workspace.SequencePath)} : quêtes de départ inexactes"])
            .Concat(sources.Where(IsStale).Select(s => $"{Path.GetFileName(s)} : modifié depuis sa compilation"))
            .ToList();
        foreach (var problem in problems)
        {
            Log.Error(problem);
        }

        if (problems.Count > 0)
        {
            return 1;
        }

        Log.Ok($"{plugin.EnumerateMajorRecords().Count()} records, aucun du jeu modifié ; {MaskCatalog.All.Count} meshes ; {sources.Count} scripts");
        return 0;
    }

    public int Package()
    {
        if (Verify() != 0)
        {
            return 1;
        }

        Log.Step("Archive");
        var (path, sha256) = ReleasePackager.Package(workspace, ModVersion.Current);
        Log.Ok($"{Relative(path)} (SHA-256 {sha256.ToLowerInvariant()})");
        return 0;
    }

    public int Deploy()
    {
        if (Verify() != 0)
        {
            return 1;
        }

        Log.Step("Dépôt dans MO2");
        var (folder, written) = Mo2Deployer.Deploy(workspace, arguments.Mods);
        Log.Ok($"{folder} : {written} fichier(s) écrit(s)");
        Log.Info($"Reste à activer « {Workspace.ModName} » dans MO2.");
        return 0;
    }

    /// <summary>Prints the version and nothing else.</summary>
    public static int Version()
    {
        Console.WriteLine(ModVersion.Current);
        return 0;
    }

    // The build copies a source next to its script once compiled. Line endings may differ after a checkout.
    private bool IsStale(string source)
    {
        var compiled = Path.Combine(workspace.ScriptSourcesDirectory, Path.GetFileName(source));
        return !File.Exists(compiled) || !File.ReadLines(source).SequenceEqual(File.ReadLines(compiled), StringComparer.Ordinal);
    }

    private string Relative(string path) => Path.GetRelativePath(workspace.RepoRoot, path);
}
