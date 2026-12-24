using MaskPlaceholders.Meshes;
using nifly;

namespace MaskPlaceholders.Verification;

/// <summary>Reads a glass mesh back: one see-through shape without a colour, at the place of the mask, and nothing that could move it or stop a click.</summary>
internal static class GlassVerifier
{
    /// <summary>All that a bare shape is made of. No collision, no controller, no behaviour.</summary>
    private static readonly HashSet<string> Known =
    [
        "BSFadeNode", "NiNode", "BSTriShape", "BSLightingShaderProperty", "BSShaderTextureSet", "NiAlphaProperty",
    ];

    public static IReadOnlyList<string> Verify(string name, byte[] mesh)
    {
        using var nif = new NifFile(new vectoruchar(mesh));
        var problems = new List<string>();
        void Check(bool condition, string problem)
        {
            if (!condition)
            {
                problems.Add($"{name} : {problem}");
            }
        }

        var header = nif.GetHeader();
        var blocks = GlassMesh.Blocks(header).ToList();
        Check(nif.IsValid() && !nif.HasUnknown(), "mesh illisible");

        // A collision would take the click meant for the bust. A forgotten animation crashes the game, and the libraries that read meshes do not notice.
        var names = blocks.Select(b => b.GetBlockName()).Distinct().ToList();
        Check(!names.Any(n => n.StartsWith("bhk", StringComparison.Ordinal)), "a une collision, qui prendrait le clic du buste");
        var foreign = names.Except(Known).ToList();
        Check(foreign.Count == 0, $"blocs inattendus : {string.Join(", ", foreign)}");
        Check(blocks.OfType<NiAVObject>().All(b => b.collisionRef.IsEmpty() && b.controllerRef.IsEmpty() && IsAtRest(b)), "n'est pas à la place du masque, ou peut en bouger");

        var shapes = nif.GetShapes().ToList();
        Check(shapes.Count == 1, $"{shapes.Count} formes au lieu d'une");
        foreach (var shape in shapes)
        {
            var shader = header.GetBlockById(header.GetBlockID(nif.GetShader(shape))) as BSLightingShaderProperty;
            Check(shader is not null && Math.Abs(shader.alpha - GlassMesh.Opacity) < 0.001f, $"{shape.name.get()} n'est pas transparent");
            Check(nif.GetAlphaProperty(shape)?.flags == GlassMesh.Blended, $"{shape.name.get()} n'est pas mélangé au fond");
            Check(nif.GetTexturePathByIndex(shape, 1).Length > 0, $"{shape.name.get()} a perdu son relief");
            Check(shader is not null && IsColourless(nif, shape, shader), $"{shape.name.get()} garde les couleurs du masque");
        }

        for (uint id = 0; id < blocks.Count; id++)
        {
            using var links = new setNiRef();
            blocks[(int)id].GetChildRefs(links);
            blocks[(int)id].GetPtrs(links);
            Check(links.All(l => l.IsEmpty() || l.index < blocks.Count), $"bloc {id} lié à un bloc absent");
        }

        return problems;
    }

    private static bool IsAtRest(NiAVObject block)
    {
        using var place = block.GetTransformToParent();
        return place.translation.x == 0 && place.translation.y == 0 && place.translation.z == 0 && place.scale == 1;
    }

    /// <summary>The picture, the colours painted on the shape and the shine: each of the three can bring the metal back.</summary>
    private static bool IsColourless(NifFile nif, NiShape shape, BSLightingShaderProperty shader)
    {
        var picture = nif.GetTexturePathByIndex(shape, 0);
        var isTinted = shape.HasVertexColors() && (shader.shaderFlags2 & GlassMesh.VertexColours) != 0;
        var isPlain = !shape.HasVertexColors() && (shader.shaderFlags2 & GlassMesh.VertexColours) == 0;
        var shine = shader.specularColor;
        return shine.x == shine.y && shine.y == shine.z
            && ((isPlain && picture.Equals(GlassMesh.SteelFace, StringComparison.OrdinalIgnoreCase))
                || (isTinted && picture.Equals(GlassMesh.GoldenFace, StringComparison.OrdinalIgnoreCase) && IsUngilded(nif, shape)));
    }

    private static bool IsUngilded(NifFile nif, NiShape shape)
    {
        using var colours = new vectorColor4();
        return nif.GetColorsForShape(shape, colours) && colours.All(GlassMesh.IsUngilded);
    }
}
