using PFWolf.Assets;

namespace PFWolf.Loaders;

public class PngGraphicDataLoader
{
    internal static GraphicAsset Load(MemoryStream stream, Palette sourcePalette)
    {
        stream.Position = 0;
        return GraphicDataLoader.FromImage(ImageDecoder.Decode(stream), sourcePalette);
    }
}