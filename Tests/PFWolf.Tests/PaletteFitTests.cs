using PFWolf.Assets;
using PFWolf.Editor.Data;
using PFWolf.Editor.Editing;
using PFWolf.Editor.Rendering;
using PFWolf.Loaders;

namespace PFWolf.Tests;

/// <summary>The check of a picture file's colors against the game palette, as adding or replacing one warns</summary>
public class PaletteFitTests
{
    private static PaletteColor[] PackPalette(string name)
        => PaletteFile.Read(File.ReadAllBytes(Path.Combine(TestPaths.Pk3SourceFolder(), "palettes", name + ".pal"))).Colors;

    private static readonly PaletteColor[] Wolf = PackPalette("wolfpal"), Spear = PackPalette("spearpal"), Blake = PackPalette("blake");

    private static (string, PaletteColor[])[] Others => [("BLAKE", Blake), ("SPEARPAL", Spear)];

    // A row of pixels of these color numbers
    private static byte[] Png(PaletteColor[] palette, params byte[] indices)
        => PngFile.Write(new IndexedPicture(indices.Length, 1, indices, null), palette);

    // An 8-bit BMP, one row: 4 pixels, so it needs no padding
    private static byte[] Bmp(PaletteColor[] palette, byte a, byte b, byte c, byte d)
    {
        var data = new byte[54 + 1024 + 4];
        (data[0], data[1]) = ((byte)'B', (byte)'M');
        BitConverter.GetBytes(data.Length).CopyTo(data, 2);
        BitConverter.GetBytes(54 + 1024).CopyTo(data, 10);
        BitConverter.GetBytes(40).CopyTo(data, 14);
        BitConverter.GetBytes(4).CopyTo(data, 18);
        BitConverter.GetBytes(1).CopyTo(data, 22);
        BitConverter.GetBytes((short)1).CopyTo(data, 26);
        BitConverter.GetBytes((short)8).CopyTo(data, 28);
        for (int i = 0; i < 256; i++)
            (data[54 + i * 4], data[55 + i * 4], data[56 + i * 4]) = (palette[i].Blue, palette[i].Green, palette[i].Red);
        new[] { a, b, c, d }.CopyTo(data, 54 + 1024);
        return data;
    }

    [Test]
    public void A_Spear_Sprites_Dark_Greens_Arent_In_Wolf3Ds_Palette()
    {
        // Arrange: its three darkest greens, and one both palettes have
        var png = Png(Spear, 111, 166, 167, 110);

        // Act
        var fit = PaletteFit.Check(ArtKind.Sprite, png, Wolf, Others)!;

        // Assert: the three run together into 111
        Assert.That((fit.Colors, fit.Missing, fit.DrawnAs, fit.ByNumber, fit.Fits), Is.EqualTo((4, 2, 2, false, "SPEARPAL")));
        Assert.That(fit.FitColors.Select(color => color.Index), Is.EqualTo(new[] { 166, 167 }));
        Assert.That(PaletteFit.Describe([("MUTA1", fit)], "WOLFPAL"), Is.EqualTo(
            "MUTA1: 2 of its 4 colors aren't in WOLFPAL, the game palette. The nearest it has are used, leaving 2.\n"
            + "All its colors are in SPEARPAL. To keep them, set these colors of WOLFPAL in Palettes (F9): 166 to #003800, 167 to #002800. Everything drawn in them changes too."));
    }

    [Test]
    public void A_Picture_In_The_Game_Palette_Has_Nothing_To_Warn_Of()
    {
        var all = Enumerable.Range(0, 256).Select(i => (byte)i).ToArray();

        Assert.That(PaletteFit.Check(ArtKind.Texture, Png(Wolf, all), Wolf, Others), Is.Null);
        Assert.That(PaletteFit.Describe([], "WOLFPAL"), Is.Null);
    }

    [Test]
    public void Vga_Values_Rounded_Another_Way_Are_The_Same_Colors()
    {
        // Arrange: each 6-bit value as value * 4 (252 for white), as some programs export them
        static byte Times4(byte value) => (byte)(PaletteCatalog.ToVga(value) * 4);
        var exported = Wolf.Select(color => new PaletteColor(Times4(color.Red), Times4(color.Green), Times4(color.Blue))).ToArray();
        var all = Enumerable.Range(0, 256).Select(i => (byte)i).ToArray();

        Assert.That(PaletteFit.Check(ArtKind.Texture, Png(exported, all), Wolf, Others), Is.Null);
    }

