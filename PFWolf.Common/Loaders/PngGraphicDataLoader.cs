using PFWolf.Assets;
using System;

namespace PFWolf.Loaders;

public class PngGraphicDataLoader
{
    internal static GraphicAsset Load(MemoryStream stream, Palette sourcePalette)
    {
        stream.Position = 0;
        var graphic = GraphicDataLoader.FromImage(ImageDecoder.Decode(stream), sourcePalette);

        // Try to extract grAb chunk (offset)
        Point offset = Point.Zero;
        stream.Position = 8; // Skip PNG signature
        while (stream.Position < stream.Length)
        {
            // Read chunk length and type
            Span<byte> buf = stackalloc byte[8];
            if (stream.Read(buf) != 8) break;
            int chunkLen = (buf[0] << 24) | (buf[1] << 16) | (buf[2] << 8) | buf[3];
            string chunkType = System.Text.Encoding.ASCII.GetString(buf.Slice(4, 4));

            if (chunkType == "grAb" && chunkLen == 8)
            {
                Span<byte> grAbBuf = stackalloc byte[8];
                if (stream.Read(grAbBuf) == 8)
                {
                    int x = (grAbBuf[0] << 24) | (grAbBuf[1] << 16) | (grAbBuf[2] << 8) | grAbBuf[3];
                    int y = (grAbBuf[4] << 24) | (grAbBuf[5] << 16) | (grAbBuf[6] << 8) | grAbBuf[7];
                    offset = new Point { X = x, Y = y };
                }
                stream.Position += 4; // Skip CRC
                break;
            }
            else
            {
                stream.Position += chunkLen + 4; // Skip chunk data + CRC
            }
        }

        return graphic;
    }
}
