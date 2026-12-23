using PFWolf.Assets;

namespace PFWolf.Rendering;

/// <summary>
/// SPRITE DRAWING ROUTINES: a sprite's indexed bitmap scaled onto the view, column by column,
/// clipped to the view and behind the walls in front of it, shaded by the light where it stands.
/// </summary>
/// <param name="floorRow">The screen row the floor is on for something half high (WL_DRAW's FloorRow)</param>
/// <param name="seeThrough">The see-through doors behind a sprite's column, drawn before it</param>
internal sealed class SpriteScaler(
    AssetManager assets,
    VideoManager video,
    Lighting lighting,
    RenderState render,
    Func<int, int> floorRow,
    SeeThroughPosts? seeThrough = null)
{
    /*
    ===================
    =
    = ScaleColumn
    =
    = Draws one column of a sprite's indexed bitmap, scaling its rows onto
    = the screen column at x. Rows whose OpacityMask entry is 0 are skipped.
    = Each color is remapped through shade from shadeofs (WL_SHADE.cs).
    =
    ===================
    */

    // translation, if any, recolors each index first (Managers/TranslationManager.cs), by its
    // row's band when it has more than one ("below N")
    internal void ScaleColumn(short x, short toppix, int fracstep, SpriteAsset sprite, int column, byte[] shade, int shadeofs,
        bool cloaked = false, SpriteTranslation? translation = null, short depth = 0)
    {
        int height = sprite.Height;
        int width = sprite.Width;
        byte[] indices = sprite.RawData;
        byte[] mask = sprite.OpacityMask;
        byte[]? table = translation?.Tables[0];
        bool banded = translation is { IsBanded: true };
        int top = banded ? sprite.TopRow : 0;

        int frac = 0;
        int startpix;
        int endpix = toppix;

        for (int row = 0; row < height; row++)
        {
            startpix = endpix;

            if (startpix >= render.ViewHeight)
                break;                          // off the bottom of the view area

            frac += fracstep;
            endpix = (frac >> MathUtils.FracBits) + toppix;

            if (endpix < 0)
                continue;                       // not into the view area

            if (startpix < 0)
                startpix = 0;                   // clip upper boundary

            if (endpix > render.ViewHeight)
                endpix = render.ViewHeight;            // clip lower boundary

            int srcIndex = row * width + column;
            if (mask[srcIndex] == 0)
                continue;                       // transparent pixel

            byte index = indices[srcIndex];
            if (banded)
                table = translation!.ForRow(row - top);
            byte color = shade[shadeofs + (table == null ? index : table[index])];

            var destIndex = video.YLookup[startpix] + x;
            unsafe
            {
                byte* dest = (byte*)render.VbufPtr + render.ScreenOfs;
                while (startpix < endpix)
                {
                    // off the player's story, behind whatever's nearer there (RenderState.Depth)
                    if (depth != 0 && render.Depth[x * render.ViewHeight + startpix] > depth)
                    {
                        destIndex += video.BufferPitch;
                        startpix++;
                        continue;
                    }
                    // cloaked: what's behind, darkened (shade is then the light table, shadeofs its level)
                    dest[destIndex] = cloaked ? shade[shadeofs + dest[destIndex]] : color;
                    destIndex += video.BufferPitch;
                    startpix++;
                }
            }
        }
    }

    /*
    ===================
    =
    = ScaleShape
    =
    = Draws a sprite's indexed bitmap at [height] pixels high
    =
    ===================
    */
    internal void ScaleShape(VisibleObject sprite)
    {
        int height, toppix;
        int x1, x2, xcenter;
        int frac, fracstep;

        height = sprite.ViewHeight >> 3;        // low three bits are fractional

        if (height == 0)
            return;                 // too close or far away

        var spriteAsset = assets.Find<SpriteAsset>(sprite.ShapeNum);
        if (spriteAsset == null)
            return;

        double scale = spriteAsset.Scale;
        fracstep = FracStep(height, scale);
        frac = 0;

        // Its origin pixel on the actor's spot on the floor (a Wolf3D sprite: the middle of its
        // bottom row, so a story tall), raised by the actor's Z (a grenade in the air)
        var (originx, originy) = spriteAsset.Origin;
        xcenter = sprite.ViewX - TexelsToPixels(originx, height, scale);
        toppix = sprite.OffStory ? StandRow(sprite.ViewHeight, sprite.Z) - TexelsToPixels(originy, height, scale)
            : RaisedTop(floorRow(height), originy, sprite.Z, height, scale);

        byte[] shade = sprite.Bright ? Lighting.NoShade : lighting.LightAt(lighting.TileIndex(sprite.TileX, sprite.TileY), sprite.WorldX, sprite.WorldY);
        int shadeofs = sprite.Bright ? 0 : lighting.LightenedShadeOffset(sprite.ViewHeight, sprite.Lighten);

        // A cloaked sprite (Planet Strike's) darkens what's behind it, through shade level 16 as
        // bstone's shading[0x1000 | pixel] does
        if (sprite.Cloaked)
        {
            shade = lighting.LightAt(lighting.TileIndex(sprite.TileX, sprite.TileY), sprite.WorldX, sprite.WorldY);
            shadeofs = Math.Min(16 * 256, shade.Length - 256);
        }

        x2 = xcenter;
        bool offstory = sprite.OffStory && render.DepthOn;

        for (int i = 0; i < spriteAsset.Width; i++)
        {
            //
            // calculate edges of the shape
            //
            x1 = x2;

            if (x1 >= render.ViewWidth)
                break;                // off the right side of the view area

            frac += fracstep;
            x2 = (frac >> MathUtils.FracBits) + xcenter;

            if (x2 < 0)
                continue;             // not into the view area

            if (x1 < 0)
                x1 = 0;               // clip left boundary

            if (x2 > render.ViewWidth)
                x2 = render.ViewWidth;       // clip right boundary

            while (x1 < x2)
            {
                // off the player's story it's hidden pixel by pixel; on it, by the nearest wall
                if (offstory)
                {
                    seeThrough?.DrawBeyond(x1, sprite.ViewHeight);
                    ScaleColumn((short)x1, (short)toppix, fracstep, spriteAsset, i, shade, shadeofs, sprite.Cloaked, sprite.Translation, sprite.ViewHeight);
                }
                else if (render.WallHeight[x1] < sprite.ViewHeight)
                {
                    seeThrough?.DrawBeyond(x1, sprite.ViewHeight);
                    ScaleColumn((short)x1, (short)toppix, fracstep, spriteAsset, i, shade, shadeofs, sprite.Cloaked, sprite.Translation);
                }

                x1++;
            }
        }
    }

    /*
    ===================
    =
    = SimpleScaleShape
    =
    = NO CLIPPING, height in pixels
    =
    = Draws a sprite's indexed bitmap at [height] pixels high, through shade
    = (unshaded when left out), [dropy] pixels below the view's centre,
    = turned left to right about where it stands with [mirror]
    =
    ===================
    */
    internal void SimpleScaleShape (int dispx, string shapenum, int dispheight, byte[]? shade = null, int dropy = 0, bool mirror = false)
    {
        shade ??= Lighting.NoShade;
        int height, toppix;
        int x1, x2, xcenter;
        int frac, fracstep;

        height = dispheight >> 1;

        var spriteAsset = assets.Find<SpriteAsset>(shapenum);
        if (spriteAsset == null)
            return;

        double scale = spriteAsset.Scale;
        fracstep = FracStep(height, scale);
        frac = 0;

        // Its origin pixel on the view's bottom edge, in the middle (a Wolf3D sprite: the middle of
        // its bottom row); the weapon in hand doesn't move with the view's pitch
        var (originx, originy) = spriteAsset.Origin;
        if (mirror)
            originx = spriteAsset.Width - originx;
        xcenter = dispx - TexelsToPixels(originx, height, scale);
        toppix = render.BaseCenterY + height + dropy - TexelsToPixels(originy, height, scale);

        x2 = xcenter;

        for (int i = 0; i < spriteAsset.Width; i++)
        {
            //
            // calculate edges of the shape
            //
            x1 = x2;

            if (x1 >= render.ViewWidth)
                break;                // off the right side (an offset can put it there)

            frac += fracstep;
            x2 = (frac >> MathUtils.FracBits) + xcenter;

            for (x1 = Math.Max(x1, 0); x1 < Math.Min(x2, render.ViewWidth); x1++)
                ScaleColumn((short)x1, (short)toppix, fracstep, spriteAsset, mirror ? spriteAsset.Width - 1 - i : i, shade, 0);
        }
    }

    /// <summary>
    /// The screen row of a spot z texels over the player's floor, for a sprite height high (as
    /// WallHeight), from its fraction too: a thing stories up (or down) keeps to the block it
    /// stands on, whose own rows are worked out that finely (RenderState.FineRows)
    /// </summary>
    internal int StandRow(int height, double z) =>
        render.CenterY + (int)Math.Floor(height / 8.0 * (render.ViewEyeZ - z) / (GameConstants.TextureSize / 2));

    /// <summary>
    /// The screen pixels one of a sprite's pixels takes (16.16), for a sprite drawn
    /// <paramref name="half"/> pixels to 32 texels (half a story), <paramref name="scale"/> of its
    /// pixels to a texel (SpriteAsset.Scale: 2 for a 128x128 drawn as a 64x64)
    /// </summary>
    internal static int FracStep(int half, double scale = 1) => scale == 1
        ? MathUtils.FixedDiv(half, GameConstants.TextureSize / 2)
        : (int)(((long)half << MathUtils.FracBits) / (GameConstants.TextureSize / 2 * scale));

    /// <summary>
    /// A distance in a sprite's pixels as screen pixels, for a sprite drawn <paramref name="half"/>
    /// pixels to 32 texels (half a story), <paramref name="scale"/> of its pixels to a texel
    /// </summary>
    internal static int TexelsToPixels(int texels, int half, double scale = 1) =>
        (int)Math.Floor(texels * (double)half / (GameConstants.TextureSize / 2 * scale));

    /// <summary>
    /// A sprite's top row on the screen: its origin (originy of its pixels down from its top,
    /// <paramref name="scale"/> to a texel) on the floor's row, z texels higher (lower,
    /// negative), at half pixels to 32 texels
    /// </summary>
    internal static int RaisedTop(int floorRow, int originy, double z, int half, double scale = 1) =>
        floorRow - (int)Math.Floor((originy / scale + z) * half / (GameConstants.TextureSize / 2));
}
