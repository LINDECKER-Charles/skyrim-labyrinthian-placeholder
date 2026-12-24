#:package Mutagen.Bethesda.Skyrim
#:property PublishAot=false
#:property TreatWarningsAsErrors=false

// Writes what the pictures need, read from the game and from the built mod: the sanctuary as Skyrim.esm furnishes it, its
// altar, the masks in glass and for real, with the meshes and the textures they name. Everything goes to work/visuals/.
//   dotnet run tools/visuals/export.cs -- <folder of the game> <folder of the repository>
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Archives;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Aspects;
using Mutagen.Bethesda.Skyrim;
using Noggog;

const uint Sanctuary = 0x081D5B, Altar = 0x081D64;
const int Disabled = 0x800;
var data = Path.Combine(args[0], "Data");
var mod = Path.Combine(args[1], "dist", "Dragon Priest Mask Placeholders");
var output = Path.Combine(args[1], "work", "visuals");

using var game = SkyrimMod.CreateFromBinaryOverlay(new ModPath(Path.Combine(data, "Skyrim.esm")), SkyrimRelease.SkyrimSE);
using var ours = SkyrimMod.CreateFromBinaryOverlay(new ModPath(Path.Combine(mod, "DragonPriestMaskPlaceholders.esp")), SkyrimRelease.SkyrimSE);
var forms = game.ToImmutableLinkCache();
var own = ours.ToImmutableLinkCache();
var cell = game.Cells.SelectMany(b => b.SubBlocks).SelectMany(s => s.Cells).Single(c => c.FormKey.ID == Sanctuary);
var placed = cell.Persistent.Concat(cell.Temporary).OfType<IPlacedObjectGetter>().ToDictionary(r => r.FormKey);

// The bust of the game stands where the glass of the mod does.
var masks = ours.EnumerateMajorRecords<IPlacedObjectGetter>()
    .Where(r => own.TryResolve<IStaticGetter>(r.Base.FormKey, out var glass) && glass.Model is not null)
    .Select(r =>
    {
        var glass = own.Resolve<IStaticGetter>(r.Base.FormKey);
        var name = Path.GetFileNameWithoutExtension(glass.Model!.File.GivenPath);
        var bust = placed.Values.Single(p => p.Placement is { } at && Near(at.Position, r.Placement!.Position) && Mesh(p)?.Contains("/bust/", StringComparison.Ordinal) == true);
        return new Mask(name, bust.FormKey.IDString(), Model(glass.Model)!, Mesh(bust)!, Position(r), Rotation(r), r.Scale ?? 1, own.Resolve<IMessageGetter>($"DPMP_{name}Hint").Description.String!);
    })
    .ToList();
var altar = Describe(placed.Values.Single(r => r.FormKey.ID == Altar))!;
var told = masks.Select(m => m.Id).Append(altar.Id).ToHashSet();
var objects = placed.Values.Where(IsShown).Select(Describe).OfType<Thing>().Where(t => !told.Contains(t.Id) && !IsDust(t)).ToList();

var ambient = cell.Lighting?.AmbientColor ?? System.Drawing.Color.Gray;
if (forms.TryResolve<ILightingTemplateGetter>(cell.LightingTemplate.FormKey, out var template) && cell.Lighting?.Inherits.HasFlag(CellLighting.Inherit.AmbientColor) != false)
{
    ambient = template.AmbientColor;
}

Directory.CreateDirectory(output);
File.WriteAllText(Path.Combine(output, "sanctuary.json"), JsonSerializer.Serialize(
    new { ambient = new[] { ambient.R, ambient.G, ambient.B }.Select(c => (int)c), objects, altar, masks },
    new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase, WriteIndented = true }));

var archives = Directory.EnumerateFiles(data, "Skyrim - *.bsa").SelectMany(a => Archive.CreateReader(GameRelease.SkyrimSE, a).Files)
    .GroupBy(f => Clean(f.Path.ToString())).ToDictionary(g => g.Key, g => g.First());
var textures = objects.SelectMany(o => o.Swaps ?? []).SelectMany(s => s.Maps).OfType<string>().ToHashSet();
var missing = new List<string>();
foreach (var mesh in objects.Append(altar).Select(o => o.Model).Concat(masks.SelectMany(m => new[] { m.Glass, m.Bust })).OfType<string>().Distinct())
{
    if (Copy(mesh) is { } bytes)
    {
        textures.UnionWith(TexturePath().Matches(Encoding.Latin1.GetString(bytes)).Select(m => Under("textures/", m.Value)!));
    }
}

foreach (var texture in textures)
{
    Copy(texture);
}

