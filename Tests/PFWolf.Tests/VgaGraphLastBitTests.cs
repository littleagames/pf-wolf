using PFWolf.Assets;
using PFWolf.Loaders;

namespace PFWolf.Tests;

/// <summary>
/// STRUCTPIC and TILE8 are expanded until their data runs out, and the last bit can finish a byte
/// (haphazard's 36-tile TILE8 came out one byte short and was left out). The files are made here
/// with a dictionary where every code is 8 bits, so every chunk ends that way.
/// </summary>
public class VgaGraphLastBitTests
{
    private string _folder = null!;

    [SetUp]
    public void CreateFolder() => _folder = Directory.CreateTempSubdirectory("pfwolf-vga-").FullName;

    [TearDown]
    public void DeleteFolder() => Directory.Delete(_folder, recursive: true);

    [Test]
    public void A_Chunk_Whose_Last_Bit_Finishes_A_Byte_Keeps_That_Byte()
    {
        // Arrange: STRUCTPIC with one 8x8 pic, the pic, and two tiles
        var pic = Enumerable.Range(0, 64).Select(i => (byte)i).ToArray();
        var tiles = Enumerable.Range(100, 128).Select(i => (byte)i).ToArray();
        byte[][] chunks =
        [
            [.. BitConverter.GetBytes(4), .. Encode([8, 0, 8, 0])],
            [.. BitConverter.GetBytes(64), .. Encode(pic)],
            Encode(tiles), // no size longword
        ];
        var warnings = new List<string>();

        // Act
        var assets = Load(chunks).GetAssets(["STRUCTPIC", "P0", "Tile8"], warnings.Add);

        // Assert
        Assert.That(warnings, Is.Empty);
        Assert.That(assets["p0"], Is.InstanceOf<GraphicAsset>());
        Assert.That(assets["tile8"].RawData, Has.Length.EqualTo(128));
        Assert.That(assets["tile8"].RawData[^1], Is.EqualTo(tiles[^1]));
    }

    private Wolf3dVgaFileLoader Load(byte[][] chunks)
    {
        var head = new List<byte>();
        int offset = 0;
        foreach (var length in chunks.Select(chunk => chunk.Length).Append(0))
        {
            head.AddRange(BitConverter.GetBytes(offset)[..3]);
            offset += length;
        }
        return new Wolf3dVgaFileLoader(Save("VGAHEAD", head.ToArray()), Save("VGAGRAPH", chunks.SelectMany(chunk => chunk).ToArray()),
            Save("VGADICT", Dictionary()), numFonts: 0);
    }

    private string Save(string name, byte[] data)
    {
        var path = Path.Combine(_folder, name);
        File.WriteAllBytes(path, data);
        return path;
    }

    // A full binary tree: node 254 is the head, and each byte's code is its own bits, highest first
    private static byte[] Dictionary()
    {
        var nodes = new ushort[255 * 2];
        for (int node = 1; node <= 255; node++)
        {
            nodes[(255 - node) * 2] = Child(node * 2);
            nodes[(255 - node) * 2 + 1] = Child(node * 2 + 1);
        }
        return nodes.SelectMany(BitConverter.GetBytes).ToArray();

        static ushort Child(int node) => (ushort)(node < 256 ? 256 + (255 - node) : node - 256);
    }

    // The file's bits are read lowest first, so each byte is its code mirrored
    private static byte[] Encode(byte[] data)
        => data.Select(value => (byte)Enumerable.Range(0, 8).Sum(bit => ((value >> bit) & 1) << (7 - bit))).ToArray();
}
