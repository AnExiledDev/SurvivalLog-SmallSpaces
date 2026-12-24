using System.IO.Compression;
using System.Numerics;
using SmallSpaces.Core;
using Xunit;

namespace SmallSpaces.Tests;

public class ModelFileTests
{
    private static byte[] Asset(string name) => File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "assets", name));

    public static IEnumerable<object[]> Parts => PieceRows.All.Select(kind => new object[] { kind.Part });

    private static readonly Dictionary<string, Model> Models = PieceRows.All.ToDictionary(kind => kind.Part, kind => Glb.Read(Asset(kind.ModelFile), PieceParts.Movers(kind)));

    private static PieceKind Kind(string part) => PieceRows.All.Single(kind => kind.Part == part);

    private static HashSet<string> MaterialsIn(string part) => Models[part].Parts.SelectMany(p => p.Meshes).Select(mesh => Models[part].Materials[mesh.Material].Name).ToHashSet();

    // The mod moves and lights parts by name, so a renamed one would stop the animation without a word.
    [Theory]
    [MemberData(nameof(Parts))]
    public void EveryPartTheModMovesIsInTheModel(string part)
    {
        Assert.All(PieceParts.MoversOf(Kind(part)), name => Assert.NotEmpty(Models[part].Parts.Single(p => p.Name == name).Meshes));
    }

    [Theory]
    [InlineData("MiniFridge", PieceParts.Painted, PieceParts.Lamp, PieceParts.Glass)]
    [InlineData("Armchair", PieceParts.Painted)]
    [InlineData("SlimWasher", PieceParts.Painted, PieceParts.Led, PieceParts.Glass)]
    [InlineData("CornerShelf", PieceParts.Painted)]
    [InlineData("WallCabinet", PieceParts.Painted)]
    public void EveryMaterialTheModLooksForIsUsed(string part, params string[] names)
    {
        Assert.Superset(names.ToHashSet(), MaterialsIn(part));
    }

    // A small spot is a metre square. The wall cabinet hangs with its back on the wall and may be a hair wider.
    [Theory]
    [InlineData("MiniFridge", 1f)]
    [InlineData("Armchair", 1f)]
    [InlineData("SlimWasher", 1f)]
    [InlineData("CornerShelf", 1f)]
    [InlineData("WallCabinet", 1.05f)]
    public void ThePieceFitsItsSpotAndStandsOnTheFloor(string part, float widest)
    {
        var (min, max) = Models[part].Bounds();

        Assert.InRange(min.Y, -0.01f, 0.01f);
        Assert.InRange(max.X - min.X, 0.5f, widest);
        Assert.InRange(max.Z - min.Z, 0.3f, 1f);
        Assert.InRange(Math.Abs(min.X + max.X) / 2f, 0f, 0.05f);
    }

    [Fact]
    public void TheCabinetsBackIsOnTheWallAndTheRestInFrontOfIt()
    {
        var (min, max) = Models["WallCabinet"].Bounds();

        Assert.InRange(max.Z, -0.005f, 0.005f);
        Assert.InRange(min.Z, -0.4f, -0.3f);
    }

    // A door turns about its part's pivot, so a hinge has to be at the door's edge or the door swings through the piece.
    [Theory]
    [InlineData("MiniFridge")]
    [InlineData("WallCabinet")]
    public void EachDoorHingesAtItsEdge(string part)
    {
        Assert.All(PieceParts.Doors(Kind(part)), door =>
        {
            var xs = Models[part].Parts.Single(p => p.Name == door.Part).Meshes.SelectMany(mesh => mesh.Positions).Select(position => position.X).ToList();
            var width = xs.Max() - xs.Min();

            Assert.True(Math.Min(Math.Abs(xs.Min()), Math.Abs(xs.Max())) < width * 0.1f, $"{door.Part} runs from {xs.Min()} to {xs.Max()} about its hinge");
        });
    }

    [Theory]
    [MemberData(nameof(Parts))]
    public void EveryMeshIsWholeAndPointsAtARealMaterial(string part)
    {
        var model = Models[part];

        Assert.InRange(model.TriangleCount, 3000, 19000);

        foreach (var mesh in model.Parts.SelectMany(p => p.Meshes))
        {
            Assert.InRange(mesh.Material, 0, model.Materials.Count - 1);
            Assert.Equal(mesh.Positions.Length, mesh.Normals.Length);
            Assert.Equal(mesh.Positions.Length, mesh.Uvs.Length);
            Assert.Equal(0, mesh.Triangles.Length % 3);
            Assert.All(mesh.Triangles, index => Assert.InRange(index, 0, mesh.Positions.Length - 1));
        }
    }

    [Theory]
    [MemberData(nameof(Parts))]
    public void EveryPictureThePieceIsPaintedWithIsThere(string part)
    {
        Assert.All(new[] { "D", "M1", "N", "dyed_D", "dye_mask" }, map => Assert.Equal(new byte[] { 0xFF, 0xD8 }, Asset($"{part}_{map}.jpg").Take(2)));
    }

    // The game's icons are 512 by 512, and the picture has to end before the edge or the piece looks cut off.
    [Theory]
    [MemberData(nameof(Parts))]
    public void TheIconIsFullSizeAndNothingIsCutOff(string part)
    {
        var icon = Png.Decode(Asset(Kind(part).IconFile));
        var mask = Png.Decode(Asset(Kind(part).IconMaskFile));

        Assert.Equal((512, 512), (icon.Width, icon.Height));
        Assert.Equal((512, 512), (mask.Width, mask.Height));

        for (var i = 0; i < 512; i++)
            Assert.All(new[] { i, 511 * 512 + i, i * 512, i * 512 + 511 }, p => Assert.Equal(0, icon.Rgba[p * 4 + 3]));
    }

    // Unity's axes mirror glTF's left to right, so a point on glTF's +X lands on Unity's -X.
    [Fact]
    public void ModelSpaceIsMirroredIntoUnitysHandedness()
    {
        Assert.Equal(new Vector3(-1, 2, 3), Glb.ToUnity(new Vector3(1, 2, 3)));
    }

    [Fact]
    public void ANonGlbFileIsRefused()
    {
        Assert.Throws<FormatException>(() => Glb.Read(new byte[40], PieceParts.Movers(PieceRows.Armchair)));
    }

    // A 3x2 picture whose rows use filters 1 (left), 2 (up), so the decoder must undo each against the right neighbour.
    [Fact]
    public void FilteredRowsDecodeToTheOriginalPixels()
    {
        var expected = new byte[]
        {
            10, 20, 30, 255, 15, 25, 35, 255, 20, 30, 40, 128,
            11, 21, 31, 255, 16, 26, 36, 254, 25, 35, 45, 120,
        };
        var raw = new List<byte> { 1 };

        for (var x = 0; x < 12; x++) raw.Add((byte)(expected[x] - (x >= 4 ? expected[x - 4] : 0)));

        raw.Add(2);

        for (var x = 0; x < 12; x++) raw.Add((byte)(expected[12 + x] - expected[x]));

        var picture = Png.Decode(MakePng(3, 2, raw.ToArray()));

        Assert.Equal(expected, picture.Rgba);
    }

    [Fact]
    public void AnInterlacedPngIsRefused()
    {
        var png = MakePng(1, 1, new byte[] { 0, 1, 2, 3, 4 }, interlace: 1);

        Assert.Throws<FormatException>(() => Png.Decode(png));
    }

    private static byte[] MakePng(int width, int height, byte[] filteredRows, byte interlace = 0)
    {
        using var file = new MemoryStream();

        file.Write(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 });

        var header = new byte[13];

        BigEndian(header, 0, width);
        BigEndian(header, 4, height);
        header[8] = 8;
        header[9] = 6;
        header[12] = interlace;
        Chunk(file, "IHDR", header);

        using (var data = new MemoryStream())
        {
            using (var zlib = new ZLibStream(data, CompressionLevel.Optimal, leaveOpen: true)) zlib.Write(filteredRows);

            Chunk(file, "IDAT", data.ToArray());
        }

        Chunk(file, "IEND", Array.Empty<byte>());

        return file.ToArray();
    }

    // The decoder does not check chunk CRCs, so these are left zero.
    private static void Chunk(Stream file, string type, byte[] data)
    {
        var length = new byte[4];

        BigEndian(length, 0, data.Length);
        file.Write(length);
        file.Write(System.Text.Encoding.ASCII.GetBytes(type));
        file.Write(data);
        file.Write(new byte[4]);
    }

    private static void BigEndian(byte[] into, int at, int value)
    {
        into[at] = (byte)(value >> 24);
        into[at + 1] = (byte)(value >> 16);
        into[at + 2] = (byte)(value >> 8);
        into[at + 3] = (byte)value;
    }
}
