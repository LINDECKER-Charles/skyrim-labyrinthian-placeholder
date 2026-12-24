using MaskPlaceholders.Meshes;
using MaskPlaceholders.Verification;
using nifly;

namespace MaskPlaceholders.Tests;

public class GlassTests
{
    private const string Copper = @"textures\copper.dds", Normal = @"textures\mask_n.dds";

    /// <summary>A bust as the game makes them: the stone, the mask that waits off its face, a flag, a collision, a shape for the mist.</summary>
    private static byte[] Bust(string picture = Copper, float waitingZ = GlassMesh.WaitingZ, ushort? alphaFlags = null)
    {
        using var nif = new NifFile();
        nif.CreateNamedBSFadeNode(NiVersion.getSSE(), "Bust");
        var (header, root) = (nif.GetHeader(), nif.GetRootNode());
        using var rest = new MatTransform();
        using var waiting = new MatTransform { translation = new Vector3(0, GlassMesh.WaitingY, waitingZ) };
        var stone = nif.AddNode(GlassMesh.BustNode, rest);
        var mask = nif.AddNode(GlassMesh.MaskNode, waiting);
        AddShape(nif, stone, "Bust01:0", @"textures\stone.dds");
        AddShape(nif, mask, "Mask01:0", picture);
        if (alphaFlags is { } flags)
        {
            using var alpha = new NiAlphaProperty { flags = flags };
            nif.GetShapes().Single(s => s.name.get() == "Mask01:0").SetAlphaPropertyRef(header.AddBlock(alpha.Clone()));
        }

        using var bsx = new BSXFlags { name = new NiStringRef("BSX"), integerData = 0x8B };
        root.extraDataRefs.AddBlockRef(header.AddBlock(bsx.Clone()));
        using var hull = new bhkConvexVerticesShape { radius = 0.05f };
        using var body = new bhkRigidBody { shapeRef = new NiBlockRefbhkShape(header.AddBlock(hull.Clone())) };
        using var collision = new bhkCollisionObject { flags = 129 };
        collision.bodyRef.index = header.AddBlock(body.Clone());
        collision.targetRef.index = header.GetBlockID(stone);
        stone.collisionRef.index = header.AddBlock(collision.Clone());
        return Save(nif);
    }

    private static void AddShape(NifFile nif, NiNode parent, string name, string picture)
    {
        using var corners = new vectorVector3([new(0, 0, 0), new(10, 0, 0), new(0, 10, 0)]);
        using var normals = new vectorVector3([new(0, 0, 1), new(0, 0, 1), new(0, 0, 1)]);
        using var faces = new vectorTriangle([new(0, 1, 2)]);
        using var uvs = new vectorVector2([new(0, 0), new(1, 0), new(0, 1)]);
        var shape = nif.CreateShapeFromData(name, corners, faces, uvs, normals);
        nif.SetParentNode(shape, parent);
        nif.SetTextureSlot(shape, picture, 0);
        nif.SetTextureSlot(shape, Normal, 1);
        Shader(nif, shape).specularColor = new Vector3(0.96f, 0.86f, 0.55f);
    }

    private static BSLightingShaderProperty Shader(NifFile nif, NiShape shape) =>
        (BSLightingShaderProperty)nif.GetHeader().GetBlockById(nif.GetHeader().GetBlockID(nif.GetShader(shape)));

    private static byte[] Save(NifFile nif)
    {
        using var temp = new TempDirectory();
        var path = Path.Combine(temp.Dir(), "bust.nif");
        Assert.Equal(0, nif.Save(path));
        return File.ReadAllBytes(path);
    }

    private static IReadOnlyList<string> Changed(Action<NifFile, NiShape> change, string picture = Copper)
    {
        using var nif = new NifFile(new vectoruchar(GlassMesh.Make(Bust(picture))));
        change(nif, Assert.Single(nif.GetShapes()));
        return GlassVerifier.Verify("glass", Save(nif));
    }

