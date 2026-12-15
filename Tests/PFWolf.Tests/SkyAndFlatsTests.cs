using System.Runtime.InteropServices;
using PFWolf.Assets;
using PFWolf.Constants;

namespace PFWolf.Tests;

public class SkyAndFlatsTests
{
    private const int Width = 8, Height = 10;

    private byte[] _screen = null!;
    private GCHandle _pinned;
    private RenderState _render = null!;
    private Lighting _lighting = null!;
    private SkyAndFlats _sky = null!;

    [SetUp]
    public void MakeView()
    {
        // An 8x10 view of color 1, looking east from the middle of tile (10, 10), eyes half a story up
        _screen = Enumerable.Repeat((byte)1, Width * Height).ToArray();
        _pinned = GCHandle.Alloc(_screen, GCHandleType.Pinned);
        var video = new VideoManager(new Lazy<AssetManager>(() => throw new InvalidOperationException("no assets in this test")))
        {
            BufferPitch = Width,
            YLookup = Enumerable.Range(0, Height).Select(y => (uint)(y * Width)).ToArray(),
        };
        _render = new RenderState(new TextureAsset { RawData = new byte[64 * 64] }, Lighting.NoShade)
        {
            VbufPtr = _pinned.AddrOfPinnedObject(),
            ViewWidth = Width, ViewHeight = Height, CenterY = Height / 2, BaseCenterY = Height / 2,
            ViewX = (int)(10.5 * MapConstants.TileGlobal), ViewY = (int)(10.5 * MapConstants.TileGlobal),
            HeightNumerator = 0x10000, PixelAngle = new short[Width], ViewEyeZ = 32,
        };
        _lighting = new Lighting(null!, video, null!, new LightingHooks(() => 0, () => { }, _ => { }));
        _lighting.SetShading(null);
        var actorLights = new ActorLights(null!, null!, _lighting, new GameSession());
        _map = new MapManager(new Lazy<AssetManager>(() => throw new InvalidOperationException("no assets in this test")), null!, new GameSession(), null)
        {
            // No level is loaded: an open one with no walls, which DrawFlats reads where a tile has no flat
            TileMap = new ushort[MapConstants.ClassicMapSize, MapConstants.ClassicMapSize],
        };
        _sky = new SkyAndFlats(null!, null!, video, _map, _lighting, actorLights, _render, new GameSession(), _ => null);
    }

    [TearDown]
    public void Unpin() => _pinned.Free();

    private MapManager _map = null!;

    private byte At(int x, int y) => _screen[y * Width + x];

    [TestCase(32, 0.0)]         // at the eyes
    [TestCase(0, 1.0)]          // the floor: half a story down
    [TestCase(128, 3.0)]        // the top of a two-story wall
    public void Distances_Up_Or_Down_From_The_Eyes_Are_In_Half_Stories(int z, double halves)
    {
        Assert.That(_sky.EyeHalves(z), Is.EqualTo(halves));
    }

    [Test]
    public void The_Ceiling_Is_At_The_Top_Of_The_Levels_Walls()
    {
        Assert.That((_sky.FloorHalves, _sky.CeilingHalves), Is.EqualTo((1.0, 1.0)));
        _map.LevelWallStories = 2;
        Assert.That(_sky.CeilingHalves, Is.EqualTo(3.0));
    }

    [Test]
    public void A_Floor_Flat_Is_Drawn_Below_The_Horizon_And_Nothing_Above()
    {
        // Arrange: every tile's floor color 7
        var stone = new TextureAsset { Width = 64, Height = 64, RawData = Enumerable.Repeat((byte)7, 64 * 64).ToArray() };
        var flats = Enumerable.Repeat<TextureAsset?>(stone, MapConstants.ClassicMapArea).ToArray();

        // Act
        _sky.SetupFlatColumns();
        _sky.DrawFlats(flats, 3, Height / 2, Height - 1, _sky.FloorHalves, behind: false);

        // Assert: the rows nearest the horizon look off the map (left as they were); the near ones are the flat
        Assert.That(Enumerable.Range(0, Height / 2).All(y => Enumerable.Range(0, Width).All(x => At(x, y) == 1)), Is.True);
        Assert.That(Enumerable.Range(Height - 2, 2).All(y => Enumerable.Range(0, Width).All(x => At(x, y) == 7)), Is.True);
    }

