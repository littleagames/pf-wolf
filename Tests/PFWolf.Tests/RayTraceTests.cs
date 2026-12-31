using PFWolf.Assets;
using PFWolf.Constants;
using PFWolf.Enums;

namespace PFWolf.Tests;

public class RayTraceTests
{
    private const int Tile = 1 << MapConstants.TileShift;

    private MapManager _map = null!;
    private RenderState _render = null!;
    private RayTrace _trace = null!;

    [SetUp]
    public void Make()
    {
        _map = new MapManager(new Lazy<AssetManager>(() => throw new InvalidOperationException("no assets in this test")), null!, new GameSession(), null)
        {
            Spotvis = new bool[MapConstants.ClassicMapSize, MapConstants.ClassicMapSize],
            Seen = new SeenFlags[MapConstants.ClassicMapSize, MapConstants.ClassicMapSize],
        };
        _render = new RenderState(new TextureAsset { RawData = new byte[64 * 64] }, Lighting.NoShade);
        _trace = new RayTrace(_map, null!, null!, null!, null!, _render);
    }

    [Test]
    public void Crossing_A_Vertical_Edge_Marks_The_Tile_Seen_And_Steps_On()
    {
        // Arrange: heading east into column 5, the ray at y 7.5 tiles, rising a quarter tile a column
        (_render.XTile, _render.XTileStep, _render.YIntercept) = (5, 1, 7 * Tile + Tile / 2);
        _render.YIntTile = _render.YIntercept >> MapConstants.TileShift;

        // Act
        _trace.PassVert(-Tile / 4);

        // Assert
        Assert.That(_map.Spotvis[5, 7], Is.True);
        Assert.That((_render.XTile, _render.YIntercept, _render.YIntTile), Is.EqualTo(((short)6, 7 * Tile + Tile / 4, 7)));
    }

    [Test]
    public void Crossing_A_Horizontal_Edge_Does_The_Same_The_Other_Way()
    {
        // Arrange: heading north out of row 9, the ray at x 3.9 tiles, moving right a fifth of a tile a row
        (_render.YTile, _render.YTileStep, _render.XIntercept) = (9, -1, 3 * Tile + Tile * 9 / 10);
        _render.XIntTile = _render.XIntercept >> MapConstants.TileShift;

        // Act
        _trace.PassHoriz(Tile / 5);

        // Assert: it has crossed into column 4
        Assert.That(_map.Spotvis[3, 9], Is.True);
        Assert.That((_render.YTile, _render.XIntTile), Is.EqualTo(((short)8, 4)));
    }

    [Test]
    public void Tiles_Passed_While_Tracing_On_Past_A_Wall_Arent_Seen()
    {
        // Arrange
        _render.PastWall = true;
        (_render.XTile, _render.XTileStep, _render.YIntercept, _render.YIntTile) = (5, 1, 7 * Tile, 7);

        // Act
        _trace.PassVert(0);

        // Assert
        Assert.That(_map.Spotvis[5, 7], Is.False);
    }

    [Test]
    public void Faces_Go_On_The_Automap_Only_From_The_Players_Own_View()
    {
        // Act / Assert
        _trace.MarkSeen(4, 4, SeenFlags.WestFace);
        Assert.That(_map.Seen[4, 4], Is.EqualTo(SeenFlags.None));

        _render.MarkSeen = true;
        _trace.MarkSeen(4, 4, SeenFlags.WestFace);
        _trace.MarkSeen(4, 4, SeenFlags.NorthFace);
        Assert.That(_map.Seen[4, 4], Is.EqualTo(SeenFlags.WestFace | SeenFlags.NorthFace));
    }

    // A door down tile (20, 11), its plane at x 20.5, the trace heading east into it over the edge
    // at y 11 that it shares with the door on tile (20, 10), or north over the one at y 12
    [TestCase(20.25, 1, 11.0, 0.5, 11.125)]     // a quarter tile short of the plane, half as steep
    [TestCase(20.0, 1, 11.0, 1.9, 11.95)]
    [TestCase(20.0, 1, 11.0, 2.5, null)]        // too steep: it's out of the tile before it's there
    [TestCase(20.75, 1, 11.0, 0.5, null)]       // past the plane already (the next door let it by)
    [TestCase(20.75, -1, 11.0, 0.5, 11.125)]    // heading west, it isn't
    [TestCase(20.25, 1, 12.0, -0.5, 11.875)]    // heading north
    public void A_Door_Entered_From_The_One_Beside_It_Is_Met_At_Its_Plane(double at, int tilestep, double edge, double step, double? along)
    {
        static int Fixed(double tiles) => (int)Math.Round(tiles * 0x10000);

        var met = RayTrace.PlaneFromSide(Fixed(20.5), Fixed(at), tilestep, Fixed(edge), Fixed(step), 11);

        Assert.That(met, along is { } y ? Is.EqualTo(Fixed(y)).Within(1) : Is.Null);
    }

    // A ray a twentieth of a degree off straight south, down x 43.5, meeting the side of a wall
    // sliding west out of tile (43, 52): 1,146 tiles a step (End of Destiny's Flame Tunnel crashed)
    [TestCase(37)]
    [TestCase(64)]
    [TestCase(5)]
    public void A_Nearly_Straight_Ray_Meets_A_Sliding_Wall_On_Its_Own_Tile(int part)
    {
        int step = (int)(Tile / Math.Tan(0.05 * Math.PI / 180));
        int face = 52 * Tile + Tile / 4;
        int faredge = (int)(face + (long)step * part / 64);

        Assert.That(RayTrace.OnFace(faredge, step, part, 52), Is.EqualTo(face).Within(1));
    }

    [Test]
    public void A_Ray_That_Misses_The_Tile_By_A_Little_Is_Kept_On_It()
    {
        Assert.That(RayTrace.OnFace(53 * Tile + 300, 0, 0, 52), Is.EqualTo(53 * Tile - 1));
        Assert.That(RayTrace.OnFace(52 * Tile - 300, 0, 0, 52), Is.EqualTo(52 * Tile));
    }
}
