using System;
using System.Collections.Generic;
using System.Text;

namespace PFWolf.Assets;

/// <summary>
/// A sprite as a universal indexed bitmap: RawData holds row-major palette
/// indices (Width * Height bytes), and OpacityMask marks which of those
/// pixels are actually drawn (0 = transparent, non-zero = opaque). Both
/// Wolf3D's compiled VSWAP shapes and PK3 PNGs are converted into this
/// shape at load time so the renderer only has to know one format.
/// </summary>
public record SpriteAsset : Asset
{
    public short Width { get; init; }
    public short Height { get; init; }

    /// <summary>
    /// The sprite's own offset, from a PNG's grAb chunk (as ZDoom and SLADE write it): the pixel,
    /// counted from its top-left corner, that sits on the actor's spot on the floor. Only meant
    /// when <see cref="HasOffset"/>; see <see cref="Origin"/>.
    /// </summary>
    public Point Offset { get; init; } = Point.Zero;

    /// <summary>Whether the sprite gives an offset (a PNG with a grAb chunk)</summary>
    public bool HasOffset { get; init; }

    public byte[] OpacityMask { get; init; } = [];

    /// <summary>
    /// Where one without an offset stands: a Wolf3D sprite's middle of the bottom of 64 × 64, so
    /// it's drawn 32 texels either side of the actor, its top 64 above the floor (any size),
    /// times its <see cref="Scale"/>
    /// </summary>
    public const int DefaultOriginX = 32, DefaultOriginY = 64;

    /// <summary>
    /// How many of its pixels make one of the game's (a 64th of a tile): 2 draws a 128x128 sprite
    /// the size of a 64x64 one, twice as sharp. 1 unless spritedefs says otherwise
    /// (<see cref="SpriteDefinitionsAsset"/>).
    /// </summary>
    public double Scale { get; init; } = 1;

    /// <summary>
    /// The pixel (from the top-left corner) that sits on the actor's spot on the floor, in its
    /// own pixels: one without an offset stands on (32, 64) times its <see cref="Scale"/>
    /// </summary>
    public (int X, int Y) Origin
    {
        get
        {
            if (HasOffset)
                return (Offset.X, Offset.Y);
            var (x, y) = Scale == 1 ? (DefaultOriginX, DefaultOriginY)
                : ((int)Math.Round(DefaultOriginX * Scale), (int)Math.Round(DefaultOriginY * Scale));
            return (Mirrored ? Width - x : x, y);
        }
    }

    /// <summary>
    /// Whether it's another view's picture turned left to right (<see cref="Mirror"/>): its pixels
    /// and <see cref="Offset"/> are mirrored already, and where it stands without an offset is
    /// counted from its right edge, as the other's is from its left
    /// </summary>
    public bool Mirrored { get; init; }

    /// <summary>
    /// The sprite turned left to right about the point it stands on: the second view of a file
    /// that gives two (<see cref="SpriteFileName"/>)
    /// </summary>
    public SpriteAsset Mirror() => this with
    {
        RawData = MirrorRows(RawData),
        OpacityMask = MirrorRows(OpacityMask),
        Offset = HasOffset ? new Point { X = Width - Offset.X, Y = Offset.Y } : Offset,
        Mirrored = !Mirrored,
    };

    private byte[] MirrorRows(byte[] pixels)
    {
        var mirrored = (byte[])pixels.Clone();
        for (int row = 0; row < Height; row++)
            Array.Reverse(mirrored, row * Width, Width);
        return mirrored;
    }

    // Each opacity mask's first drawn row, worked out once (by the mask, so a copy made `with` a
    // new one gets its own)
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<byte[], object> TopRows = new();

    /// <summary>
    /// Its top: the first row with anything drawn (0 for a blank sprite), which translations'
    /// "below N" counts down from (SpriteTranslation)
    /// </summary>
    public int TopRow => (int)TopRows.GetValue(OpacityMask, mask =>
    {
        for (int i = 0; i < mask.Length; i++)
        {
            if (mask[i] != 0)
                return Width > 0 ? i / Width : 0;
        }
        return 0;
    });
}
