using System.Text;
using PFWolf.Assets;
using PFWolf.Loaders;

namespace PFWolf.Tests;

/// <summary>BMP files as wall textures, flats and pictures: 8-bit ones read by color number, others by color</summary>
public class GraphicDataLoaderTests
{
    private const byte Black = 0, Red = 1, Green = 2, Blue = 3, White = 4;

    private static readonly Palette GamePalette = new()
    {
        Colors = [new(0, 0, 0), new(252, 0, 0), new(0, 252, 0), new(0, 0, 252), new(252, 252, 252)]
    };

    // A 3x2 picture, none of its colors quite the palette's: blue, red, green over white, black, red
    private static readonly (byte R, byte G, byte B)[] TopRow = [(10, 20, 240), (230, 15, 5), (12, 200, 30)];
    private static readonly (byte R, byte G, byte B)[] BottomRow = [(240, 245, 235), (9, 8, 7), (200, 0, 20)];
    private static readonly byte[] Matched = [Blue, Red, Green, White, Black, Red];

    // A BMP with a 40-byte header (height negative: rows top to bottom), each row padded to 4
    // bytes. extra is what's between the header and the pixels: the palette, or the channel masks.
    private static byte[] Bmp(int width, int height, short bitsPerPixel, byte[][] rows, byte[]? extra = null, int compression = 0)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        int dataOffset = 54 + (extra?.Length ?? 0);
        int stride = (bitsPerPixel * width + 31) / 32 * 4;
        writer.Write(Encoding.ASCII.GetBytes("BM"));
        writer.Write(dataOffset + stride * rows.Length);
        writer.Write(0);
        writer.Write(dataOffset);
        writer.Write(40);
        writer.Write(width);
        writer.Write(height);
        writer.Write((short)1);
        writer.Write(bitsPerPixel);
        writer.Write(compression);
        writer.Write(stride * rows.Length);
        writer.Write(0);
        writer.Write(0);
        writer.Write(0);
        writer.Write(0);
        writer.Write(extra ?? []);
        foreach (var row in rows)
            writer.Write([.. row, .. new byte[stride - row.Length]]);
        writer.Flush();
        return stream.ToArray();
    }

    private static byte[] Rgb24((byte R, byte G, byte B)[] row) => row.SelectMany(color => new[] { color.B, color.G, color.R }).ToArray();

    private static byte[] Rgb32((byte R, byte G, byte B)[] row, byte last = 0) => row.SelectMany(color => new[] { color.B, color.G, color.R, last }).ToArray();

    private static GraphicAsset Load(byte[] file) => GraphicDataLoader.Load(new MemoryStream(file), GamePalette);

    private static void AssertMatched(GraphicAsset graphic)
    {
        Assert.That((graphic.Width, graphic.Height), Is.EqualTo((3, 2)));
        Assert.That(graphic.RawData, Is.EqualTo(Matched));
        Assert.That(graphic.OpacityMask, Is.Null, "none of it is see-through");
    }

    [Test]
    public void A_24_Bit_Bmp_Takes_The_Nearest_Palette_Colors()
        => AssertMatched(Load(Bmp(3, 2, 24, [Rgb24(BottomRow), Rgb24(TopRow)])));

    [Test]
    public void A_32_Bit_Bmp_Takes_The_Nearest_Palette_Colors()
        => AssertMatched(Load(Bmp(3, 2, 32, [Rgb32(BottomRow), Rgb32(TopRow)])));

    [TestCase(24)]
    [TestCase(32)]
    public void A_Bmp_With_Its_Rows_Top_To_Bottom_Is_The_Same_Way_Up(short bitsPerPixel)
        => AssertMatched(Load(Bmp(3, -2, bitsPerPixel, bitsPerPixel == 24 ? [Rgb24(TopRow), Rgb24(BottomRow)] : [Rgb32(TopRow), Rgb32(BottomRow)])));

    [Test]
    public void A_4_Bit_Bmp_Is_Matched_By_The_Colors_Of_Its_Own_Palette()
    {
        // Arrange: its colors numbered in the order they're in the picture
        var palette = new byte[16 * 4];
        Rgb32([.. TopRow, .. BottomRow]).CopyTo(palette, 0);

        // Act / Assert
        AssertMatched(Load(Bmp(3, 2, 4, [[0x34, 0x50], [0x01, 0x20]], palette)));
    }

    [Test]
    public void A_32_Bit_Bmps_Clear_Pixels_Are_See_Through_As_A_Pngs_Are()
    {
        // Arrange: channel masks, alpha with them (BI_ALPHABITFIELDS); the top row is clear
        byte[] masks = [.. new[] { 0x00FF0000u, 0x0000FF00u, 0x000000FFu, 0xFF000000u }.SelectMany(BitConverter.GetBytes)];
        var bmp = Bmp(3, 2, 32, [Rgb32(BottomRow, last: 255), Rgb32(TopRow, last: 0)], masks, compression: 6);

        // Act
        var graphic = Load(bmp);

        // Assert
        Assert.That(graphic.OpacityMask, Is.EqualTo(new byte[] { 0, 0, 0, 1, 1, 1 }));
        Assert.That(graphic.RawData[3..], Is.EqualTo(Matched[3..]));
    }

    [Test]
    public void A_24_Bit_Bmp_Makes_A_Wall_Texture()
    {
        var texture = TextureAsset.FromGraphic(Load(Bmp(3, 2, 24, [Rgb24(BottomRow), Rgb24(TopRow)])));

        // Column by column, top pixel first
        Assert.That((texture.Width, texture.Height, texture.Masked), Is.EqualTo((3, 2, false)));
        Assert.That(texture.RawData, Is.EqualTo(new[] { Blue, White, Red, Black, Green, Red }));
    }

    [Test]
    public void An_8_Bit_Bmp_Is_Read_By_Color_Number_Whatever_Its_Own_Colors()
    {
        // Arrange: numbers the game palette above hasn't even got, all of them red in the file
        var palette = Enumerable.Repeat(new byte[] { 0, 0, 252, 0 }, 256).SelectMany(entry => entry).ToArray();

        // Act
        var graphic = Load(Bmp(3, 2, 8, [[4, 5, 255], [1, 2, 3]], palette));

        // Assert
        Assert.That((graphic.Width, graphic.Height), Is.EqualTo((3, 2)));
        Assert.That(graphic.RawData, Is.EqualTo(new byte[] { 1, 2, 3, 4, 5, 255 }));
        Assert.That(graphic.OpacityMask, Is.Null);
    }
}