Console.WriteLine($"{objects.Count} objects, {masks.Count} masks, {textures.Count} textures, missing: {(missing.Count == 0 ? "none" : string.Join(", ", missing))}");
return 0;

bool IsShown(IPlacedObjectGetter reference)
{
    var parent = reference.EnableParent;
    if (parent is null || !placed.TryGetValue(parent.Reference.FormKey, out var marker))
    {
        return (reference.MajorRecordFlagsRaw & Disabled) == 0;
    }

    return IsShown(marker) != parent.Flags.HasFlag(EnableParent.Flag.SetEnableStateToOppositeOfParent);
}

Thing? Describe(IPlacedObjectGetter reference)
{
    if (reference.Placement is null || !forms.TryResolve<ISkyrimMajorRecordGetter>(reference.Base.FormKey, out var form))
    {
        return null;
    }

    var light = form is ILightGetter l ? new Lamp(l.Radius + (reference.Radius ?? 0), l.FadeValue, [l.Color.R, l.Color.G, l.Color.B]) : null;
    var model = (form as IModeledGetter)?.Model;
    var mesh = Model(model) is { } file && !Helper().IsMatch(file) ? file : null;
    var swaps = model?.AlternateTextures?.Select(s => new Swap(s.Name, Maps(s.NewTexture.FormKey))).ToList();
    return mesh is null && light is null ? null
        : new Thing(reference.FormKey.IDString(), form.EditorID ?? "", mesh, Position(reference), Rotation(reference), reference.Scale ?? 1, swaps, light);
}

string?[] Maps(FormKey set) => forms.TryResolve<ITextureSetGetter>(set, out var t)
    ? [Under("textures/", t.Diffuse?.GivenPath), Under("textures/", t.NormalOrGloss?.GivenPath)]
    : [];

byte[]? Copy(string path)
{
    var loose = Path.Combine(mod, path);
    var bytes = File.Exists(loose) ? File.ReadAllBytes(loose) : archives.TryGetValue(path, out var file) ? file.GetBytes() : null;
    if (bytes is null)
    {
        missing.Add(path);
        return null;
    }

    var target = Path.GetFullPath(Path.Combine(output, "data", path));
    if (!target.StartsWith(Path.GetFullPath(output), StringComparison.OrdinalIgnoreCase))
    {
        throw new InvalidOperationException($"path out of the work folder: {path}");
    }

    Directory.CreateDirectory(Path.GetDirectoryName(target)!);
    File.WriteAllBytes(target, bytes);
    return bytes;
}

static float[] Position(IPlacedObjectGetter r) => [r.Placement!.Position.X, r.Placement.Position.Y, r.Placement.Position.Z];

static float[] Rotation(IPlacedObjectGetter r) => [r.Placement!.Rotation.X, r.Placement.Rotation.Y, r.Placement.Rotation.Z];

static bool Near(P3Float one, P3Float other) => one.Distance(other) < 0.1f;

// Barely seen in game, but a renderer without the depth of the game makes solid beams of it.
static bool IsDust(Thing thing) => thing.EditorId.StartsWith("FXAmbBeamDust", StringComparison.Ordinal);

string? Mesh(IPlacedObjectGetter reference) => forms.TryResolve<ISkyrimMajorRecordGetter>(reference.Base.FormKey, out var form) ? Model((form as IModeledGetter)?.Model) : null;

static string? Model(IModelGetter? model) => Under("meshes/", model?.File.GivenPath);

static string Clean(string path) => path.Trim().Replace('\\', '/').ToLowerInvariant();

static string? Under(string root, string? path)
{
    if (string.IsNullOrWhiteSpace(path))
    {
        return null;
    }

    var clean = Clean(path);
    var at = clean.LastIndexOf(root, StringComparison.Ordinal);
    return at >= 0 ? clean[at..] : root + clean.TrimStart('/');
}

internal sealed record Lamp(float Radius, float Fade, int[] Color);

internal sealed record Swap(string Shape, string?[] Maps);

internal sealed record Thing(string Id, string EditorId, string? Model, float[] Position, float[] Rotation, float Scale, List<Swap>? Swaps, Lamp? Light);

internal sealed record Mask(string Name, string Id, string Glass, string Bust, float[] Position, float[] Rotation, float Scale, string Hint);

internal static partial class Program
{
    // Markers of the editor: never seen in game.
    [GeneratedRegex(@"(^|/)(marker|effects/fxcameraattach)|marker[^/]*\.nif$")]
    private static partial Regex Helper();

    [GeneratedRegex(@"[\x20-\x7e]{3,}?\.dds", RegexOptions.IgnoreCase)]
    private static partial Regex TexturePath();
}