    [Test]
    public void Rows_The_Walls_Painted_Are_Left_As_They_Are()
    {
        // Arrange: every tile's floor color 7; column 2's walls painted the bottom row and rows 0
        // to 4 (noted out of order), column 5's rows 3 to 9 (the whole floor), the rest nothing
        var stone = new TextureAsset { Width = 64, Height = 64, RawData = Enumerable.Repeat((byte)7, 64 * 64).ToArray() };
        var flats = Enumerable.Repeat<TextureAsset?>(stone, MapConstants.ClassicMapArea).ToArray();
        _render.SizeCovers(Width);
        _render.Cover(2, 9, 9);
        _render.Cover(2, 0, 4);
        _render.Cover(5, 3, 9);

        // Act
        _sky.SetupFlatColumns();
        _sky.DrawFlats(flats, 3, Height / 2, Height - 1, _sky.FloorHalves, behind: false);

        // Assert: the near rows are the flat, but where the walls painted
        Assert.That((At(1, 8), At(1, 9)), Is.EqualTo(((byte)7, (byte)7)));
        Assert.That((At(2, 8), At(2, 9)), Is.EqualTo(((byte)7, (byte)1)));
        Assert.That((At(5, 8), At(5, 9)), Is.EqualTo(((byte)1, (byte)1)));
    }

    [TestCase(false, (byte)7)]      // a wall's tile: the rows on it take the flat in front of its face
    [TestCase(true, (byte)1)]       // the solid edge round an open map draws nothing: its tile's own (none) shows
    public void Rows_On_A_Walls_Tile_Take_The_Flat_In_Front_Unless_It_Is_The_Maps_Sealed_Edge(bool edge, byte shown)
    {
        // Arrange: looking east along row 10, floor flats of color 7 up to tile 18, then walls with
        // none from tile 19 (row 8 lands at x 19.6, row 9 at 17.6)
        const ushort WallId = 90;
        var stone = new TextureAsset { Width = 64, Height = 64, RawData = Enumerable.Repeat((byte)7, 64 * 64).ToArray() };
        var flats = new TextureAsset?[MapConstants.ClassicMapArea];
        for (int x = 0; x < 19; x++)
            flats[10 * MapConstants.ClassicMapSize + x] = stone;
        for (int x = 19; x < MapConstants.ClassicMapSize; x++)
            _map.TileMap[x, 10] = WallId;
        if (edge)
            _map.EdgeWall = WallId;

        // Act
        _sky.SetupFlatColumns();
        _sky.DrawFlats(flats, 3, Height / 2, Height - 1, _sky.FloorHalves, behind: false);

        // Assert
        Assert.That((At(0, 8), At(0, 9)), Is.EqualTo((shown, (byte)7)));
    }

