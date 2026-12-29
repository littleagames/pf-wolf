using PFWolf.Assets;
using PFWolf.Editor.Data;
using PFWolf.Editor.Editing;
using PFWolf.Editor.Rendering;

namespace PFWolf.Tests;

/// <summary>The editor's floor codes layer: what each code is marked as, and where areas meet</summary>
public class EditorFloorCodesTests
{
    private const ushort Wall = 1, Area0 = 107, Area1 = 108, Area2 = 109, Ambush = 106, Trigger = 157, EnemyCode = 72, Hidden1 = 163, Door = 90;

    private static MapFloorsTranslation Floors() => new()
    {
        AreaStart = Area0,
        AreaCount = 37,
        Ambush = Ambush,
        SecretExit = Area0,
        HiddenAreaStart = 162,
        Triggers = new() { [Trigger] = "A_VictoryRun" },
        ActorCodes = new() { [EnemyCode] = new() { Drop = "RedCard" } },
    };

    private static MapTiles Tiles(MapFloorsTranslation floors, params (int X, int Y, ushort Value)[] tiles)
    {
        var defs = new MapObjectTranslationAsset
        {
            Walls = { [Wall] = new() { North = "WALL", East = "WALL" } },
            Doors = { [Door] = new() { East = "DOOR", West = "DOOR", North = "SIDE", South = "SIDE", Vertical = true } },
            Floors = floors,
        };
        var document = new MapDocument("MAP01", MapFiles.NewMap("Test", Wall, Area1), properties: new MapProperties());
        foreach (var (x, y, value) in tiles)
            EditorMaps.Set(document, 0, x, y, value);
        return new MapTiles(GameContent.FromDefinitions(defs), document.Map, () => document.Properties);
    }

    [TestCase(Area1, FloorMarkKind.Area, 1, "1")]
    [TestCase(Hidden1, FloorMarkKind.HiddenArea, 1, "1")]
    [TestCase(Ambush, FloorMarkKind.Ambush, null, "A")]
    [TestCase(Area0, FloorMarkKind.SecretExit, 0, "X")]
    [TestCase(Trigger, FloorMarkKind.Trigger, null, "T")]
    [TestCase(EnemyCode, FloorMarkKind.EnemyCode, null, "E")]
    public void A_Floor_Code_Is_Marked_By_Its_Use(int code, FloorMarkKind kind, int? area, string label)
    {
        // Act
        var mark = FloorMark.Of(Floors(), code);

        // Assert
        Assert.That(mark, Is.EqualTo(new FloorMark(kind, area)));
        Assert.That(mark!.Value.Label, Is.EqualTo(label));
    }

    [Test]
    public void A_Code_The_Floors_Do_Not_Have_Has_No_Mark()
        => Assert.That(FloorMark.Of(Floors(), 60), Is.Null);

    [Test]
    public void Walls_And_Doors_Have_No_Mark()
    {
        // Arrange
        var tiles = Tiles(Floors(), (10, 10, Wall), (11, 10, Door));

        // Assert
        Assert.That(tiles.FloorMarkAt(10, 10), Is.Null);
        Assert.That(tiles.FloorMarkAt(11, 10), Is.Null);
        Assert.That(tiles.FloorMarkAt(12, 10)?.Area, Is.EqualTo(1));
    }

    [TestCase(Area2, true)]
    [TestCase(Area1, false)]        // the same area
    [TestCase(Hidden1, false)]      // the same area, hidden
    [TestCase(Wall, false)]
    [TestCase(Door, false)]
    [TestCase(Ambush, false)]       // takes a neighbour's area as the level loads
    [TestCase(Area0, false)]        // the secret exit, which stands in front of its elevator
    public void Areas_Meet_Only_Where_Two_Different_Ones_Touch(int beside, bool meet)
    {
        // Arrange: area 1 all round it
        var tiles = Tiles(Floors(), (10, 10, (ushort)beside));

        // Assert: from either side
        Assert.That(tiles.AreasMeet(9, 10, 10, 10), Is.EqualTo(meet));
        Assert.That(tiles.AreasMeet(10, 10, 9, 10), Is.EqualTo(meet));
    }

    [Test]
    public void An_Area_That_Takes_Its_Neighbours_Does_Not_Meet_Them()
    {
        // Arrange
        var tiles = Tiles(Floors() with { AreasFromNeighbours = [2] }, (10, 10, Area2));

        // Assert
        Assert.That(tiles.AreasMeet(9, 10, 10, 10), Is.False);
    }

    [Test]
    public void Nothing_Meets_Past_The_Maps_Edge()
    {
        // Arrange
        var tiles = Tiles(Floors(), (63, 63, Area2));

        // Assert
        Assert.That(tiles.AreasMeet(63, 63, 64, 63), Is.False);
        Assert.That(tiles.AreasMeet(63, 63, 63, 64), Is.False);
    }

    [Test]
    public void Every_Area_Has_A_Color_Of_Its_Own()
    {
        // Act
        var colors = Enumerable.Range(0, 45).Select(area => FloorCodeBrushes.TintColor(new FloorMark(FloorMarkKind.Area, area))).ToList();

        // Assert
        Assert.That(colors, Is.Unique);
    }
}
