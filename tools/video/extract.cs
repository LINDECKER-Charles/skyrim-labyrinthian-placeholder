#:package Mutagen.Bethesda.Skyrim
#:property PublishAot=false
#:property TreatWarningsAsErrors=false

// Copies from the archives of the game what the film borrows besides the room: letters, message box, music, sounds, and
// the animation of the altar, which verify.py compares with film.py.
// Everything goes to work/video/game/.
//   dotnet run tools/video/extract.cs -- <folder of the game> <folder of the repository>
using Mutagen.Bethesda;
using Mutagen.Bethesda.Archives;

string[] archives = ["Skyrim - Interface.bsa", "Skyrim - Sounds.bsa", "Skyrim - Animations.bsa"];
string[] wanted =
[
    "interface/fonts_en.swf", "interface/hudmenu.swf", "interface/messagebox.swf", "interface/exported/e.png.dds",
    "music/reveal/mus_reveal_04.xwm", "sound/fx/ambt/ambt_interiorgeneric_01_lp.wav",
    "sound/fx/ui/", "sound/fx/itm/generic/down/", "sound/fx/drs/labyrinthian/drs_stone_labyrinthian_open.wav",
    "meshes/clutter/dragonpriestmaskaltar/altar/animations/open.hkx",
];
var output = Path.Combine(args[1], "work", "video", "game");
var found = new HashSet<string>();
foreach (var file in archives.SelectMany(a => Archive.CreateReader(GameRelease.SkyrimSE, Path.Combine(args[0], "Data", a)).Files))
{
    var path = file.Path.ToString().Replace('\\', '/').ToLowerInvariant();
    if (wanted.FirstOrDefault(path.StartsWith) is { } start)
    {
        var target = Path.Combine(output, path);
        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        File.WriteAllBytes(target, file.GetBytes());
        found.Add(start);
    }
}

var missing = wanted.Except(found).ToList();
Console.WriteLine($"{Directory.EnumerateFiles(output, "*", SearchOption.AllDirectories).Count()} files, missing: {(missing.Count == 0 ? "none" : string.Join(", ", missing))}");
return missing.Count == 0 ? 0 : 1;