    [Fact]
    public void A_bust_is_not_glass() => Assert.NotEmpty(GlassVerifier.Verify("bust", Bust()));

    [Theory]
    [InlineData(Copper, GlassMesh.SteelFace)]
    [InlineData(GlassMesh.GoldenFace, GlassMesh.GoldenFace)]
    public void Glass_is_the_mask_alone_with_its_relief_and_none_of_its_colours(string picture, string face)
    {
        var glass = GlassMesh.Make(Bust(picture));

        Assert.Empty(GlassVerifier.Verify("glass", glass));
        using var nif = new NifFile(new vectoruchar(glass));
        var shape = Assert.Single(nif.GetShapes());
        Assert.Equal("Mask01:0", shape.name.get());
        Assert.Equal(face, nif.GetTexturePathByIndex(shape, 0), ignoreCase: true);
        Assert.Equal(Normal, nif.GetTexturePathByIndex(shape, 1), ignoreCase: true);
    }

    /// <summary>It would stand between the crosshair and the bust.</summary>
    [Fact]
    public void A_collision_is_reported() => Assert.Contains(
        Changed((nif, _) =>
        {
            using var hull = new bhkConvexVerticesShape();
            using var body = new bhkRigidBody { shapeRef = new NiBlockRefbhkShape(nif.GetHeader().AddBlock(hull.Clone())) };
            using var collision = new bhkCollisionObject();
            collision.bodyRef.index = nif.GetHeader().AddBlock(body.Clone());
            nif.GetRootNode().collisionRef.index = nif.GetHeader().AddBlock(collision.Clone());
        }),
        p => p.Contains("collision", StringComparison.Ordinal));

    /// <summary>The game follows it whatever the flags say.</summary>
    [Fact]
    public void An_animation_left_behind_is_reported() => Assert.Contains(
        Changed((nif, shape) =>
        {
            using var clock = new BSLightingShaderPropertyFloatController();
            Shader(nif, shape).controllerRef.index = nif.GetHeader().AddBlock(clock.Clone());
        }),
        p => p.Contains("BSLightingShaderPropertyFloatController", StringComparison.Ordinal));

    [Fact]
    public void Glass_out_of_its_place_is_reported() => Assert.Contains("place du masque", Assert.Single(Changed((nif, shape) =>
    {
        using var aside = new MatTransform { translation = new Vector3(0, 1, 0) };
        nif.GetParentNode(shape).SetTransformToParent(aside);
    })), StringComparison.Ordinal);

    [Fact]
    public void A_picture_left_behind_is_reported() => AssertColour(Changed((nif, shape) => nif.SetTextureSlot(shape, Copper, 0)));

    [Fact]
    public void A_golden_shine_left_behind_is_reported() => AssertColour(Changed((nif, shape) => Shader(nif, shape).specularColor = new Vector3(0.96f, 0.86f, 0.55f)));

    [Fact]
    public void Gold_left_on_the_face_of_konahrik_is_reported() => AssertColour(Changed(
        (nif, shape) =>
        {
            using var white = new Color4(1, 1, 1, 1);
            using var colours = new vectorColor4(Enumerable.Repeat(white, shape.GetNumVertices()));
            nif.SetColorsForShape(shape, colours);
        },
        GlassMesh.GoldenFace));

    private static void AssertColour(IReadOnlyList<string> problems) => Assert.Contains("couleurs", Assert.Single(problems), StringComparison.Ordinal);

    /// <summary>The place of the glass comes from the one where the mask waits: if that changes, nobody knows where the face is.</summary>
    [Fact]
    public void A_mask_that_waits_elsewhere_is_refused() => Assert.Throws<BuildException>(() => GlassMesh.Make(Bust(waitingZ: 0)));

    /// <summary>The holes of the picture would show as a pane.</summary>
    [Fact]
    public void A_mask_cut_out_by_its_picture_is_refused() => Assert.Throws<BuildException>(() => GlassMesh.Make(Bust(alphaFlags: 0x12EC)));
}
