using nifly;

namespace MaskPlaceholders.Meshes;

/// <summary>
/// Turns the mask that a bust of the base game shows into its glass twin: same shape and same face, see-through and
/// without a colour of its own, with the reflections of the glass of the game and a faint cold light. Nothing moves it,
/// and it has no collision at all: a click goes through it, to the bust.
/// </summary>
internal static class GlassMesh
{
    /// <summary>Share of what is behind that stays hidden.</summary>
    public const float Opacity = 0.22f;

    /// <summary>
    /// The mesh is almost flat: the face is on the picture. The eight masks are the same one in eight metals, and steel is
    /// the only one without a colour. All of them take it: a mask in glass must not pass for the real one.
    /// </summary>
    public const string SteelFace = @"textures\armor\dragonpriesthelm\Helmet_Steel.dds";

    /// <summary>Konahrik has a face of his own, in gold only.</summary>
    public const string GoldenFace = @"textures\armor\dragonpriesthelm\DragonPriestHelmUltra.dds";

    /// <summary>Takes the gold out of a picture: what is left is the grey of steel, a little on the blue side.</summary>
    private const float UngildedRed = 0.55f, UngildedGreen = 0.7f, UngildedBlue = 1f;

    /// <summary>Reflections of the alchemy glass, over the whole shape.</summary>
    public const string Reflection = @"textures\cubemaps\ShinyGlass_e.dds", ReflectionMask = @"textures\White_em.dds";

    private const float ReflectionStrength = 3f;

    /// <summary>The sanctuary is dark: without a light of its own, the glass would not be seen on its bust.</summary>
    private const float LightRed = 0.55f, LightGreen = 0.75f, LightBlue = 1f, Light = 1f;

    public const uint EnvironmentMap = 1;

    /// <summary>Blended by opacity.</summary>
    public const ushort Blended = 0x10ED;
    private const ushort Cut = 0x0200;

    /// <summary>The colours painted on the shape itself, as much as in the pictures.</summary>
    public const uint VertexColours = 1 << 5;

    private const uint Specular = 1, EnvironmentMapping = 1 << 7, ReceiveShadows = 1 << 8, OwnEmit = 1 << 22, RemappableTextures = 1 << 25, ZBufferTest = 1u << 31;
    private const uint ZBufferWrite = 1, DoubleSided = 1 << 4, EnvironmentMapLightFade = 1 << 15;
    private const uint ColourSlot = 0, NormalSlot = 1, ReflectionSlot = 4, MaskSlot = 5, TextureSlots = 9;

    /// <summary>Nodes of the bust: the mask, and the stone that stays with the game.</summary>
    public const string MaskNode = "Mask01", BustNode = "Bust01";

    /// <summary>
    /// Until it is placed, the mask of the game waits hidden, a little off the face. The animation that shows it brings its
    /// node to zero: this is where the glass belongs.
    /// </summary>
    public const float WaitingY = 1.133f, WaitingZ = -1.521f;

    /// <param name="bust">Mesh of a bust of the altar, with its mask.</param>
    public static byte[] Make(byte[] bust)
    {
        using var nif = new NifFile(new vectoruchar(bust));
        KeepMask(nif);
        foreach (var shape in nif.GetShapes())
        {
            MakeGlass(nif, shape);
        }

        RemoveOrphans(nif.GetHeader());
        return Save(nif);
    }

    private static void KeepMask(NifFile nif)
    {
        var header = nif.GetHeader();
        var mask = Node(nif, MaskNode);
        foreach (var shape in nif.GetShapes().Where(s => nif.GetParentNode(s)?.name.get() != MaskNode).ToList())
        {
            nif.DeleteShape(shape);
        }

        if (nif.GetShapes().Count != 1)
        {
            throw new BuildException($"{nif.GetShapes().Count} formes sous {MaskNode} : une seule attendue.");
        }

        using var place = mask.GetTransformToParent();
        if (!Near(place.translation.x, 0) || !Near(place.translation.y, WaitingY) || !Near(place.translation.z, WaitingZ))
        {
            throw new BuildException($"{MaskNode} : position d'attente inattendue, la place du masque n'est plus certaine.");
        }

        using var worn = new MatTransform();
        mask.SetTransformToParent(worn);

        // The behaviour of the bust, its animations, its flags and its collision: a bust without them is a bare shape.
        using var stone = Node(nif, BustNode);
        header.DeleteBlock(header.GetBlockID(stone));
        foreach (var block in Blocks(header).OfType<NiAVObject>())
        {
            block.controllerRef.Clear();
            block.collisionRef.Clear();
            block.extraDataRefs.Clear();
        }
    }