    [TestCase(0, 0, (byte)7)]       // as tall as the level's walls: its rows take the ceiling in front of its face
    [TestCase(3, 0, (byte)7)]       // its own block, up to the ceiling
    [TestCase(1, 0, (byte)1)]       // lower: the ceiling shows over it, its tile's own (none)
    [TestCase(1, 3, (byte)7)]       // ...but not where a second block is up there
    public void A_Walls_Tile_Takes_The_Ceiling_In_Front_Only_If_It_Reaches_It(int stop, int upper, byte shown)
    {
        // Arrange: three-story walls, looking east along row 10: ceiling flats of color 7 up to the
        // tile the top row lands on, then walls with none
        _map.LevelWallStories = 3;
        _sky.SetupFlatColumns();
        var stone = new TextureAsset { Width = 64, Height = 64, RawData = Enumerable.Repeat((byte)7, 64 * 64).ToArray() };
        var flats = new TextureAsset?[MapConstants.ClassicMapArea];
        int wall = (int)(_render.ViewX + (long)(_render.HeightNumerator * 32.0 * _sky.CeilingHalves / (Height / 2 - 0.5))) >> MapConstants.TileShift;
        Assert.That(wall, Is.InRange(12, MapConstants.ClassicMapSize - 2), "row 0 should land on the map, past the eye");
        for (int x = 0; x < wall; x++)
            flats[10 * MapConstants.ClassicMapSize + x] = stone;
        for (int x = wall; x < MapConstants.ClassicMapSize; x++)
        {
            _map.TileMap[x, 10] = 90;
            _map.BlockStarts[x, 10] = (byte)(stop == 0 ? 0 : 1);
            _map.BlockStops[x, 10] = (byte)stop;
            _map.UpperStarts[x, 10] = _map.UpperStops[x, 10] = (byte)upper;
        }

        // Act
        _sky.DrawFlats(flats, 3, 0, 0, _sky.CeilingHalves, behind: false);

        // Assert
        Assert.That(At(0, 0), Is.EqualTo(shown));
    }

    [Test]
    public void Where_A_Tile_Has_No_Flat_The_Color_Under_It_Stays()
    {
        // Act: no flats anywhere, and no light zones or actor light to recolor it
        _sky.SetupFlatColumns();
        _sky.DrawFlats(new TextureAsset?[MapConstants.ClassicMapArea], 3, Height / 2, Height - 1, _sky.FloorHalves, behind: false);

        // Assert
        Assert.That(_screen.All(pixel => pixel == 1), Is.True);
    }

    [TestCase(8, 0, -8, 0)]         // moved 8 texels east: each pixel shows the texel 8 west of it
    [TestCase(0, 5, 0, -5)]         // moved 5 south: the texel 5 north of it
    public void A_Scrolled_Flat_Shows_The_Texel_That_Has_Moved_There(int east, int south, int du, int dv)
    {
        // Arrange: a flat whose texel (u, v) is u * 2 + v % 2, so both ways show; every tile moved
        var ramp = new TextureAsset { Width = 64, Height = 64, RawData = new byte[64 * 64] };
        for (int u = 0; u < 64; u++)
            for (int v = 0; v < 64; v++)
                ramp.RawData[u * 64 + v] = (byte)(u * 2 + v % 2 == SkyAndFlats.FlatMask ? 0 : u * 2 + v % 2);
        var flats = Enumerable.Repeat<TextureAsset?>(ramp, MapConstants.ClassicMapArea).ToArray();
        var none = new int[MapConstants.ClassicMapArea];
        var scrollx = Enumerable.Repeat(east * 1024, MapConstants.ClassicMapArea).ToArray();
        var scrolly = Enumerable.Repeat(south * 1024, MapConstants.ClassicMapArea).ToArray();
        _sky.SetupFlatColumns();
        _sky.DrawFlats(flats, 3, Height / 2, Height - 1, _sky.FloorHalves, behind: false, none, none);
        var still = (byte[])_screen.Clone();

        // Act
        _sky.DrawFlats(flats, 3, Height / 2, Height - 1, _sky.FloorHalves, behind: false, scrollx, scrolly);

        // Assert: the near rows' texels are the unscrolled ones, offset
        for (int y = Height - 2; y < Height; y++)
            for (int x = 0; x < Width; x++)
            {
                int u = still[y * Width + x] / 2, v = still[y * Width + x] % 2;
                int expected = ((u + du) & 63) * 2 + ((v + dv) & 1);
                Assert.That(At(x, y), Is.EqualTo(expected), $"pixel {x},{y}");
            }
    }

