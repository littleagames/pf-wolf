using PFWolf.Assets;
using PFWolf.Constants;

namespace PFWolf.Rendering;

/// <summary>
/// What's behind the walls: the ceiling and floor colors (game-info's, else the map's, else the
/// default map's), shaded row by row; a level's sky above the horizon and floor sky below it;
/// and the textured floor and ceiling flats drawn over them before the walls.
/// </summary>
/// <param name="worldTexture">A wall texture by name, an animated one's frame by the level's clock</param>
internal sealed partial class SkyAndFlats(
    GameEngineManager engine,
    AssetManager assets,
    VideoManager video,
    MapManager map,
    Lighting lighting,
    ActorLights actorLights,
    RenderState render,
    GameSession session,
    Func<string, TextureAsset?> worldTexture)
{
    internal double EyeHalves(int z) => Math.Abs(z - render.ViewEyeZ) / (double)(GameConstants.TextureSize / 2);

    internal static byte[] VgaCeiling =
    {
        0x1d,0x1d,0x1d,0x1d,0x1d,0x1d,0x1d,0x1d,0x1d,0xbf,
        0x4e,0x4e,0x4e,0x1d,0x8d,0x4e,0x1d,0x2d,0x1d,0x8d,
        0x1d,0x1d,0x1d,0x1d,0x1d,0x2d,0xdd,0x1d,0x1d,0x98,

        0x1d,0x9d,0x2d,0xdd,0xdd,0x9d,0x2d,0x4d,0x1d,0xdd,
        0x7d,0x1d,0x2d,0x2d,0xdd,0xd7,0x1d,0x1d,0x1d,0x2d,
        0x1d,0x1d,0x1d,0x1d,0xdd,0xdd,0x7d,0xdd,0xdd,0xdd
    };

    internal byte CeilingColor;           // this frame's ceiling color, for arch undersides too

    /// <summary>The Show Ceilings and Show Floors settings (r_ceilings, r_floors): off, the flats aren't drawn, only the plain colors</summary>
    internal Func<bool> ShowCeilings { get; init; } = () => true;
    internal Func<bool> ShowFloors { get; init; } = () => true;

    // A level's worth of no flats, for flats switched off
    TextureAsset?[] noFlats = [];
    TextureAsset?[] NoFlats(int length) => noFlats.Length == length ? noFlats : noFlats = new TextureAsset?[length];

    /*
    ====================
    =
    = Sky
    =
    = A level can have a sky: a picture drawn above the horizon in place of the ceiling color,
    = behind any ceiling flats (it shows where they're missing or see-through). It's stretched
    = to fill the view above the horizon when looking straight ahead, and repeats around the
    = full circle every SkyCircle pixels, turning with the view but not moving as the player walks. Its bottom stays on the horizon as the view pitches; looking up past its top
    = shows its top row's most common color (repeating the row itself would stretch a star on it
    = into a streak).
    =
    ====================
    */

    const int SkyCircle = 1024;         // sky pixels all the way round: a 256 wide picture shows 4 times

    internal string? LevelSky;   // the level's sky graphic (or wall texture), null for none

    /*
    A level can have a floor sky too (game-info floor-sky: Midnight Assault's floor parallax):
    a picture drawn below the horizon in place of the floor color, behind the floor flats, so
    it shows where a floor tile has none -- the valley below a bridge, the water off the shore.
    It runs down from the horizon (its top row there), stretched to the view's lower half
    looking straight ahead, and turns with the view as the sky does. Mirrored, it's drawn
    upside down from the horizon instead: a sky reflected in water.
    */
    internal string? LevelFloorSky;      // the level's floor sky graphic (or wall texture), null for none
    internal bool FloorSkyMirror;        // drawn upside down from the horizon

    readonly SkyPicture sky = new(), floorsky = new();

    /// <summary>A sky's picture, column by column (an animated one's frame by the level's clock)</summary>
    sealed class SkyPicture
    {
        Asset? source;                // the picture or texture Columns holds (an animation's frame)
        internal byte[] Columns = [];
        internal int Width, Height;
        internal byte TopColor, BottomColor;  // the most common color of the top and bottom rows: what fills past them

        /// <summary>Holds the named picture or wall texture's pixels; false if there's none, or it can't be found</summary>
        internal bool Load(string? name, AssetManager? assets, Func<string, TextureAsset?> worldTexture, int clock)
        {
            if (string.IsNullOrEmpty(name) || name.Equals("none", StringComparison.OrdinalIgnoreCase))
                return false;

            Asset? found = assets != null && assets.Exists<GraphicAsset>(name)
                ? assets.Find<GraphicAsset>(name, clock)
                : worldTexture(name);
            if (ReferenceEquals(found, source))
                return Columns.Length > 0;

            source = found;
            Columns = [];

            if (found is GraphicAsset { Width: > 0, Height: > 0 } pic)
            {
                // pictures are stored row by row
                Width = pic.Width;
                Height = pic.Height;
                Columns = new byte[Width * Height];
                for (int x = 0; x < Width; x++)
                    for (int y = 0; y < Height; y++)
                        Columns[x * Height + y] = pic.RawData[y * Width + x];
            }
            else if (found is TextureAsset texture && texture.RawData.Length >= texture.Width * texture.Height)
            {
                // wall textures already are column by column
                Width = texture.Width;
                Height = texture.Height;
                Columns = texture.RawData;
            }

            if (Columns.Length > 0)
            {
                TopColor = CommonColor(0);
                BottomColor = CommonColor(Height - 1);
            }
            return Columns.Length > 0;
        }

        // The color most of a row's pixels have (the lowest one on a tie)
        byte CommonColor(int row)
        {
            Span<int> counts = stackalloc int[256];
            for (int x = 0; x < Width; x++)
                counts[Columns[x * Height + row]]++;
            int best = 0;
            for (int color = 1; color < 256; color++)
                if (counts[color] > counts[best])
                    best = color;
            return (byte)best;
        }
    }

    // The column of a sky picture this view column shows: angles grow to the left, and the picture runs left to right
    int SkyColumn(int x, SkyPicture picture)
    {
        int angle = (render.MidAngle + render.PixelAngle[x]) % GameConstants.Ang360;
        if (angle < 0)
            angle += GameConstants.Ang360;
        int u = (int)((long)(GameConstants.Ang360 - 1 - angle) * SkyCircle / GameConstants.Ang360 % picture.Width);
        return u * picture.Height;
    }

    void DrawSky()
    {
        int pitch = (int)video.BufferPitch;

        unsafe
        {
            byte* dest = (byte*)render.VbufPtr + render.ScreenOfs;
            for (int x = 0; x < render.ViewWidth; x++)
            {
                int column = SkyColumn(x, sky);
                for (int y = 0; y < render.CenterY; y++)
                    dest[y * pitch + x] = SkyPixel(sky, column, y);
            }
        }
    }

    // A sky's pixel at screen row y (above the horizon), in the picture column starting at column
    byte SkyPixel(SkyPicture picture, int column, int y)
    {
        int row = (y - render.CenterY + render.BaseCenterY) * picture.Height / render.BaseCenterY;
        return row < 0 ? picture.TopColor : picture.Columns[column + Math.Min(row, picture.Height - 1)];
    }

    // A floor sky's pixel at screen row y (below the horizon), in the picture column starting at column
    byte FloorSkyPixel(SkyPicture picture, int column, int y)
    {
        int last = picture.Height - 1;
        int below = (y - render.CenterY) * picture.Height / render.BaseCenterY;
        int row = FloorSkyMirror ? last - below : below;
        return row >= 0 && row <= last ? picture.Columns[column + row]
            : FloorSkyMirror ? picture.TopColor : picture.BottomColor;
    }

    /*
    A tile can have a sky of its own (mapdefs flats skies: a ceiling index that opens onto one),
    seen through its ceiling as the level's sky is, so a level can have a day sky over one yard
    and a night sky over the next with a roof between. They're drawn with the flats, in front of
    the level's sky; floor-skies do the same below the horizon. MapManager names them
    (TileSkies, a tile's CeilingSky or FloorSky being 1 + the index there); each is loaded here
    each frame (an animated one's frame by the level's clock), with its column for each view column.
    */
    readonly List<SkyPicture> tileSkies = [];
    bool[] tileSkyLoaded = [];
    int[][] tileSkyColumns = [];

    internal void LoadTileSkies()
    {
        int count = map.TileSkies.Count;
        while (tileSkies.Count < count)
            tileSkies.Add(new SkyPicture());
        if (tileSkyLoaded.Length < count)
        {
            Array.Resize(ref tileSkyLoaded, count);
            Array.Resize(ref tileSkyColumns, count);
        }

        for (int i = 0; i < count; i++)
        {
            var picture = tileSkies[i];
            tileSkyLoaded[i] = picture.Load(map.TileSkies[i], assets, worldTexture, session.GameState.TimeCount);
            if (!tileSkyLoaded[i])
                continue;
            var columns = tileSkyColumns[i];
            if (columns == null || columns.Length != render.ViewWidth)
                tileSkyColumns[i] = columns = new int[render.ViewWidth];
            for (int x = 0; x < render.ViewWidth; x++)
                columns[x] = SkyColumn(x, picture);
        }
    }

    /// <summary>
    /// A tile's (TileIndex) own floor sky at view column x, screen row y, as a floor cap at another
    /// height shows it where it has no texel (WallPosts.DrawUnderside); false if the tile has none
    /// </summary>
    internal bool FloorSkyAt(int tile, int x, int y, out byte pixel)
    {
        pixel = 0;
        return map.HasFloorSkies && (uint)tile < (uint)map.FloorSky.Length && map.FloorSky[tile] != 0
            && TileSkyPixel(map.FloorSky[tile] - 1, x, y, floor: true, out pixel);
    }

    /// <summary>
    /// The level's floor sky at view column x, screen row y, as it shows behind the player's floor
    /// where a tile has no floor texture: for a floor cap at another height with no texel of its
    /// own nor a floor sky of its own (WallPosts.DrawUnderside); false if the level has none this
    /// frame, or the row is above the horizon
    /// </summary>
    internal bool LevelFloorSkyAt(int x, int y, out byte pixel)
    {
        pixel = 0;
        if (!floorSkyBehind || y < render.CenterY)
            return false;
        pixel = FloorSkyPixel(floorsky, SkyColumn(x, floorsky), y);
        return true;
    }

    // A tile's own sky (slot: its CeilingSky or FloorSky) at view column x, screen row y; false if it can't be found
    bool TileSkyPixel(int slot, int x, int y, bool floor, out byte pixel)
    {
        if ((uint)slot >= (uint)tileSkies.Count || slot >= tileSkyLoaded.Length || !tileSkyLoaded[slot])
        {
            pixel = 0;
            return false;
        }
        var picture = tileSkies[slot];
        int column = tileSkyColumns[slot][x];
        pixel = floor ? FloorSkyPixel(picture, column, y) : SkyPixel(picture, column, y);
        return true;
    }

    /// <summary>
    /// Whether a tile is open to the sky above: its own sky (mapdefs flats skies), or the level's
    /// sky where the tile has no ceiling flat. Particles meet no ceiling there.
    /// </summary>
    internal bool SkyOver(int x, int y)
    {
        int index = map.TileIndexOrNone(x, y);
        if (index < 0)
            return true;
        if (index < map.CeilingSky.Length && map.CeilingSky[index] != 0)
            return true;
        return map.CeilingFlat[index] == null && (LevelSky != null || HasGeneratedSky);
    }

    /// <summary>Holds the level's floor sky; false if it has none, or it can't be found</summary>
    internal bool LoadFloorSky() => floorsky.Load(LevelFloorSky, assets, worldTexture, session.GameState.TimeCount);

    // The floor sky over the rows below the horizon: its top row at the horizon running down, or
    // mirrored, its bottom row at the horizon running up to its top at the bottom of the view.
    // Looking down past its far edge shows that edge row's most common color, as the sky does
    internal void DrawFloorSky()
    {
        int pitch = (int)video.BufferPitch;

        unsafe
        {
            byte* dest = (byte*)render.VbufPtr + render.ScreenOfs;
            for (int x = 0; x < render.ViewWidth; x++)
            {
                int column = SkyColumn(x, floorsky);
                for (int y = Math.Max((int)render.CenterY, 0); y < render.ViewHeight; y++)
                    dest[y * pitch + x] = FloorSkyPixel(floorsky, column, y);
            }
        }
    }

    internal void VGAClearScreen()
    {
        var gameInfo = engine.GetGameInfo();
        var mapInfo = CurrentMapInfo.For(session, gameInfo);

        // game-info's colors for the map, else the map's own (mapdefs map-info), else the default map's
        byte ceilingColor = mapInfo?.CeilingColor is { } ceiling ? video.ParseColorOr(ceiling, 0x1d)
            : map.MapCeilingColor ?? video.ParseColorOr(gameInfo.DefaultMap.CeilingColor, 0x1d);
        byte floorColor = mapInfo?.FloorColor is { } floor ? video.ParseColorOr(floor, 0x19)
            : map.MapFloorColor ?? video.ParseColorOr(gameInfo.DefaultMap.FloorColor, 0x19);

        // A_Warp's "swapcolors" has the second pair showing (each left out keeps the first)
        if (map.AltFlatColors)
        {
            if (mapInfo?.AltCeilingColor is { } altCeiling)
                ceilingColor = video.ParseColorOr(altCeiling, ceilingColor);
            if (mapInfo?.AltFloorColor is { } altFloor)
                floorColor = video.ParseColorOr(altFloor, floorColor);
        }
        CeilingColor = ceilingColor;

        var destIndex = render.Vbuf;
        int y;
        bool sky = this.sky.Load(LevelSky, assets, worldTexture, session.GameState.TimeCount);
        bool generated = !sky && HasGeneratedSky;     // a star or cloud sky (SkyAndFlats.Generated.cs)
        bool floorsky = LoadFloorSky();
        unsafe
        {
            byte* dest = (byte*)render.VbufPtr;// + destIndex;
            if (sky || generated)
            {
                if (generated)
                    DrawGeneratedSky(ceilingColor);
                else
                    DrawSky();
                y = render.CenterY;
                destIndex += render.CenterY * (int)video.BufferPitch;
            }
            else
            {
                // the ceiling is at the top of the walls
                for (y = 0; y < render.CenterY; y++, destIndex += (int)video.BufferPitch)
                {
                    byte color = lighting.LightRow[FlatRowShadeOffset(y, CeilingHalves) + ceilingColor];
                    new Span<byte>(dest + destIndex, render.ViewWidth).Fill(color);
                }
            }

            if (floorsky)
                DrawFloorSky();
            else
            {
                for (; y < render.ViewHeight; y++, destIndex += (int)video.BufferPitch)
                {
                    byte color = lighting.LightRow[FlatRowShadeOffset(y, FloorHalves) + floorColor];
                    new Span<byte>(dest + destIndex, render.ViewWidth).Fill(color);
                }
            }
        }

        frameFloorColor = floorColor;
        skyBehind = sky || generated;
        floorSkyBehind = floorsky;
    }

    // What VGAClearScreen drew this frame, for DrawLevelFlats: the floor color, and whether a sky
    // or floor sky is behind the flats
    byte frameFloorColor;
    bool skyBehind, floorSkyBehind;

    /// <summary>This frame's floor color: a floor at another height with no flat (WallPosts' caps)</summary>
    internal byte FloorColorNow => frameFloorColor;

    /// <summary>Whether this frame has a sky over the level (a picture, stars or clouds): the ceiling isn't opaque</summary>
    internal bool SkyShows => skyBehind;

    /// <summary>
    /// Casts the floor and ceiling flats over what VGAClearScreen drew, after the walls (WallRefresh),
    /// into only the rows they left: a wall's rows would just be drawn over.
    /// </summary>
    internal void DrawLevelFlats()
    {
        // In light zones or actors' light, even the plain colors change from place to place, so
        // they're cast too. A sky stays behind the ceiling flats, and a floor sky behind the floor
        // flats, showing where there are none.
        // With Show Floors or Show Ceilings off (Blake Stone's switches), that side's flats aren't drawn
        // A tile's own sky shows whatever the switches say: it's not a texture.
        bool showFloors = ShowFloors(), showCeilings = ShowCeilings();
        bool floorflats = map.HasFloorFlats && showFloors || map.HasFloorSkies || (lighting.HasZones || actorLights.HasLights) && !floorSkyBehind;
        bool ceilingflats = (map.HasCeilingFlats && showCeilings || map.HasCeilingSkies || (lighting.HasZones || actorLights.HasLights) && !skyBehind)
            && CeilingStories * GameConstants.TextureSize > render.ViewEyeZ;     // a ceiling below the eyes is never seen
        if (floorflats || ceilingflats)
        {
            SetupFlatColumns();
            if (map.HasFloorSkies || map.HasCeilingSkies)
                LoadTileSkies();
            if (floorflats)
                DrawFlats(showFloors ? map.FloorFlat : NoFlats(map.FloorFlat.Length), frameFloorColor, render.CenterY, render.ViewHeight - 1, FloorHalves, floorSkyBehind,
                    map.Scrollers.AnyFloors ? map.Scrollers.FloorX : null, map.Scrollers.FloorY,
                    map.HasFloorSkies ? map.FloorSky : null, floor: true);
            if (ceilingflats)
                DrawFlats(showCeilings ? map.CeilingFlat : NoFlats(map.CeilingFlat.Length), CeilingColor, 0, render.CenterY - 1, CeilingHalves, skyBehind,
                    map.Scrollers.AnyCeilings ? map.Scrollers.CeilingX : null, map.Scrollers.CeilingY,
                    map.HasCeilingSkies ? map.CeilingSky : null, floor: false);
        }
    }

    /*
    ====================
    =
    = Flats
    =
    = Textured floors and ceilings, from the flat plane as ECWolf has them. They're drawn over
    = the floor and ceiling colors after the walls, into the rows of each column the walls left
    = (RenderState's covers): every pixel in a row is the same distance away along the view, so
    = each is textured from where its view ray meets the floor (or ceiling), one texture per tile.
    =
    ====================
    */

    long[] flatdirx = [], flatdiry = [];

    // A flat's see-through palette index, as sprites use: the floor or ceiling color shows there
    internal const byte FlatMask = 0xff;

    // Each column's ray, per unit of distance along the view (as CalcHeight measures it), in 1/65536ths
    internal void SetupFlatColumns()
    {
        if (flatdirx.Length != render.ViewWidth)
        {
            flatdirx = new long[render.ViewWidth];
            flatdiry = new long[render.ViewWidth];
        }

        const double TORADIANS = 2 * Math.PI / GameConstants.FineAngles;
        for (int x = 0; x < render.ViewWidth; x++)
        {
            double angle = (render.MidAngle + render.PixelAngle[x]) * TORADIANS;
            double perview = 65536 / Math.Cos(render.PixelAngle[x] * TORADIANS);
            flatdirx[x] = (long)(Math.Cos(angle) * perview);
            flatdiry[x] = (long)(-Math.Sin(angle) * perview);
        }
    }

    /// <summary>
    /// Draws rows from to to (inclusive) of a flat whose surface is halves half stories from the
    /// eye (FloorHalves or CeilingHalves), each pixel in its tile's light. Tiles with no texture,
    /// and a texture's see-through (FlatMask) pixels, are color, or with no light zones or actor
    /// light, or over the sky (behind), keep what's there. scrollx and scrolly (null: none) are how
    /// far east and south each tile's texture has moved, in global units (Rendering/Scrollers.cs).
    /// skies (null: none) are the tiles' own skies (MapManager.CeilingSky or FloorSky, loaded by
    /// LoadTileSkies), shown where a tile has one and no texture or a see-through pixel; floor
    /// says they're floor skies.
    /// </summary>
    internal void DrawFlats(TextureAsset?[] flats, byte color, int from, int to, double halves, bool behind,
        int[]? scrollx = null, int[]? scrolly = null, byte[]? skies = null, bool floor = false)
    {
        if (from > to)
            return;
        int pitch = (int)video.BufferPitch;
        double numerator = render.HeightNumerator * 32.0 * halves;

        // this is every pixel of the floor or ceiling, so what the loop reads is kept in locals
        int width = render.ViewWidth;
        long viewx = render.ViewX, viewy = render.ViewY;
        ulong mapwidth = map.MapWidth, mapheight = map.MapHeight;
        int edgewall = map.EdgeWall;
        bool shaded = lighting.Shading;
        bool fillbare = (lighting.HasZones || actorLights.HasLights) && !behind;    // tiles with no texture are cast too
        long[] dirxs = flatdirx, dirys = flatdiry;
        StartCovers(width, from);
        int[] blocktop = blockTop, blockbottom = blockBottom;

        unsafe
        {
            byte* dest = (byte*)render.VbufPtr + render.ScreenOfs;
            for (int y = from; y <= to; y++)
            {
                // the row half a story (times halves) above or below the horizon at this distance
                long nx = (long)(numerator / Math.Abs(y + 0.5 - render.CenterY));
                int shadeofs = lighting.ShadeOffset(nx);
                byte* row = dest + y * pitch;

                // what's kept from the tile, and the light cell, the last pixel was on
                long lasttile = -1;
                TextureAsset? lasttexture = null;
                byte[] data = [];
                bool square = false, inwall = false;
                long lightcx = -1, lightcy = -1, lighttile = -1;
                byte[] light = Lighting.NoShade;

                for (int x = 0; x < width; x++)
                {
                    // a row the walls painted here is theirs
                    if (y >= blocktop[x] && (y <= blockbottom[x] || NextCover(x, y)))
                        continue;

                    long px = viewx + (nx * dirxs[x] >> 16);
                    long py = viewy + (nx * dirys[x] >> 16);
                    long tilex = px >> MapConstants.TileShift, tiley = py >> MapConstants.TileShift;
                    if ((ulong)tilex >= mapwidth || (ulong)tiley >= mapheight)
                        continue;

                    long tile = tiley * (long)mapwidth + tilex;
                    if (tile != lasttile)
                    {
                        lasttile = tile;
                        lasttexture = flats[tile];
                        data = lasttexture?.RawData ?? [];
                        square = lasttexture is { Width: GameConstants.TextureSize, Height: GameConstants.TextureSize };
                        inwall = lasttexture == null && IsWallForFlats(map.TileMap[tilex, tiley], edgewall)
                            && (floor || !map.CeilingOverBlocks((int)tilex, (int)tiley));
                    }
                    var texture = lasttexture;

                    // A wall's tile rarely has a flat, but the rows just past its face (where its post
                    // rounds short of the true edge) land on it: they take the tile the ray came from.
                    // Not the solid edge round an open map: it draws no post, so its whole tile would
                    // take the last texels before it, smeared. Nor a wall the ceiling is higher than:
                    // its tile's whole ceiling shows over it, and with no flat that's bare
                    if (inwall && FlatBeforeWall(dirxs[x], dirys[x], ref px, ref py, ref tilex, ref tiley))
                    {
                        tile = tiley * (long)mapwidth + tilex;
                        texture = flats[tile];
                    }

                    byte pixel = color;
                    if (texture != null)
                    {
                        // a scrolled tile shows the texel that's moved here from west and north of it
                        long tx = px, ty = py;
                        if (scrollx != null)
                        {
                            tx -= scrollx[tile];
                            ty -= scrolly![tile];
                        }
                        int u = FlatFine(tx), v = FlatFine(ty);
                        pixel = square && texture == lasttexture
                            ? data[(u & GameConstants.TextureMask) | (v >> GameConstants.TextureShift)]   // 64x64: column u >> 6, row v >> 6
                            : FlatTexel(texture, u, v);
                    }

                    // No texture, or a see-through pixel (FlatMask, as sprites have): the tile's own
                    // sky (unshaded, as the level's is), else the color, or the level's sky, shows
                    bool bare = texture == null || pixel == FlatMask;
                    if (bare && skies != null && skies[tile] != 0 && TileSkyPixel(skies[tile] - 1, x, y, floor, out pixel))
                    {
                        row[x] = pixel;
                        continue;
                    }
                    if (bare && !fillbare)
                        continue;
                    if (bare)
                        pixel = color;

                    // unshaded, the light is NoShade from 0: the pixel itself
                    if (shaded)
                    {
                        // the light's the same over a light cell (Lighting.LightAt)
                        long cx = px >> Lighting.CellGlobalShift, cy = py >> Lighting.CellGlobalShift;
                        if (cx != lightcx || cy != lightcy || tile != lighttile)
                        {
                            lightcx = cx;
                            lightcy = cy;
                            lighttile = tile;
                            light = lighting.LightAt((int)tile, px, py);
                        }
                        pixel = light[shadeofs + pixel];
                    }
                    row[x] = pixel;
                }
            }
        }
    }

    /*
    ====================
    =
    = Ceiling clipping
    =
    = With a sky over the level (or tiles' own skies) the ceiling isn't opaque everywhere, so the
    = walls aren't cut off at it (WallPosts.StartFrame's OpaqueCeiling). Where it has a flat (or,
    = with no sky behind, its plain color) it still hides what's above it: a wall's rows above the
    = ceiling's height that look up through it there take the ceiling's pixel, just as DrawFlats
    = would draw it (CeilingHides).
    =
    ====================
    */

    /// <summary>This frame's ceiling is opaque in places only: walls above it ask CeilingHides, row by row</summary>
    internal bool CeilingClips { get; private set; }

    TextureAsset?[] clipFlats = [];
    double clipNumerator;
    bool clipFillBare;

    /// <summary>Gets CeilingClips ready for the frame, after VGAClearScreen and WallPosts.StartFrame</summary>
    internal void StartCeilingClip()
    {
        CeilingClips = false;
        if (render.OpaqueCeiling || CeilingStories * GameConstants.TextureSize <= render.ViewEyeZ)
            return;                     // clipped whole (WallPosts), or never seen
        bool showCeilings = ShowCeilings();
        if (skyBehind && !(map.HasCeilingFlats && showCeilings))
            return;                     // nothing but sky over the walls
        clipFlats = showCeilings ? map.CeilingFlat : NoFlats(map.CeilingFlat.Length);
        clipNumerator = render.HeightNumerator * 32.0 * CeilingHalves;
        clipFillBare = (lighting.HasZones || actorLights.HasLights) && !skyBehind;
        SetupFlatColumns();
        CeilingClips = true;
    }

    /// <summary>
    /// Whether the level's ceiling is in front of whatever's above its height on row y of column
    /// x (a row above the horizon), and if so the pixel DrawFlats draws there: false where it
    /// shows a sky (the level's, or the tile's own), which is behind everything.
    /// </summary>
    internal bool CeilingHides(int x, int y, out byte pixel)
    {
        pixel = 0;
        if ((uint)x >= (uint)flatdirx.Length)
            return false;
        long nx = (long)(clipNumerator / Math.Abs(y + 0.5 - render.CenterY));
        long px = render.ViewX + (nx * flatdirx[x] >> 16), py = render.ViewY + (nx * flatdiry[x] >> 16);
        long tilex = px >> MapConstants.TileShift, tiley = py >> MapConstants.TileShift;
        long tile = -1;
        TextureAsset? texture = null;
        byte texel = CeilingColor;
        if ((ulong)tilex < map.MapWidth && (ulong)tiley < map.MapHeight)
        {
            // as DrawFlats: rows just past a wall's face take the tile the ray came from
            tile = tiley * (long)map.MapWidth + tilex;
            texture = clipFlats[tile];
            if (texture == null && IsWallForFlats(map.TileMap[tilex, tiley], map.EdgeWall)
                && !map.CeilingOverBlocks((int)tilex, (int)tiley)
                && FlatBeforeWall(flatdirx[x], flatdiry[x], ref px, ref py, ref tilex, ref tiley))
            {
                tile = tiley * (long)map.MapWidth + tilex;
                texture = clipFlats[tile];
            }
            if (texture != null)
            {
                long tx = px, ty = py;
                if (map.Scrollers.AnyCeilings)
                {
                    tx -= map.Scrollers.CeilingX[tile];
                    ty -= map.Scrollers.CeilingY[tile];
                }
                texel = FlatTexel(texture, FlatFine(tx), FlatFine(ty));
            }
        }

        if (texture == null || texel == FlatMask)
        {
            // bare: a sky shows through, else the plain ceiling, cast in the light or as VGAClearScreen filled it
            if (tile >= 0 && map.HasCeilingSkies && map.CeilingSky[tile] != 0 || skyBehind)
                return false;
            if (!clipFillBare || tile < 0)
            {
                pixel = lighting.LightRow[FlatRowShadeOffset(y, CeilingHalves) + CeilingColor];
                return true;
            }
            texel = CeilingColor;
        }
        pixel = lighting.Shading ? lighting.LightAt((int)tile, px, py)[lighting.ShadeOffset(nx) + texel] : texel;
        return true;
    }

    /// <summary>
    /// Where a global x or y is across its tile, 0 to 4,095 (GameConstants.FineMask), for
    /// FlatTexel: fine enough for every texel of a flat up to 4,096 across. Its top 6 bits are
    /// the 64-texel spot vanilla took.
    /// </summary>
    internal static int FlatFine(long global) => (int)(global >> (MapConstants.TileShift - GameConstants.FineBits)) & GameConstants.FineMask;

    /// <summary>
    /// A flat's texel u across and v down a tile (each 0 to 4,095, FlatFine), of any size of
    /// texture: the whole texture fits the tile. For a 64x64 one, column u >> 6 and row v >> 6.
    /// </summary>
    internal static byte FlatTexel(TextureAsset texture, int u, int v)
    {
        int height = texture.Height;
        return texture.RawData[(int)((long)u * texture.Width >> GameConstants.FineBits) * height + (int)((long)v * height >> GameConstants.FineBits)];
    }

    //
    // The covers (RenderState: the rows each column's walls painted) DrawFlats is going down past:
    // each column's, sorted by top, and the first that doesn't end above the row it's on (a top
    // of int.MaxValue when there are no more)
    //
    int[] blockTop = [], blockBottom = [], blockIndex = [];

    // Sorts each column's covers, and finds the first that doesn't end above row from
    void StartCovers(int width, int from)
    {
        if (blockTop.Length < width)
        {
            blockTop = new int[width];
            blockBottom = new int[width];
            blockIndex = new int[width];
        }
        bool traced = render.CoverCount.Length >= width;
        for (int x = 0; x < width; x++)
        {
            if (traced)
                SortCovers(x);
            blockIndex[x] = -1;
            blockTop[x] = blockBottom[x] = -1;      // ends above every row: NextCover finds the first
            NextCover(x, from);
        }
    }

    /// <summary>
    /// Moves column x on to its first cover that doesn't end above row y; true if that one has
    /// row y in it (it's painted), false if it starts lower or there's none left.
    /// </summary>
    bool NextCover(int x, int y)
    {
        int count = x < render.CoverCount.Length ? render.CoverCount[x] : 0;
        int first = x * RenderState.MaxCovers, i = blockIndex[x];
        while (++i < count && render.CoverBottom[first + i] < y) { }
        blockIndex[x] = i;
        if (i >= count)
        {
            blockTop[x] = blockBottom[x] = int.MaxValue;
            return false;
        }
        blockTop[x] = render.CoverTop[first + i];
        blockBottom[x] = render.CoverBottom[first + i];
        return blockTop[x] <= y;
    }

    // Sorts column x's covers by top
    void SortCovers(int x)
    {
        int[] tops = render.CoverTop, bottoms = render.CoverBottom;
        int first = x * RenderState.MaxCovers, last = first + render.CoverCount[x];
        for (int i = first + 1; i < last; i++)
        {
            int top = tops[i], bottom = bottoms[i];
            int j = i;
            for (; j > first && tops[j - 1] > top; j--)
            {
                tops[j] = tops[j - 1];
                bottoms[j] = bottoms[j - 1];
            }
            tops[j] = top;
            bottoms[j] = bottom;
        }
    }

    /// <summary>
    /// Whether a tile with no flat is a wall's, whose rows just past its face take the tile the ray
    /// came from (FlatBeforeWall). Not the solid edge round an open map, and not a door's: its floor
    /// and ceiling are open in front of the slab, and with no flat they're the color (or the sky)
    /// as on any other bare tile, not the next tile's texels smeared across the doorway.
    /// </summary>
    static bool IsWallForFlats(int tile, int edgewall) => tile != 0 && tile != edgewall && (tile & GameConstants.BitDoor) == 0;

    /// <summary>
    /// Moves a flat point (px, py) in a wall's tile back to the edge of the tile its ray (dirx, diry)
    /// entered through, and to that tile; false when the eye is in the wall's tile itself.
    /// </summary>
    bool FlatBeforeWall(long dirx, long diry, ref long px, ref long py, ref long tilex, ref long tiley)
    {
        long eyetilex = render.ViewX >> MapConstants.TileShift, eyetiley = render.ViewY >> MapConstants.TileShift;
        if (eyetilex == tilex && eyetiley == tiley)
            return false;

        // how far into the tile the point is from the side the ray came in on, along each axis;
        // the side crossed last is the one it entered by
        long tilesize = 1L << MapConstants.TileShift;
        long left = tilex << MapConstants.TileShift, top = tiley << MapConstants.TileShift;
        long intox = dirx > 0 ? px - left : left + tilesize - px;
        long intoy = diry > 0 ? py - top : top + tilesize - py;
        bool crossedx = eyetiley == tiley
            || eyetilex != tilex && intox * Math.Abs(diry) < intoy * Math.Abs(dirx);

        if (crossedx)
        {
            tilex += dirx > 0 ? -1 : 1;
            px = dirx > 0 ? left - 1 : left + tilesize;
        }
        else
        {
            tiley += diry > 0 ? -1 : 1;
            py = diry > 0 ? top - 1 : top + tilesize;
        }
        return (ulong)tilex < map.MapWidth && (ulong)tiley < map.MapHeight;
    }

    // ShadeOffset for screen row y of a floor or ceiling halves half stories from the eye (as DrawFlats)
    // How far the floor, and the ceiling at the top of the level's walls, are from the eye, in half stories
    internal double FloorHalves => EyeHalves(0);
    internal double CeilingHalves => EyeHalves(CeilingStories * GameConstants.TextureSize);

    // The level's ceiling (the top of its walls), in stories up from the player's floor
    int CeilingStories => map.LevelWallStories - map.Story + 1;

    int FlatRowShadeOffset(int y, double halves) =>
        lighting.Shading ? lighting.ShadeOffset((long)(render.HeightNumerator * 32.0 * halves / Math.Abs(y + 0.5 - render.CenterY))) : 0;
}