    private static NiNode Node(NifFile nif, string name) =>
        Blocks(nif.GetHeader()).OfType<NiNode>().FirstOrDefault(n => n.name.get() == name) ?? throw new BuildException($"{name} absent du buste.");

    private static bool Near(float one, float other) => Math.Abs(one - other) < 0.01f;

    private static void MakeGlass(NifFile nif, NiShape shape)
    {
        if (nif.GetHeader().GetBlockById(nif.GetHeader().GetBlockID(nif.GetShader(shape))) is not BSLightingShaderProperty shader)
        {
            throw new BuildException($"{shape.name.get()} : matériau inattendu, seul un matériau éclairé peut devenir du verre.");
        }

        if (nif.GetAlphaProperty(shape) is { } known && (known.flags & Cut) != 0)
        {
            throw new BuildException($"{shape.name.get()} : forme découpée par son image, le verre en montrerait le contour entier.");
        }

        var isGolden = nif.GetTexturePathByIndex(shape, ColourSlot).Equals(GoldenFace, StringComparison.OrdinalIgnoreCase);
        shader.controllerRef.Clear();
        shader.SetShaderType(EnvironmentMap);
        shader.shaderFlags1 = Specular | EnvironmentMapping | ReceiveShadows | OwnEmit | RemappableTextures | ZBufferTest;
        shader.shaderFlags2 = (shader.shaderFlags2 & DoubleSided) | ZBufferWrite | EnvironmentMapLightFade;
        shader.alpha = Opacity;
        shader.environmentMapScale = ReflectionStrength;
        shader.emissiveColor = new Vector3(LightRed, LightGreen, LightBlue);
        shader.emissiveMultiple = Light;
        shader.specularColor = new Vector3(1, 1, 1);
        shader.specularStrength = 1;

        for (uint slot = 0; slot < TextureSlots; slot++)
        {
            if (slot != NormalSlot)
            {
                nif.SetTextureSlot(shape, string.Empty, slot);
            }
        }

        nif.SetTextureSlot(shape, isGolden ? GoldenFace : SteelFace, ColourSlot);
        nif.SetTextureSlot(shape, Reflection, ReflectionSlot);
        nif.SetTextureSlot(shape, ReflectionMask, MaskSlot);
        shape.SetVertexColors(isGolden);
        if (isGolden)
        {
            Ungild(nif, shape, shader);
        }

        using var alpha = new NiAlphaProperty { flags = Blended, threshold = 0 };
        shape.SetAlphaPropertyRef(nif.GetHeader().AddBlock(alpha.Clone()));
    }

    private static void Ungild(NifFile nif, NiShape shape, BSLightingShaderProperty shader)
    {
        using var tint = new Color4(UngildedRed, UngildedGreen, UngildedBlue, 1);
        using var colours = new vectorColor4(Enumerable.Repeat(tint, shape.GetNumVertices()));
        nif.SetColorsForShape(shape, colours);
        shader.shaderFlags2 |= VertexColours;
    }

    /// <summary>The mesh keeps its colours in bytes.</summary>
    public static bool IsUngilded(Color4 colour) => Near(colour.r, UngildedRed) && Near(colour.g, UngildedGreen) && Near(colour.b, UngildedBlue);

    public static IEnumerable<NiObject> Blocks(NiHeader header) => Enumerable.Range(0, (int)header.GetNumBlocks()).Select(i => header.GetBlockById((uint)i));

    /// <summary>What nothing refers to any more: the animations, the collision, the stone.</summary>
    private static void RemoveOrphans(NiHeader header)
    {
        for (var again = true; again;)
        {
            again = false;
            for (var id = header.GetNumBlocks() - 1; id > 0; id--)
            {
                if (!header.IsBlockReferenced(id, false))
                {
                    header.DeleteBlock(id);
                    again = true;
                }
            }
        }
    }

    /// <summary>The library only writes to a file.</summary>
    private static byte[] Save(NifFile nif)
    {
        var path = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        try
        {
            return nif.Save(path) == 0 ? File.ReadAllBytes(path) : throw new BuildException("Écriture du mesh en verre impossible.");
        }
        finally
        {
            File.Delete(path);
        }
    }
}
