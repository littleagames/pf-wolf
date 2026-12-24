using System.Buffers.Binary;
using PFWolf.Assets;

namespace PFWolf.Loaders;

public class PngSpriteDataLoader
{
    private const byte AlphaOpaqueThreshold = 128;

    // Wolf3D's see-through color (palette index 255, 152,0,136), which sprite editors fill a
    // sprite's background with in a picture with no alpha, such as a BMP
    private static bool IsTransparentKey(int r, int g, int b) => r == 152 && g == 0 && b == 136;

    internal static SpriteAsset Load(MemoryStream stream, Palette sourcePalette)
    {
        stream.Position = 0;
        var image = ImageDecoder.Decode(stream);
        int width = image.Width;
        int height = image.Height;
        var pixels = image.Pixels;
        var indexedData = new byte[width * height];
        var opacityMask = new byte[width * height];

        // Prepare palette color array for fast lookup
        var paletteColors = sourcePalette.Colors;
        int paletteSize = paletteColors.Length;

        // A picture uses few colors, so each is matched to the palette once (a search of every
        // entry per pixel was most of startup's time spent on pfwolf.pk3's sprites)
        var matches = new Dictionary<int, byte>();
        byte MatchColor(int r, int g, int b)
        {
            int key = (r << 16) | (g << 8) | b;
            if (!matches.TryGetValue(key, out var index))
                matches[key] = index = (byte)FindClosestPaletteIndex(r, g, b);
            return index;
        }

        // Helper to find closest palette index
        int FindClosestPaletteIndex(int r, int g, int b)
        {
            int minDist = int.MaxValue;
            int minIdx = 0;
            for (int i = 0; i < paletteSize; i++)
            {
                var p = paletteColors[i];
                int dr = r - p.Red;
                int dg = g - p.Green;
                int db = b - p.Blue;
                int dist = dr * dr + dg * dg + db * db;
                if (dist < minDist)
                {
                    minDist = dist;
                    minIdx = i;
                }
            }
            return minIdx;
        }

        for (int i = 0; i < width * height; i++)
        {
            int r = pixels[i * 4], g = pixels[i * 4 + 1], b = pixels[i * 4 + 2];
            if (pixels[i * 4 + 3] < AlphaOpaqueThreshold || IsTransparentKey(r, g, b))
                continue; // leave indexedData/opacityMask at 0 (transparent)

            indexedData[i] = MatchColor(r, g, b);
            opacityMask[i] = 1;
        }

        // The offset, from the grAb chunk if there is one
        Point offset = Point.Zero;
        bool hasOffset = false;
        Span<byte> header = stackalloc byte[8];     // a chunk's length and type
        Span<byte> grab = stackalloc byte[8];
        stream.Position = 8; // Skip PNG signature
        while (stream.Read(header) == 8)
        {
            int chunkLen = BinaryPrimitives.ReadInt32BigEndian(header);
            var chunkType = header[4..];
            // Whatever comes after the end isn't the picture's
            if (chunkLen < 0 || chunkType.SequenceEqual("IEND"u8))
                break;

            if (chunkType.SequenceEqual("grAb"u8) && chunkLen == 8)
            {
                if (stream.Read(grab) == 8)
                {
                    offset = new Point { X = BinaryPrimitives.ReadInt32BigEndian(grab), Y = BinaryPrimitives.ReadInt32BigEndian(grab[4..]) };
                    hasOffset = true;
                }
                break;
            }
            stream.Position += chunkLen + 4L; // Skip chunk data + CRC
        }

        return new SpriteAsset
        {
            RawData = indexedData,
            OpacityMask = opacityMask,
            Width = (short)width,
            Height = (short)height,
            Offset = offset,
            HasOffset = hasOffset,
        };
    }
}
