using PFWolf.Assets;

namespace PFWolf.Loaders;

/// <summary>
/// BMP pictures. An 8-bit one is read by its color numbers, whatever colors it has for them; any
/// other is matched to the palette by color, as a PNG is.
/// </summary>
public class BmpGraphicDataLoader
{
    internal static GraphicAsset Load(MemoryStream stream, Palette sourcePalette)
    {
        var rawData = stream.ToArray();

        // BMP header parsing
        if (rawData.Length < 54 || rawData[0] != 'B' || rawData[1] != 'M')
            throw new ArgumentException("Not a valid BMP file.");

        if (ColorNumbers(rawData) is not { } pixelData)
            return GraphicDataLoader.FromImage(ImageDecoder.Decode(rawData), sourcePalette);

        int width = BitConverter.ToInt32(rawData, 18);
        int height = BitConverter.ToInt32(rawData, 22);
        return new GraphicAsset(pixelData, (short)width, (short)height);
    }

    /// <summary>An 8-bit BMP's color numbers, rows top to bottom; null for any other, which is read by color</summary>
    public static byte[]? ColorNumbers(byte[] rawData)
    {
        int dataOffset = BitConverter.ToInt32(rawData, 10);
        int width = BitConverter.ToInt32(rawData, 18);
        int height = BitConverter.ToInt32(rawData, 22);
        short bitsPerPixel = BitConverter.ToInt16(rawData, 28);
        return bitsPerPixel == 8 ? Bits8(width, height, dataOffset, rawData) : null;
    }

    public static byte[] Bits8(int width, int height, int dataOffset, byte[] rawData)
    {
        // Palette: 256 entries, 4 bytes each (B,G,R,0)
        int paletteSize = 256 * 4;
        int paletteOffset = 54;
        byte[] palette = new byte[paletteSize];
        Array.Copy(rawData, paletteOffset, palette, 0, paletteSize);

        int rowSize = ((width + 3) / 4) * 4; // Each row is padded to 4 bytes
        byte[] pixelData = new byte[width * Math.Abs(height)];

        // BMP stores pixels bottom-up
        for (int y = 0; y < Math.Abs(height); y++)
        {
            int bmpRow = (height > 0 ? Math.Abs(height) - 1 - y : y);
            int bmpRowStart = dataOffset + bmpRow * rowSize;
            int pixelRowStart = y * width;
            Array.Copy(rawData, bmpRowStart, pixelData, pixelRowStart, width);
        }

        return pixelData;
    }
}