    [Test]
    public void See_Through_Pixels_Dont_Count()
    {
        // Arrange: a violet that isn't in the palette, see-through
        var palette = (PaletteColor[])Wolf.Clone();
        palette[255] = new PaletteColor(120, 30, 90);
        var png = PngFile.Write(new IndexedPicture(2, 1, [1, 0], [true, false]), palette);

        Assert.That(PaletteFit.Check(ArtKind.Sprite, png, Wolf, Others), Is.Null);
    }

    [Test]
    public void A_Bmp_Wall_Is_Read_By_Number_And_A_Bmp_Sprite_By_Color()
    {
        var bmp = Bmp(Spear, 110, 111, 166, 167);

        var wall = PaletteFit.Check(ArtKind.Texture, bmp, Wolf, Others)!;
        var sprite = PaletteFit.Check(ArtKind.Sprite, bmp, Wolf, Others)!;

        Assert.That((wall.Colors, wall.Missing, wall.DrawnAs, wall.ByNumber), Is.EqualTo((4, 2, 4, true)), "166 and 167 are violets there");
        Assert.That((sprite.Colors, sprite.Missing, sprite.DrawnAs, sprite.ByNumber), Is.EqualTo((4, 2, 2, false)));
        Assert.That(PaletteFit.Check(ArtKind.Texture, Bmp(Wolf, 110, 111, 166, 167), Wolf, Others), Is.Null);
    }

    // A 24 or 32-bit BMP of these color numbers' colors, one row
    private static byte[] RgbBmp(short bitsPerPixel, PaletteColor[] palette, params byte[] indices)
    {
        int bytes = bitsPerPixel / 8, stride = (bitsPerPixel * indices.Length + 31) / 32 * 4;
        var data = new byte[54 + stride];
        (data[0], data[1]) = ((byte)'B', (byte)'M');
        BitConverter.GetBytes(data.Length).CopyTo(data, 2);
        BitConverter.GetBytes(54).CopyTo(data, 10);
        BitConverter.GetBytes(40).CopyTo(data, 14);
        BitConverter.GetBytes(indices.Length).CopyTo(data, 18);
        BitConverter.GetBytes(1).CopyTo(data, 22);
        BitConverter.GetBytes((short)1).CopyTo(data, 26);
        BitConverter.GetBytes(bitsPerPixel).CopyTo(data, 28);
        for (int i = 0; i < indices.Length; i++)
            (data[54 + i * bytes], data[55 + i * bytes], data[56 + i * bytes]) = (palette[indices[i]].Blue, palette[indices[i]].Green, palette[indices[i]].Red);
        return data;
    }

    [Test]
    public void A_24_Or_32_Bit_Bmp_Is_Read_By_Color_Whatever_Its_Kind([Values(24, 32)] short bitsPerPixel,
        [Values(ArtKind.Texture, ArtKind.Flat, ArtKind.Picture, ArtKind.Sprite)] ArtKind kind)
    {
        // Act
        var fit = PaletteFit.Check(kind, RgbBmp(bitsPerPixel, Spear, 110, 111, 166, 167), Wolf, Others)!;

        // Assert: as a PNG of them fares, the greens run together into 111
        Assert.That((fit.Colors, fit.Missing, fit.DrawnAs, fit.ByNumber, fit.Fits), Is.EqualTo((4, 2, 2, false, "SPEARPAL")));
        Assert.That(PaletteFit.Describe([("WALL", fit)], "WOLFPAL"), Does.Contain("The nearest it has are used, leaving 2."));
        Assert.That(PaletteFit.Check(kind, RgbBmp(bitsPerPixel, Wolf, 110, 111, 166, 167), Wolf, Others), Is.Null, "the palette has them all");
    }

    [Test]
    public void Several_Pictures_Are_Listed_With_What_Would_Keep_Them_All()
    {
        // Arrange
        var first = PaletteFit.Check(ArtKind.Sprite, Png(Spear, 166), Wolf, Others)!;
        var second = PaletteFit.Check(ArtKind.Sprite, Png(Spear, 166, 167), Wolf, Others)!;
        var photo = PaletteFit.Check(ArtKind.Sprite, Png([.. Wolf[..255], new PaletteColor(90, 130, 200)], 255), Wolf, Others)!;

        // Act
        var together = PaletteFit.Describe([("A", first), ("B", second)], "WOLFPAL")!;
        var mixed = PaletteFit.Describe([("A", first), ("B", photo)], "WOLFPAL")!;

        // Assert
        Assert.That(together.Split('\n'), Has.Length.EqualTo(3));
        Assert.That(together, Does.Contain("All their colors are in SPEARPAL").And.Contain("166 to #003800, 167 to #002800"));
        Assert.That(photo.Fits, Is.Null);
        Assert.That(mixed, Does.Not.Contain("SPEARPAL"), "no one palette has them all");
    }
}