    [TestCase(0, 0)]
    [TestCase(0x8000, 2048)]                // half way across a tile
    [TestCase(0x10010, 1)]                  // only the part within its tile, in 16ths of a 64th
    [TestCase(-0x10, 4095)]                 // just west of a tile's edge: the far side of the one before
    public void A_Flat_Spot_Is_One_Of_4096_Across_Its_Tile(long global, int fine)
    {
        Assert.That(SkyAndFlats.FlatFine(global), Is.EqualTo(fine));
    }

    [TestCase(64, 5 * 64 + 30, 7 * 64 + 1, 5, 7)]      // 64x64: u >> 6, v >> 6, as vanilla
    [TestCase(128, 32, 32, 1, 1)]                      // 128x128: every texel, not every other
    [TestCase(128, 4095, 4095, 127, 127)]
    [TestCase(96, 4095, 0, 95, 0)]                     // any size fits the tile
    public void A_Flats_Texel_Is_Where_The_Spot_Is_On_Any_Size_Of_Flat(int size, int u, int v, int column, int row)
    {
        var flat = new TextureAsset { Width = size, Height = size, RawData = new byte[size * size] };
        flat.RawData[column * size + row] = 9;
        Assert.That(SkyAndFlats.FlatTexel(flat, u, v), Is.EqualTo(9));
    }

    [Test]
    public void A_128_Flat_Of_Doubled_Texels_Draws_As_The_64_Flat_It_Was_Made_From()
    {
        // Arrange: a 64x64 flat of many colors, and the same at 128x128, each texel 2x2
        var small = new TextureAsset { Width = 64, Height = 64, RawData = new byte[64 * 64] };
        for (int u = 0; u < 64; u++)
            for (int v = 0; v < 64; v++)
                small.RawData[u * 64 + v] = (byte)((u * 7 + v * 3) % 200 + 2);
        var big = new TextureAsset { Width = 128, Height = 128, RawData = new byte[128 * 128] };
        for (int u = 0; u < 128; u++)
            for (int v = 0; v < 128; v++)
                big.RawData[u * 128 + v] = small.RawData[u / 2 * 64 + v / 2];
        _render.PixelAngle = Enumerable.Range(0, Width).Select(x => (short)((x - Width / 2) * 37)).ToArray();
        _sky.SetupFlatColumns();

        // Act
        _sky.DrawFlats(Enumerable.Repeat<TextureAsset?>(small, MapConstants.ClassicMapArea).ToArray(), 3, Height / 2, Height - 1, _sky.FloorHalves, behind: false);
        var fromSmall = (byte[])_screen.Clone();
        _sky.DrawFlats(Enumerable.Repeat<TextureAsset?>(big, MapConstants.ClassicMapArea).ToArray(), 3, Height / 2, Height - 1, _sky.FloorHalves, behind: false);

        // Assert
        Assert.That(_screen, Is.EqualTo(fromSmall));
        Assert.That(fromSmall.Skip((Height - 2) * Width).Distinct().Count(), Is.GreaterThan(1), "the near rows should show more than one texel");
    }

    // A floor sky five rows tall whose row r is color 10 + r, in every column
    private SkyAndFlats FloorSkyView(bool mirror)
    {
        var picture = new TextureAsset { Width = 64, Height = 5, RawData = new byte[64 * 5] };
        for (int u = 0; u < 64; u++)
            for (int r = 0; r < 5; r++)
                picture.RawData[u * 5 + r] = (byte)(10 + r);
        var video = new VideoManager(new Lazy<AssetManager>(() => throw new InvalidOperationException("no assets in this test")))
        {
            BufferPitch = Width,
            YLookup = Enumerable.Range(0, Height).Select(y => (uint)(y * Width)).ToArray(),
        };
        return new SkyAndFlats(null!, null!, video, _map, _lighting, new ActorLights(null!, null!, _lighting, new GameSession()),
            _render, new GameSession(), name => name == "RIVER" ? picture : null)
        {
            LevelFloorSky = "RIVER",
            FloorSkyMirror = mirror,
        };
    }

