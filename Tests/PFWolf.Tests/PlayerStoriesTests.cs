using System.Reflection;
using PFWolf.Assets;
using PFWolf.Constants;
using PFWolf.Entities.Actors;
using PFWolf.Enums;

namespace PFWolf.Tests;

/// <summary>A story for each player (docs/dev/player-stories-plan.md): their start, their moves, what they bump into</summary>
public class PlayerStoriesTests
{
    private const int Tile = 1 << MapConstants.TileShift;
    private const int AreaTile = 108;
    private const int WallId = 12;
    private const int Ladder = 451;     // a use trigger: A_SetStory up onto the roof at 12,10

    private MapManager _map = null!;
    private GameSession _session = null!;
    private PlayerMovement _movement = null!;

    [SetUp]
    public void MakeLevel()
    {
        _session = new GameSession();
        _map = new MapManager(new Lazy<AssetManager>(() => throw new InvalidOperationException("no assets in this test")), null!, _session, null)
        {
            MapWidth = MapConstants.ClassicMapSize, MapHeight = MapConstants.ClassicMapSize,
            TileMap = new ushort[MapConstants.ClassicMapSize, MapConstants.ClassicMapSize],
            ActorAt = new Actor?[MapConstants.ClassicMapSize, MapConstants.ClassicMapSize],
            LevelWallStories = 2,
        };
        typeof(MapManager).GetField("mapsegs", BindingFlags.NonPublic | BindingFlags.Instance)!
            .SetValue(_map, Enumerable.Range(0, MapManager.LevelPlanes).Select(_ => new ushort[MapConstants.ClassicMapArea]).ToArray());
        typeof(MapManager).GetField("_floors", BindingFlags.NonPublic | BindingFlags.Instance)!
            .SetValue(_map, new FloorCodes(AreaTile, 45, 106, -1, 162));
        typeof(MapManager).GetField("_levelMapData", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(_map, new MapObjectTranslationAsset
        {
            Walls = { [WallId] = new MapTextureTranslation { North = "PLAIN" } },
            Triggers = { [Ladder] = new MapTriggerTranslation { Action = "A_SetStory(3, \"\", 12, 10)", Repeat = true } },
        });
        for (int y = 0; y < MapConstants.ClassicMapSize; y++)
            for (int x = 0; x < MapConstants.ClassicMapSize; x++)
                _map.SetMapSpot(x, y, 0, AreaTile + 3);

        _session.PlayerState.Pawn = new PlayerPawn { State = _session.PlayerState };
        _movement = new PlayerMovement(_map, new AudioManager(new Lazy<AssetManager>(() => null!), _session), new PushWalls(null!, null!, new GameSession()), _session,
            new PlayerMovementHooks(_ => 1, () => 20, _ => { }, (_, _, _, _, _, _, _) => null, (_, _) => { }, (_, _, _, _) => { }));
    }

    // Rooftops: the level on story 3, 2-story walls (roofs) at x 10 to 12 on row 10, a street
    // (open floor) at x 13 to 15 on it, a door at 16,10
    private void MakeRooftops()
    {
        _map.Story = 3;
        for (int x = 10; x <= 12; x++)
            _map.SetMapSpot(x, 10, 0, WallId);
        _map.TileMap[16, 10] = (ushort)(GameConstants.BitDoor | 0);
        _map.ApplyStory();
    }

    // The player in the middle of a tile, on a story (0: the level's)
    private PlayerPawn PlayerAt(int x, int y, int story = 0)
    {
        var pawn = _session.Player;
        pawn.SetPosition(x, y);
        (pawn.X, pawn.Y) = (x * Tile + Tile / 2, y * Tile + Tile / 2);
        pawn.Story = story;
        return pawn;
    }

    // Whether the player can stand at a point dx, dy tiles from where they are
    private bool CanStand(PlayerPawn pawn, double dx, double dy)
    {
        var (x, y) = (pawn.X, pawn.Y);
        (pawn.X, pawn.Y) = (x + (int)(dx * Tile), y + (int)(dy * Tile));
        bool clear = _movement.TryMove(pawn);
        (pawn.X, pawn.Y) = (x, y);
        return clear;
    }

    [Test]
    public void A_Tiles_Story_Is_Its_Plane_6_Else_The_Levels()
    {
        // Arrange: the level on story 3, plane 6 on 10,10 setting story 1
        MakeRooftops();
        _map.SetMapSpot(14, 10, MapManager.StoryPlane, 1);

        // Act / Assert: open floor over the street is still the level's story (no floor under it)
        Assert.That(_map.PlaneStory(14, 10), Is.EqualTo(1));
        Assert.That(_map.PlaneStory(13, 10), Is.EqualTo(3));
        Assert.That((_map.OwnStory(3), _map.OwnStory(1)), Is.EqualTo((0, 1)));
    }

    [Test]
    public void On_The_Levels_Story_The_Roofs_Are_Walked_On()
    {
        MakeRooftops();
        var pawn = PlayerAt(13, 10);
        Assert.That(CanStand(pawn, -1, 0), Is.True, "onto the roof at 12,10");
    }

    [Test]
    public void On_The_Street_The_Roofs_Are_Walls_And_The_Street_Is_Open()
    {
        // Arrange: the player on story 1, in the street
        MakeRooftops();
        var pawn = PlayerAt(14, 10, story: 1);

        // Act / Assert
        Assert.That(CanStand(pawn, -1.5, 0), Is.False, "into the roof's wall at 12,10");
        Assert.That(CanStand(pawn, 1, 0), Is.True, "along the street");
        Assert.That(CanStand(pawn, 2, 0), Is.False, "into the door's tile, its frame off the level's story");
    }

    [Test]
    public void An_Enemy_Stops_A_Player_On_Its_Own_Story_Only()
    {
        // Arrange: a guard on the street at 15,10, the player beside it on the roofs' story and then on the street
        MakeRooftops();
        var guard = new Monster { Name = "Guard", Story = 1, RuntimeFlags = ObjFlags.Shootable };
        guard.SetPosition(15, 10);
        (guard.X, guard.Y) = (15 * Tile + Tile / 2, 10 * Tile + Tile / 2);
        _map.GetActors().AddLast(guard);
        _map.MarkActorTile(guard);

        // Act / Assert
        var pawn = PlayerAt(14, 10);
        Assert.That(CanStand(pawn, 0.6, 0), Is.True, "over it, on the roofs' story");
        pawn.Story = 1;
        Assert.That(CanStand(pawn, 0.6, 0), Is.False, "into it, in the street");
    }

    [Test]
    public void An_Enemy_On_The_Levels_Story_Doesnt_Stop_A_Player_Below_It()
    {
        // Arrange: a guard on the roofs' story over the street at 15,10, the player in the street
        MakeRooftops();
        var guard = new Monster { Name = "Guard", RuntimeFlags = ObjFlags.Shootable };
        guard.SetPosition(15, 10);
        (guard.X, guard.Y) = (15 * Tile + Tile / 2, 10 * Tile + Tile / 2);
        _map.GetActors().AddLast(guard);
        _map.MarkActorTile(guard);
        var pawn = PlayerAt(14, 10, story: 1);

        // Act / Assert
        Assert.That(CanStand(pawn, 0.6, 0), Is.True);
    }

    [Test]
    public void A_Player_And_A_Thing_On_The_Same_Story_Are_On_It_Together()
    {
        MakeRooftops();
        var pawn = PlayerAt(14, 10, story: 1);
        var lamp = new Monster { Name = "Lamp", Story = 1 };
        var vase = new Monster { Name = "Vase" };
        Assert.That((_map.SameStory(pawn, lamp), _map.SameStory(pawn, vase)), Is.EqualTo((true, false)));
        Assert.That(_map.OnLevelStory(pawn), Is.False);
        Assert.That(_map.StoryOf(pawn), Is.EqualTo(1));
    }

    [Test]
    public void A_Shot_Fired_In_The_Street_Stops_At_The_Roofs_Wall()
    {
        // Arrange: shooting west from 14,10 along row 10, on the street and on the roofs' story
        MakeRooftops();
        var sight = new Gameplay.LineOfSight(_map, new Gameplay.Doors(null!, null!, _map, null!, null!, new GameSession(), null!), _session, (_, _, _, _) => false);
        int x = 14 * Tile + Tile / 2, y = 10 * Tile + Tile / 2;

        // Act
        var street = sight.TraceShot(x, y, 180, story: 1);
        var roofs = sight.TraceShot(x, y, 180, story: 3);
        var east = sight.TraceShot(x, y, 0, story: 1);

        // Assert
        Assert.That((street.End, street.TileX), Is.EqualTo((Gameplay.ShotEnd.Wall, 12)));
        Assert.That(roofs.TileX, Is.Not.EqualTo(12), "walked on, over the roofs");
        Assert.That((east.End, east.TileX), Is.EqualTo((Gameplay.ShotEnd.Wall, 16)), "the door's frame off the level's story");
    }

    [Test]
    public void Players_Beside_A_Start_In_The_Street_Start_In_The_Street_Too()
    {
        // Arrange: plane 6 puts 12 to 14,10 on the street (story 1); the start at 14,10 is taken
        MakeRooftops();
        for (int x = 12; x <= 14; x++)
            _map.SetMapSpot(x, 10, MapManager.StoryPlane, 1);
        var players = new Gameplay.Players(_map, null!, null!, null!, null!, null!, null!, null!, null!, null!, null!, _session, null!);

        // Act
        var spot = players.FreeTileNear(14, 10, [(14, 10)]);

        // Assert: the street beside it, not the open floor at the level's story round it; the
        // roof's wall at 12,10 is solid on the street
        Assert.That(spot, Is.EqualTo((13, 10)));
        Assert.That(players.IsOpenFloor(12, 10), Is.False);
        _map.SetMapSpot(12, 10, MapManager.StoryPlane, 0);
        Assert.That(players.IsOpenFloor(13, 11), Is.True, "open floor on the level's story");
    }

    // Lifts phase 1: A_SetStory (Gameplay/StoryActions.cs)

    [TestCase("3", 1, 3)]
    [TestCase("+2", 1, 3)]
    [TestCase("-1", 3, 2)]
    [TestCase("-1", 1, null)]
    [TestCase("9", 1, null)]
    [TestCase("up", 1, null)]
    [TestCase("", 1, null)]
    public void A_Story_Is_A_Number_Or_A_Step_From_Where_They_Are(string text, int from, int? story)
    {
        Assert.That(Gameplay.StoryActions.ParseStory(text, from), Is.EqualTo(story));
    }

    private Gameplay.StoryActions Stories(List<PlayerPawn>? moved = null) =>
        new(_map, _session, new Gameplay.StoryActionsHooks(PlayerMoved: pawn => moved?.Add(pawn)));

    [Test]
    public void A_Ladder_Puts_The_Player_On_The_Roof_And_Back_Down()
    {
        // Arrange: the player in the street beside the roofs
        MakeRooftops();
        var pawn = PlayerAt(13, 10, story: 1);
        var moved = new List<PlayerPawn>();
        var stories = Stories(moved);

        // Act / Assert: up onto the roof at 12,10, then down to the street at 14,10 (by +/-)
        Assert.That(stories.SetStoryAction(pawn, ["3", "", "12", "10"]), Is.True);
        Assert.That((pawn.TileX, pawn.TileY, _map.StoryOf(pawn), pawn.Story), Is.EqualTo(((byte)12, (byte)10, 3, 0)));
        Assert.That(stories.SetStoryAction(pawn, ["-2", "", "14", "10"]), Is.True);
        Assert.That((pawn.TileX, pawn.TileY, _map.StoryOf(pawn)), Is.EqualTo(((byte)14, (byte)10, 1)));
        Assert.That(moved, Has.Count.EqualTo(2), "their tile and area caught up each time");
    }

    [Test]
    public void A_Ladders_Use_Trigger_Only_Works_From_Its_Own_Story()
    {
        // Arrange: the ladder on the roof's wall at 12,10, its plane 6 on the street; the player
        // facing it from 13,10, on the roofs' story first
        MakeRooftops();
        _map.SetMapSpot(12, 10, 1, Ladder);
        _map.SetMapSpot(12, 10, MapManager.StoryPlane, 1);
        Stories().Register();
        var inventory = new InventoryManager(ActorDefs.Metadata("Inventory:\n  properties:\n    \"inventory.amount\": 1\n"));
        inventory.SetHolder(_session.PlayerState.Items);
        var use = new Gameplay.PlayerUse(_map, null!, inventory, null!, new LevelAI(_map, null!, null!, _session),
            new Gameplay.TimedSwitches(_map, _session), _session, new Gameplay.PlayerUseHooks(_ => { }, () => false));
        var pawn = PlayerAt(13, 10);
        pawn.Angle = 180;

        // Act / Assert: nothing from the roofs' story; from the street, up onto the roof
        _session.PlayerInput.Begin(new Entities.TicCmd());
        use.PressUse();
        Assert.That((pawn.TileX, _map.StoryOf(pawn)), Is.EqualTo(((byte)13, 3)));

        pawn.Story = 1;
        _session.PlayerInput.Begin(new Entities.TicCmd());
        use.PressUse();
        Assert.That((pawn.TileX, pawn.TileY, _map.StoryOf(pawn)), Is.EqualTo(((byte)12, (byte)10, 3)));
    }

    [Test]
    public void Its_Refused_Where_Its_Solid_On_That_Story()
    {
        // Arrange: the player on the roof at 12,10 (the level's story)
        MakeRooftops();
        var pawn = PlayerAt(12, 10);

        // Act / Assert: the roof's wall is solid on the street; nothing changes
        Assert.That(Stories().SetStoryAction(pawn, ["1"]), Is.False);
        Assert.That((pawn.TileX, pawn.Story), Is.EqualTo(((byte)12, 0)));
        Assert.That(Stories().SetStoryAction(pawn, ["1", "", "16", "10"]), Is.False, "the door's tile, its frame off the level's story");
    }

    [Test]
    public void An_Enemy_Moves_To_Its_New_Storys_Grid()
    {
        // Arrange: a guard on the roofs' story over the street at 14,10
        MakeRooftops();
        var guard = new Monster { Name = "Guard", RuntimeFlags = ObjFlags.Shootable };
        guard.SetPosition(14, 10);
        _map.GetActors().AddLast(guard);
        _map.MarkActorTile(guard);

        // Act: down to the street (an actordefs state's A_SetStory)
        bool moved = Stories().SetStoryAction(guard, ["1"]);

        // Assert
        Assert.That(moved, Is.True);
        Assert.That(guard.Story, Is.EqualTo(1));
        Assert.That(_map.ActorAt[14, 10], Is.Null, "off the level's story");
        Assert.That((_map.ActorOn(14, 10, 1) as ActorMark)?.Who, Is.SameAs(guard));
    }

    [Test]
    public void The_View_From_The_Levels_Story_Is_TileMap()
    {
        MakeRooftops();
        Assert.That(_map.ViewTiles(3), Is.SameAs(_map.TileMap));
        Assert.That(_map.ViewTiles(0), Is.SameAs(_map.TileMap));
    }

    [Test]
    public void The_View_From_The_Street_Has_The_Roofs_As_Walls_And_The_Door_As_Its_Frame()
    {
        // Arrange: the door at 16,10 set into a wall at 16,9
        MakeRooftops();
        _map.SetMapSpot(16, 9, 0, WallId);
        _map.ApplyStory();

        // Act
        var tiles = _map.ViewTiles(1);

        // Assert
        Assert.That(tiles, Is.Not.SameAs(_map.TileMap));
        Assert.That((int)tiles[10, 10], Is.EqualTo(WallId), "a roof's wall");
        Assert.That((int)tiles[13, 10], Is.Zero, "the street");
        Assert.That((int)tiles[16, 10], Is.EqualTo(WallId), "the door's frame: the wall it's set into");
        Assert.That(_map.TileMap[10, 10], Is.Zero, "TileMap is the level's story's, walked on");
    }

    [Test]
    public void The_View_From_Above_The_Roofs_Has_Them_Open()
    {
        // Arrange: the level on the street, the roofs 2 stories tall
        _map.Story = 1;
        _map.SetMapSpot(10, 10, 0, WallId);
        _map.ApplyStory();

        // Act / Assert
        Assert.That((int)_map.TileMap[10, 10], Is.EqualTo(WallId));
        Assert.That((int)_map.ViewTiles(2)[10, 10], Is.EqualTo(WallId), "still the wall on story 2");
        Assert.That((int)_map.ViewTiles(3)[10, 10], Is.Zero, "walked on over its top");
    }

    [Test]
    public void Moving_The_Levels_Story_Brings_A_Player_On_It_Onto_The_Levels_Story()
    {
        // Arrange: the player on story 1, the level's on 3
        MakeRooftops();
        var pawn = PlayerAt(14, 10, story: 1);

        // Act: the level's story moves to theirs (levelstory)
        _map.Story = 1;
        _map.ApplyStory();

        // Assert
        Assert.That(_map.OnLevelStory(pawn), Is.True);
        Assert.That(CanStand(pawn, -1.5, 0), Is.False, "the roofs' walls are TileMap's now");
    }
}
