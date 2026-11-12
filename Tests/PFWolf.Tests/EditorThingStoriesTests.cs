using PFWolf.Assets;
using PFWolf.Constants;
using PFWolf.Editor.Data;
using PFWolf.Editor.Editing;

namespace PFWolf.Tests;

/// <summary>The editor's thing stories (plane 6): MapTiles.ThingStory, the tile info and the level checks</summary>
public class EditorThingStoriesTests
{
    private const ushort Wall = 1, Floor = 107, Start = 19, Puddle = 23, Medkit = 24;

    private static GameContent Content() => GameContent.FromDefinitions(new MapObjectTranslationAsset
    {
        Walls = new() { [Wall] = new() { North = "GSTONEA1", East = "GSTONEA2", South = "GSTONEA1", West = "GSTONEA2" } },
        Floors = new MapFloorsTranslation { AreaStart = Floor, AreaCount = 37, Ambush = 106, SecretExit = -1 },
        PlayerStarts = new() { [Start] = new MapPlayerStartTranslation { Angles = 90 } },
        Things = new()
        {
            [Puddle] = new MapActorTranslation { Class = "Puddle" },
            [Medkit] = new MapActorTranslation { Class = "Health" },     // an item kind by its own name
        },
    });

    // Rooftops on story 3: walls 2 stories tall, open floor (a street) at x 10
    private static MapDocument Rooftops()
    {
        var map = MapFiles.NewMap("Test", Wall, Floor);
        map.MapData[1][5 * 64 + 5] = Start;
        var document = new MapDocument("MAP01", map, properties: new MapProperties { Story = 3, WallHeight = 2 });
        for (int y = 1; y < 63; y++)
            for (int x = 1; x < 63; x++)
                EditorMaps.Set(document, 0, x, y, x == 10 ? Floor : Wall);
        return document;
    }

    private static MapTiles Tiles(MapDocument document) => new(Content(), document.Map, () => document.Properties);

    private static List<string> Problems(MapDocument document) =>
        LevelChecks.Run(Tiles(document), inGameInfo: true).Select(p => p.Message).ToList();

    [Test]
    public void A_Ramp_Floor_Index_Makes_A_Sloped_Floor_In_The_3D_View()
    {
        // Arrange: floor index 9 a ramp rising north, on the street at 10,20
        var content = GameContent.FromDefinitions(new MapObjectTranslationAsset
        {
            Walls = new() { [Wall] = new() { North = "GSTONEA1", East = "GSTONEA2", South = "GSTONEA1", West = "GSTONEA2" } },
            Floors = new MapFloorsTranslation { AreaStart = Floor, AreaCount = 37, Ambush = 106, SecretExit = -1 },
            PlayerStarts = new() { [Start] = new MapPlayerStartTranslation { Angles = 90 } },
            Flats = new MapFlatsTranslation { Floor = { [9] = "WOOD1" }, Sides = { [9] = "WOOD1" }, Ramps = { [9] = "north" } },
        });
        var document = Rooftops();
        EditorMaps.Set(document, MapConstants.FlatPlane, 10, 20, 9);
        var tiles = new MapTiles(content, document.Map, () => document.Properties);

        // Act
        var mesh = Editor.Rendering.LevelMesh.Build(tiles);

        // Assert: from the ground at its south edge to a story up at its north one, with sides
        Assert.That(tiles.Ramp(10, 20), Is.EqualTo((0, -1, 0)));
        var slope = mesh.Surfaces.Single(s => s.Ref is { Kind: Editor.Rendering.SurfaceKind.Floor, X: 10, Y: 20 } && s.Points.Any(p => p.Y > 0.5f));
        Assert.That(slope.Points.Where(p => p.Z == 20).Select(p => p.Y), Has.All.EqualTo(1f));
        Assert.That(slope.Points.Where(p => p.Z == 21).Select(p => p.Y), Has.All.EqualTo(0f));
        Assert.That(mesh.Surfaces.Count(s => s.Ref is { Kind: Editor.Rendering.SurfaceKind.Arch, X: 10, Y: 20 } && s.Texture.Name == "WOOD1"), Is.EqualTo(3),
            "its two sides and its high end");
    }

    // Lifts phase 6: lifts, ramps and ladders in the editor
    private const ushort LiftSwitch = 500, Ladder = 501, BadLadder = 502;

    private static GameContent WaysContent() => GameContent.FromDefinitions(new MapObjectTranslationAsset
    {
        Walls = new() { [Wall] = new() { North = "GSTONEA1", East = "GSTONEA2", South = "GSTONEA1", West = "GSTONEA2" } },
        Floors = new MapFloorsTranslation { AreaStart = Floor, AreaCount = 37, Ambush = 106, SecretExit = -1 },
        PlayerStarts = new() { [Start] = new MapPlayerStartTranslation { Angles = 90 } },
        Triggers = new()
        {
            [LiftSwitch] = new MapTriggerTranslation { Action = "A_Lift(\"up\", 2)" },
            [Ladder] = new MapTriggerTranslation { Action = "A_SetStory(3, \"\", 9, 20)" },
            [BadLadder] = new MapTriggerTranslation { Action = "A_SetStory(1, \"\", 9, 20)" },
        },
        Flats = new MapFlatsTranslation { Floor = { [9] = "WOOD1" }, Ramps = { [9] = "north" } },
    });

    private static List<string> WaysProblems(MapDocument document)
    {
        var problems = new List<LevelProblem>();
        LevelChecks.CheckStoryWays(new MapTiles(WaysContent(), document.Map, () => document.Properties), problems);
        return problems.Select(p => p.Message).ToList();
    }