    [TestCase(false, new byte[] { 10, 11, 12, 13, 14 })]   // its top row at the horizon, running down
    [TestCase(true, new byte[] { 14, 13, 12, 11, 10 })]    // mirrored: its bottom row at the horizon
    public void A_Floor_Sky_Fills_The_View_Below_The_Horizon(bool mirror, byte[] rows)
    {
        // Arrange
        var view = FloorSkyView(mirror);

        // Act
        Assert.That(view.LoadFloorSky(), Is.True);
        view.DrawFloorSky();

        // Assert: above the horizon as it was; below, the floor sky's rows in every column
        Assert.That(Enumerable.Range(0, Height / 2).All(y => Enumerable.Range(0, Width).All(x => At(x, y) == 1)), Is.True);
        for (int y = Height / 2; y < Height; y++)
            Assert.That(Enumerable.Range(0, Width).Select(x => At(x, y)), Is.All.EqualTo(rows[y - Height / 2]), $"row {y}");
    }

    // What VGAClearScreen notes once it's drawn the floor sky behind the flats
    private static void FloorSkyBehind(SkyAndFlats view, bool behind) =>
        typeof(SkyAndFlats).GetField("floorSkyBehind", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
            .SetValue(view, behind);

    [Test]
    public void A_Floor_Cap_With_No_Texture_Takes_The_Levels_Floor_Sky_Below_The_Horizon()
    {
        // Arrange: the floor sky drawn behind this frame (its row r is 10 + r)
        var view = FloorSkyView(mirror: false);
        view.LoadFloorSky();
        FloorSkyBehind(view, true);

        // Act
        bool below = view.LevelFloorSkyAt(2, Height / 2 + 1, out byte pixel);
        bool above = view.LevelFloorSkyAt(2, Height / 2 - 1, out _);

        // Assert: what DrawFloorSky draws there; nothing above the horizon
        Assert.That((below, pixel), Is.EqualTo((true, (byte)11)));
        Assert.That(above, Is.False);
    }

    [Test]
    public void With_No_Floor_Sky_Behind_A_Floor_Cap_Keeps_Its_Color()
    {
        var view = FloorSkyView(mirror: false);
        view.LoadFloorSky();
        FloorSkyBehind(view, false);

        Assert.That(view.LevelFloorSkyAt(2, Height / 2 + 1, out _), Is.False);
    }

    [Test]
    public void No_Floor_Sky_Or_None_Loads_Nothing()
    {
        var view = FloorSkyView(mirror: false);
        view.LevelFloorSky = "none";
        Assert.That(view.LoadFloorSky(), Is.False);
        view.LevelFloorSky = null;
        Assert.That(view.LoadFloorSky(), Is.False);
    }

    [Test]
    public void Where_A_Floor_Tile_Has_No_Flat_The_Floor_Sky_Shows()
    {
        // Arrange: the floor sky drawn, then no flats anywhere, drawn over it with the sky behind
        var view = FloorSkyView(mirror: false);
        view.LoadFloorSky();
        view.DrawFloorSky();
        var sky = (byte[])_screen.Clone();

        // Act
        view.SetupFlatColumns();
        view.DrawFlats(new TextureAsset?[MapConstants.ClassicMapArea], 3, Height / 2, Height - 1, view.FloorHalves, behind: true);

        // Assert
        Assert.That(_screen, Is.EqualTo(sky));
    }

    // A view whose tiles all have ceiling sky DAY (MapManager.TileSkies slot 1): a picture five
    // rows tall whose row r is color 20 + r, in every column
    private SkyAndFlats TileSkyView()
    {
        var picture = new TextureAsset { Width = 64, Height = 5, RawData = new byte[64 * 5] };
        for (int u = 0; u < 64; u++)
            for (int r = 0; r < 5; r++)
                picture.RawData[u * 5 + r] = (byte)(20 + r);
        _map.TileSkies.Add("DAY");
        _map.CeilingSky = Enumerable.Repeat((byte)1, MapConstants.ClassicMapArea).ToArray();
        _map.HasCeilingSkies = true;
        var video = new VideoManager(new Lazy<AssetManager>(() => throw new InvalidOperationException("no assets in this test")))
        {
            BufferPitch = Width,
            YLookup = Enumerable.Range(0, Height).Select(y => (uint)(y * Width)).ToArray(),
        };
        return new SkyAndFlats(null!, null!, video, _map, _lighting, new ActorLights(null!, null!, _lighting, new GameSession()),
            _render, new GameSession(), name => name == "DAY" ? picture : null);
    }

    [Test]
    public void A_Tiles_Own_Sky_Shows_Through_Its_Ceiling()
    {
        // Arrange
        var view = TileSkyView();

        // Act: no ceiling flats, nothing behind
        view.SetupFlatColumns();
        view.LoadTileSkies();
        view.DrawFlats(new TextureAsset?[MapConstants.ClassicMapArea], 3, 0, Height / 2 - 1, view.CeilingHalves, behind: false,
            skies: _map.CeilingSky, floor: false);

        // Assert: the near ceiling rows are the sky's rows, stretched to the view above the horizon; below it's as it was
        for (int y = 0; y < 2; y++)
            Assert.That(Enumerable.Range(0, Width).Select(x => At(x, y)), Is.All.EqualTo(20 + y), $"row {y}");
        Assert.That(Enumerable.Range(Height / 2, Height / 2).All(y => Enumerable.Range(0, Width).All(x => At(x, y) == 1)), Is.True);
    }

    [TestCase((byte)7, (byte)7)]                  // a solid ceiling flat covers the tile's sky
    [TestCase(SkyAndFlats.FlatMask, (byte)20)]    // its see-through pixels show it
    public void A_Ceiling_Flat_Is_Drawn_Over_A_Tiles_Own_Sky(byte texel, byte shown)
    {
        // Arrange
        var view = TileSkyView();
        var lattice = new TextureAsset { Width = 64, Height = 64, RawData = Enumerable.Repeat(texel, 64 * 64).ToArray() };

        // Act
        view.SetupFlatColumns();
        view.LoadTileSkies();
        view.DrawFlats(Enumerable.Repeat<TextureAsset?>(lattice, MapConstants.ClassicMapArea).ToArray(), 3, 0, Height / 2 - 1, view.CeilingHalves,
            behind: false, skies: _map.CeilingSky, floor: false);

        // Assert
        Assert.That(Enumerable.Range(0, Width).Select(x => At(x, 0)), Is.All.EqualTo(shown));
    }

    [Test]
    public void A_Tile_Sky_That_Cannot_Be_Found_Leaves_The_Ceiling_As_It_Was()
    {
        // Arrange: the tiles name a sky there's no picture for
        var view = TileSkyView();
        _map.TileSkies[0] = "MISSING";

        // Act
        view.SetupFlatColumns();
        view.LoadTileSkies();
        view.DrawFlats(new TextureAsset?[MapConstants.ClassicMapArea], 3, 0, Height / 2 - 1, view.CeilingHalves, behind: false,
            skies: _map.CeilingSky, floor: false);

        // Assert
        Assert.That(_screen.All(pixel => pixel == 1), Is.True);
    }

    [Test]
    public void A_Flats_See_Through_Pixels_Leave_What_Is_There()
    {
        // Arrange: a see-through flat
        var grate = new TextureAsset { Width = 64, Height = 64, RawData = Enumerable.Repeat(SkyAndFlats.FlatMask, 64 * 64).ToArray() };

        // Act
        _sky.SetupFlatColumns();
        _sky.DrawFlats(Enumerable.Repeat<TextureAsset?>(grate, MapConstants.ClassicMapArea).ToArray(), 3, Height / 2, Height - 1, _sky.FloorHalves, behind: false);

        // Assert
        Assert.That(_screen.All(pixel => pixel == 1), Is.True);
    }
}
