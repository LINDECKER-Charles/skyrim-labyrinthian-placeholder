namespace MaskPlaceholders.Deployment;

/// <summary>What the tool needs of a Mod Organizer 2 instance, read from its <c>ModOrganizer.ini</c>.</summary>
internal sealed record Mo2Instance(string GameName, string GamePath, string ModsDirectory)
{
    public const string IniFileName = "ModOrganizer.ini";
    private const string BaseDirToken = "%BASE_DIR%";

    /// <summary>What every global instance that manages the game agrees on. Null when there is none, or a choice to make.</summary>
    public static string? Agreed(string gameName, Func<Mo2Instance, string> path)
    {
        var answers = FindGlobalInstanceInis(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData))
            .Select(Load)
            .Where(i => i.GameName.StartsWith(gameName, StringComparison.OrdinalIgnoreCase))
            .Select(path)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        return answers.Count == 1 ? answers[0] : null;
    }

    public static Mo2Instance Load(string iniPath)
    {
        var ini = QtIni.Load(iniPath);
        var instanceDirectory = Path.GetDirectoryName(Path.GetFullPath(iniPath))
            ?? throw new BuildException($"Dossier d'instance MO2 introuvable pour {iniPath}.");
        var gamePath = ini.Get("General", "gamePath")
            ?? throw new BuildException($"Clé [General] gamePath absente de {iniPath}.");
        var baseDirectory = NormalizePath(ini.Get("Settings", "base_directory") ?? instanceDirectory);
        var mods = ini.Get("Settings", "mod_directory") ?? Path.Combine(BaseDirToken, "mods");

        return new Mo2Instance(
            GameName: ini.Get("General", "gameName") ?? string.Empty,
            GamePath: NormalizePath(gamePath),
            ModsDirectory: NormalizePath(mods.Replace(BaseDirToken, baseDirectory, StringComparison.OrdinalIgnoreCase)));
    }

    /// <summary>Global instances live in <c>%LOCALAPPDATA%\ModOrganizer\&lt;instance&gt;\ModOrganizer.ini</c>.</summary>
    public static IReadOnlyList<string> FindGlobalInstanceInis(string localAppDataPath)
    {
        var root = Path.Combine(localAppDataPath, "ModOrganizer");
        if (!Directory.Exists(root))
        {
            return [];
        }

        return Directory.EnumerateDirectories(root)
            .Select(dir => Path.Combine(dir, IniFileName))
            .Where(File.Exists)
            .ToList();
    }

    private static string NormalizePath(string path) =>
        Path.GetFullPath(path.Replace('/', Path.DirectorySeparatorChar)).TrimEnd(Path.DirectorySeparatorChar);
}