    [Test]
    public void A_Lifts_Tiles_Are_Its_Tags_Floor_Tiles_And_A_Tag_With_None_Is_Pointed_Out()
    {
        // Arrange: the lift switch on a roof wall at 9,20 (tag 7), nothing else tagged
        var document = Rooftops();
        EditorMaps.Set(document, 1, 9, 20, LiftSwitch);
        EditorMaps.Set(document, MapConstants.TagPlane, 9, 20, 7);

        // Act / Assert
        Assert.That(WaysProblems(document), Has.One.Contains("A_Lift works tag 7, which has no floor tiles"));
        EditorMaps.Set(document, MapConstants.TagPlane, 10, 20, 7);       // the street beside it
        var tiles = new MapTiles(WaysContent(), document.Map, () => document.Properties);
        Assert.That(tiles.LiftTags().Keys, Is.EquivalentTo(new ushort[] { 7 }));
        Assert.That((tiles.IsLiftTile(10, 20), tiles.IsLiftTile(9, 20)), Is.EqualTo((true, false)));
        Assert.That(tiles.Describe(10, 20), Has.Some.Contains("a lift's tile"));
        Assert.That(WaysProblems(document), Is.Empty);
    }

    [Test]
    public void A_Ramp_Whose_Sides_Cant_Be_Walked_Is_Pointed_Out()
    {
        // Arrange: the street (x 10) on the ground; ramps rising north at 10,20 (clear: street both
        // ends) and 10,30 with a wall to its north (a roof's wall, 2 stories), and a ramp index on a wall
        var document = Rooftops();
        EditorMaps.Set(document, MapConstants.FlatPlane, 10, 20, 9);
        EditorMaps.Set(document, MapConstants.FlatPlane, 10, 30, 9);
        EditorMaps.Set(document, 0, 10, 29, Wall);
        EditorMaps.Set(document, MapConstants.FlatPlane, 5, 5, 9);

        // Act
        var problems = WaysProblems(document);

        // Assert
        Assert.That(problems, Has.One.Contains("high side (10, 29) is solid on story 2"));
        Assert.That(problems, Has.One.Contains("on a wall or door does nothing"));
        Assert.That(problems, Has.Count.EqualTo(2));
        Assert.That(new MapTiles(WaysContent(), document.Map, () => document.Properties).Describe(10, 20), Has.Some.Contains("Ramp: rises north from story 1 to 2"));
    }

    [Test]
    public void A_Ladder_That_Lands_Somewhere_Solid_Is_Pointed_Out()
    {
        // Arrange: two ladders in the street onto 9,20 (a roof's wall, 2 stories): onto story 3, fine; story 1, in the wall
        var document = Rooftops();
        EditorMaps.Set(document, 1, 10, 20, Ladder);
        EditorMaps.Set(document, 1, 10, 22, BadLadder);

        // Act
        var problems = WaysProblems(document);

        // Assert
        Assert.That(problems, Has.One.Contains("A_SetStory lands on (9, 20), solid on story 1"));
        Assert.That(problems, Has.Count.EqualTo(1));
    }

    [Test]
    public void A_Thing_Stands_On_The_Floor_Under_It_Or_Its_Plane_6_Story()
    {
        // Arrange
        var document = Rooftops();
        EditorMaps.Set(document, MapConstants.StoryPlane, 11, 20, 5);
        var tiles = Tiles(document);

        // Act / Assert: the roofs at the player's story, the street on the ground, plane 6 over both
        Assert.That(tiles.ThingStory(9, 20), Is.EqualTo(3));
        Assert.That(tiles.ThingStory(10, 20), Is.EqualTo(1));
        Assert.That(tiles.ThingStory(11, 20), Is.EqualTo(5));
        Assert.That(tiles.ThingStory(10, 20, set: 2), Is.EqualTo(2), "an extra thing's own setting");
    }

    [Test]
    public void The_Tile_Info_Says_A_Things_Story_Off_The_Players()
    {
        var document = Rooftops();
        EditorMaps.Set(document, 1, 10, 20, Puddle);
        Assert.That(Tiles(document).Describe(10, 20), Has.Some.Contains("stand on story 1"));
    }

    [Test]
    public void An_Item_Off_The_Players_Story_Is_Pointed_Out()
    {
        // Arrange: a medkit in the street, a puddle beside it
        var document = Rooftops();
        EditorMaps.Set(document, 1, 10, 20, Medkit);
        EditorMaps.Set(document, 1, 10, 21, Puddle);

        // Act
        var problems = Problems(document);

        // Assert
        Assert.That(problems, Has.One.Contains("an item on story 1 can't be picked up"));
    }

    [Test]
    public void A_Thing_Set_Inside_A_Block_On_Its_Story_Is_Pointed_Out()
    {
        var document = Rooftops();
        EditorMaps.Set(document, 1, 11, 20, Puddle);
        EditorMaps.Set(document, MapConstants.StoryPlane, 11, 20, 2);     // inside the 2-story wall
        Assert.That(Problems(document), Has.One.Contains("inside a block on that story"));
    }

    [Test]
    public void A_Thing_Story_That_Isnt_One_Is_Pointed_Out()
    {
        var document = Rooftops();
        EditorMaps.Set(document, MapConstants.StoryPlane, 11, 20, 12);
        Assert.That(Problems(document), Has.One.Contains("thing story 12 isn't a story"));
    }
}
