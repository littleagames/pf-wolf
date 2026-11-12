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
    private const int EnemyLift = 452;  // a lift switch enemies use: up 2, a story a tic, one way
    private const int RampIndex = 9;    // a floor index that's a ramp rising east
    private const byte LiftPanel = 1;   // a patch that's a lift's switch: up a story, one way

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
            Flats = new MapFlatsTranslation { Ramps = { [RampIndex] = "east" } },
            Patches =
            {
                [LiftPanel] = new MapPatchTranslation
                {
                    Texture = "PANEL", Sides = ["west"],
                    Switch = new MapSwitchTranslation { Actions = ["A_Lift(\"up\", 1, 64, -1)"] },
                },
            },
            Triggers =
            {
                [Ladder] = new MapTriggerTranslation { Action = "A_SetStory(3, \"\", 12, 10)", Repeat = true },
                [EnemyLift] = new MapTriggerTranslation { Action = "A_Lift(\"up\", 2, 64, -1, \"\", \"\", \"monsters\")", Repeat = true },
            },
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

    // Lifts phase 2: platform lifts (Gameplay/Lifts.cs)

    private const ushort LiftTag = 7;

    // A one-tile lift at 13,10 at the ground, on a level on story 1
    private void MakeLift(params (int X, int Y)[] tiles)
    {
        foreach (var (x, y) in tiles.Length > 0 ? tiles : [(13, 10)])
            _map.SetMapSpot(x, y, MapManager.TagPlane, LiftTag);
        _map.ApplyStory();
    }

    // n tics of the lifts, a tic at a time
    private void Ticks(int n)
    {
        _session.Tics = 1;
        for (int i = 0; i < n; i++)
            _map.Lifts.Tick();
    }

    [Test]
    public void A_Lift_Going_Up_Carries_Its_Riders_A_Story_At_A_Time()
    {
        // Arrange: the player and a guard on the lift, a story a tic, one way
        MakeLift();
        var pawn = PlayerAt(13, 10);
        var guard = new Monster { Name = "Guard", RuntimeFlags = ObjFlags.Shootable };
        guard.SetPosition(13, 10);
        _map.GetActors().AddLast(guard);
        _map.GetActors().AddFirst(pawn);
        _map.MarkActorTile(guard);

        // Act / Assert
        Assert.That(_map.Lifts.Start(LiftTag, ["up", "2", "64", "-1"]), Is.True);
        Ticks(1);
        Assert.That((_map.BlockStarts[13, 10], _map.BlockStops[13, 10]), Is.EqualTo(((byte)1, (byte)1)));
        Assert.That((_map.StoryOf(pawn), _map.StoryOf(guard)), Is.EqualTo((2, 2)));
        Ticks(1);
        Assert.That(_map.BlockStops[13, 10], Is.EqualTo(2));
        Assert.That((_map.StoryOf(pawn), _map.StoryOf(guard)), Is.EqualTo((3, 3)));
        Assert.That(_map.SolidSpan(13, 10, 1), Is.Not.Null, "a column under them now");
        Assert.That((_map.ActorOn(13, 10, 3) as ActorMark)?.Who, Is.SameAs(guard));
        Assert.That(_map.Lifts.Moving, Is.Empty, "one way: done");
    }

    [Test]
    public void A_Lift_Rises_Smoothly_And_Its_Riders_Change_Story_Half_Way()
    {
        // Arrange: the player on a lift going up a story at 8 texels a tic
        MakeLift();
        var pawn = PlayerAt(13, 10);
        _map.GetActors().AddFirst(pawn);
        _map.Lifts.Start(LiftTag, ["up", "1", "8"]);

        // Act / Assert: a quarter of the way, still on story 1, raised 16; three quarters, on story
        // 2 and lowered 16 under it; there, on story 2 and level with it
        Ticks(2);
        Assert.That((_map.StoryOf(pawn), _map.Lifts.RideRise(pawn), _map.BlockStops[13, 10]), Is.EqualTo((1, 16, (byte)0)));
        Ticks(4);
        Assert.That((_map.StoryOf(pawn), _map.Lifts.RideRise(pawn), _map.BlockStops[13, 10]), Is.EqualTo((2, -16, (byte)1)));
        Ticks(2);
        Assert.That((_map.StoryOf(pawn), _map.Lifts.RideRise(pawn)), Is.EqualTo((2, 0)));
        Assert.That(_map.Lifts.RideRise(PlayerAt(14, 10)), Is.Zero, "not on it");
    }

    [Test]
    public void A_Lift_Sinks_Smoothly_Changing_Story_Half_Way_Down_Too()
    {
        // Arrange: a lift a story up with the player on it, going down at 8 texels a tic
        MakeLift();
        _map.SetBlock(13, 10, 1, 1);
        _map.ApplyStory();
        var pawn = PlayerAt(13, 10, story: 2);
        _map.GetActors().AddFirst(pawn);
        _map.Lifts.Start(LiftTag, ["down", "1", "8"]);

        // Act / Assert
        Ticks(3);
        Assert.That((_map.StoryOf(pawn), _map.Lifts.RideRise(pawn)), Is.EqualTo((2, -24)));
        Ticks(2);
        Assert.That((_map.StoryOf(pawn), _map.Lifts.RideRise(pawn), _map.BlockStops[13, 10]), Is.EqualTo((1, 24, (byte)0)));
    }

    [Test]
    public void A_Lift_Waits_At_The_Top_Then_Comes_Back_Down()
    {
        // Arrange: up one story, a story a tic, a two-tic wait
        MakeLift();
        var pawn = PlayerAt(13, 10);
        _map.GetActors().AddFirst(pawn);
        _map.Lifts.Start(LiftTag, ["up", "1", "64", "2"]);

        // Act / Assert
        Ticks(1);
        Assert.That(_map.StoryOf(pawn), Is.EqualTo(2));
        Ticks(3);
        Assert.That(_map.Lifts.Moving, Has.Count.EqualTo(1), "waited, and on its way back");
        Ticks(1);
        Assert.That((_map.BlockStops[13, 10], _map.StoryOf(pawn), pawn.Story), Is.EqualTo(((byte)0, 1, 0)));
        Assert.That(_map.Lifts.Moving, Is.Empty);
    }

    [Test]
    public void A_Lift_Stops_A_Story_Under_A_Block_Over_It()
    {
        MakeLift();
        _map.SetBlock(13, 10, 4, 5);            // an overhead block from story 4: the platform's at the ground
        Assert.That(_map.Lifts.Highest(LiftTag), Is.EqualTo(2), "its top at 2: riders on story 3");
        Assert.That(_map.Lifts.Start(LiftTag, ["to", "6"]), Is.True);
        Assert.That(_map.Lifts.Moving[0].Target, Is.EqualTo(2));

        // a story up, the overhead block's kept over the column
        _session.Tics = 1;
        _map.Lifts.Moving[0].Speed = 64;
        _map.Lifts.Tick();
        Assert.That((_map.BlockSpan(13, 10), _map.UpperSpan(13, 10)), Is.EqualTo(((1, 1), (4, 5))));
    }

    [TestCase(0, "up", "1")]           // no tag
    [TestCase(8, "up", "1")]           // no tiles with it
    [TestCase(7, "sideways", "1")]
    [TestCase(7, "down", "1")]         // it's at the ground
    public void A_Lift_With_Nowhere_To_Go_Isnt_Set_Off(int tag, string mode, string stories)
    {
        MakeLift();
        Assert.That(_map.Lifts.Start((ushort)tag, [mode, stories]), Is.False);
        Assert.That(_map.Lifts.Moving, Is.Empty);
    }

    [Test]
    public void A_Lifts_Panel_On_The_Wall_Beside_It_Sets_It_Off_From_The_Lift()
    {
        // Arrange: the lift at 13,10, a wall east of it with the panel on its west face, both tagged
        MakeLift();
        _map.SetMapSpot(14, 10, 0, WallId);
        _map.SetMapSpot(14, 10, MapManager.TagPlane, LiftTag);
        _map.PatchMap[14, 10] = LiftPanel;
        _map.ApplyStory();
        _map.Lifts.Register();
        var inventory = new InventoryManager(ActorDefs.Metadata("Inventory:\n  properties:\n    \"inventory.amount\": 1\n"));
        inventory.SetHolder(_session.PlayerState.Items);
        var use = new Gameplay.PlayerUse(_map, null!, inventory, null!, new LevelAI(_map, null!, null!, _session),
            new Gameplay.TimedSwitches(_map, _session), _session, new Gameplay.PlayerUseHooks(_ => { }, () => false));
        var pawn = PlayerAt(13, 10);
        pawn.Angle = 0;     // facing east, at the panel
        _map.GetActors().AddFirst(pawn);

        // Act
        _session.PlayerInput.Begin(new Entities.TicCmd());
        use.PressUse();
        Ticks(1);

        // Assert: the wall isn't a lift tile; the lift's carried them up
        Assert.That(_map.Lifts.Tiles(LiftTag), Is.EqualTo(new[] { (13, 10) }));
        Assert.That(_map.StoryOf(pawn), Is.EqualTo(2));
    }

    [Test]
    public void A_Moving_Lift_Isnt_Set_Off_Again()
    {
        MakeLift();
        Assert.That(_map.Lifts.Start(LiftTag, ["up", "1"]), Is.True);
        Assert.That(_map.Lifts.Start(LiftTag, ["up", "1"]), Is.False);
    }

    [Test]
    public void A_Moving_Lift_Is_Saved()
    {
        var lift = new Gameplay.MovingLift { Tag = 7, Top = 1, Target = 3, Home = 0, Level = 104, Speed = 2, Wait = 105, Waiting = -1, Monsters = true, StartSound = "lift/start" };
        using var stream = new MemoryStream();
        lift.Write(new BinaryWriter(stream));
        stream.Position = 0;
        var read = Gameplay.MovingLift.Read(new BinaryReader(stream));
        Assert.That((read.Tag, read.Top, read.Target, read.Level, read.Wait, read.Waiting, read.Monsters, read.StartSound),
            Is.EqualTo(((ushort)7, (byte)1, (byte)3, (short)104, (short)105, (short)-1, true, "lift/start")));
    }

    [Test]
    public void A_Player_Riding_A_Moving_Lift_Cant_Step_Off_It()
    {
        // Arrange: a two-tile lift at 13 and 14,10, moving
        MakeLift((13, 10), (14, 10));
        var pawn = PlayerAt(13, 10);
        _map.Lifts.Start(LiftTag, ["up", "1"]);

        // Act / Assert: along it, yes; off it, no; once it's stopped, yes
        Assert.That(CanStand(pawn, 1, 0), Is.True);
        Assert.That(CanStand(pawn, -1, 0), Is.False);
        _map.Lifts.Clear();
        Assert.That(CanStand(pawn, -1, 0), Is.True);
    }

    // Lifts phase 4: enemies on lifts and ladders (Gameplay/StoryLinks.cs)

    private Monster Guard(int x, int y, int story = 0)
    {
        var guard = new Monster { Name = "Guard", Story = story, RuntimeFlags = ObjFlags.Shootable };
        guard.SetPosition(x, y);
        _map.GetActors().AddLast(guard);
        return guard;
    }

    // An enemies' lift at 13,10 (tag 7), its switch the trigger on the wall tile at 13,9 (tagged too)
    private void MakeEnemyLift()
    {
        MakeLift();
        _map.SetMapSpot(13, 9, 1, EnemyLift);
        _map.SetMapSpot(13, 9, MapManager.TagPlane, LiftTag);
        _map.Links.Build();
    }

    [Test]
    public void The_Levels_Ways_Between_Stories_Are_Found_From_Its_Triggers()
    {
        // Arrange: the enemies' lift and a ladder up at 15,10 (story 1, the level's)
        MakeEnemyLift();
        _map.SetMapSpot(15, 10, 1, Ladder);

        // Act
        _map.Links.Build();

        // Assert
        Assert.That(_map.Links.MonsterLifts.Keys, Is.EquivalentTo(new[] { LiftTag }));
        Assert.That(_map.Links.Ladders, Has.Count.EqualTo(1));
        Assert.That(_map.Links.Ladders[0], Is.EqualTo(new Gameplay.StoryLink(15, 10, 1, 3, false, 12, 10)));
        Assert.That(_map.Links.LiftGoesTo(LiftTag, _map.Links.MonsterLifts[LiftTag]), Is.EqualTo(3));
    }

    [Test]
    public void An_Enemy_After_Someone_Upstairs_Heads_For_The_Lift_And_Rides_It()
    {
        // Arrange: a guard on story 1 three tiles from the lift, after someone on story 3
        MakeEnemyLift();
        var guard = Guard(16, 10);

        // Act / Assert: the lift's tile is where it heads
        Assert.That(_map.Links.StepToward(guard, 3), Is.EqualTo((13, 10)));
        Assert.That(_map.Links.StepToward(guard, 1), Is.Null, "on its own story: the target as ever");

        // on it, it sets it off, and stays put on it
        guard.SetPosition(13, 10);
        Assert.That(_map.Links.StepToward(guard, 3), Is.EqualTo((13, 10)));
        Assert.That(_map.Lifts.MovingWithTag(LiftTag), Is.Not.Null);
        Ticks(2);
        Assert.That(_map.StoryOf(guard), Is.EqualTo(3));
    }

    [Test]
    public void An_Enemy_Doesnt_Head_For_A_Lift_Going_The_Wrong_Way_Or_Elsewhere()
    {
        // Arrange: the lift's platform a story up (riders on 2), the guard on the ground
        MakeEnemyLift();
        _map.SetBlock(13, 10, 1, 1);
        _map.ApplyStory();
        var guard = Guard(16, 10);

        // Act / Assert: it isn't on the guard's story; and nothing goes down from 1
        Assert.That(_map.Links.StepToward(guard, 3), Is.Null);
        Assert.That(_map.Links.StepToward(Guard(14, 10, story: 2), 1), Is.Null, "it only goes up");
    }

    [Test]
    public void An_Enemy_Beside_A_Ladder_Climbs_It()
    {
        // Arrange: the ladder on the wall tile at 15,10 (a use trigger: up to story 3 at 12,10)
        MakeEnemyLift();
        _map.SetMapSpot(15, 10, 1, Ladder);
        _map.Links.Build();
        var climbed = new List<(Entities.Actors.Actor, int, (int, int))>();
        _map.Links.SetStory = (actor, story, tile) => { climbed.Add((actor, story, tile)); return true; };
        var guard = Guard(16, 10);

        // Act
        var step = _map.Links.StepToward(guard, 3);

        // Assert: beside it, it climbs (rather than going to the farther lift)
        Assert.That(climbed, Is.EqualTo(new[] { ((Entities.Actors.Actor)guard, 3, (12, 10)) }));
        Assert.That(step, Is.EqualTo((16, 10)));
    }

    // Lifts phase 5: ramps (MapManager RAMPS)

    // A ramp at 13,10 rising east, from the top of its column (none: the ground)
    private void MakeRamp(int columnTop = 0)
    {
        _map.SetMapSpot(13, 10, MapManager.FlatPlane, RampIndex);
        if (columnTop > 0)
            _map.SetBlock(13, 10, 1, columnTop);
        _map.ApplyStory();
    }

    [Test]
    public void A_Ramp_Is_A_Floor_Tile_With_A_Ramp_Floor_Index()
    {
        MakeRamp();
        Assert.That(_map.HasRamps, Is.True);
        Assert.That(_map.RampAt(13, 10), Is.EqualTo((1, 0, 0)));
        _map.SetBlock(13, 10, 1, 2);
        Assert.That(_map.RampAt(13, 10), Is.EqualTo((1, 0, 2)), "rising from its column's top");
        Assert.That(_map.RampAt(12, 10), Is.Null);
        _map.SetMapSpot(14, 10, 0, WallId);
        _map.SetMapSpot(14, 10, MapManager.FlatPlane, RampIndex);
        Assert.That(_map.RampAt(14, 10), Is.Null, "a wall isn't a ramp");
    }

    [Test]
    public void A_Ramp_Is_Stepped_Onto_From_Its_Low_Side_Low_And_Its_High_Side_High()
    {
        MakeRamp();
        Assert.That(_map.RampAllows(12, 10, 13, 10, 1), Is.True, "up from the west, on story 1");
        Assert.That(_map.RampAllows(12, 10, 13, 10, 2), Is.False, "from the west a story up: its low end's below");
        Assert.That(_map.RampAllows(14, 10, 13, 10, 2), Is.True, "down from the east, on story 2");
        Assert.That(_map.RampAllows(14, 10, 13, 10, 1), Is.False, "into its high end");
        Assert.That(_map.RampAllows(13, 9, 13, 10, 1), Is.False, "its side");
        Assert.That(_map.RampAllows(13, 10, 13, 11, 2), Is.False, "off its side");
        Assert.That(_map.RampAllows(13, 10, 14, 10, 2), Is.True, "off its high end");
        Assert.That(_map.RampAllows(13, 9, 13, 10, 3), Is.True, "over it");
    }

    [Test]
    public void On_A_Ramp_The_Story_And_Rise_Follow_Where_You_Stand()
    {
        // Arrange: a player a quarter and three quarters of the way up
        MakeRamp();
        var pawn = PlayerAt(13, 10);
        pawn.X = 13 * Tile + Tile / 4;

        // Act / Assert
        Assert.That((_map.StoryAfterRamp(pawn, pawn.X, pawn.Y), _map.RampRise(pawn)), Is.EqualTo((1, 16)));
        pawn.X = 13 * Tile + 3 * Tile / 4;
        Assert.That(_map.StoryAfterRamp(pawn, pawn.X, pawn.Y), Is.EqualTo(2));
        pawn.Story = 2;
        Assert.That((_map.RampRise(pawn), _map.FloorRise(pawn)), Is.EqualTo((-16, -16)));
        pawn.Story = 4;
        Assert.That(_map.RampRise(pawn), Is.Zero, "over it: not on it");
    }

    [Test]
    public void A_Player_Walks_Up_A_Ramp_From_Its_Low_Side_Only()
    {
        MakeRamp();
        var pawn = PlayerAt(12, 10);
        Assert.That(CanStand(pawn, 1, 0), Is.True, "up it from the west");
        PlayerAt(13, 9);
        Assert.That(CanStand(pawn, 0, 1), Is.False, "onto it from its side");
        PlayerAt(13, 10);
        Assert.That(CanStand(pawn, 0, 1), Is.False, "off its side");
    }

    [Test]
    public void An_Enemy_Heads_Up_A_Ramp_From_Its_Low_Side()
    {
        // Arrange: a guard on the ground west of the ramp, after someone a story up
        MakeRamp();
        _map.Links.Build();
        var guard = Guard(10, 10);

        // Act / Assert: to its low side, then onto it, then off its high side
        Assert.That(_map.Links.StepToward(guard, 2), Is.EqualTo((12, 10)));
        guard.SetPosition(12, 10);
        Assert.That(_map.Links.StepToward(guard, 2), Is.EqualTo((13, 10)));
        guard.SetPosition(13, 10);
        guard.Story = 2;
        Assert.That(_map.Links.StepToward(guard, 3), Is.EqualTo((14, 10)));
        Assert.That(_map.Links.StepToward(guard, 1), Is.EqualTo((12, 10)), "or down it");
    }

    // Falling (Gameplay/Falling.cs)

    // Ticks of a fall until it lands (or 200 tics)
    private int FallUntilLanded(Entities.Actors.Actor actor)
    {
        int tics = 0;
        do
        {
            _map.Falling.Tick(actor, 1);
            tics++;
        }
        while (actor.Falling && tics < 200);
        return tics;
    }

    [Test]
    public void Off_The_Roofs_The_Player_Falls_To_The_Street_And_Is_Hurt_Past_The_First_Story()
    {
        // Arrange: the player on story 3 over the street at 14,10; falls hurt 10 a story past the first
        MakeRooftops();
        var hurt = new List<int>();
        _map.Falling.Hooks = new Gameplay.FallHooks(() => 10, (_, damage) => hurt.Add(damage));
        var pawn = PlayerAt(14, 10);

        // Act
        _map.Falling.Tick(pawn, 1);
        Assert.That(pawn.Falling, Is.True);
        int tics = FallUntilLanded(pawn);

        // Assert: two stories down, smoothly, then standing
        Assert.That((_map.StoryOf(pawn), pawn.FallZ, pawn.Falling), Is.EqualTo((1, 0.0, false)));
        Assert.That(tics, Is.InRange(15, 40));
        Assert.That(hurt, Is.EqualTo(new[] { 10 }));
    }

    [Test]
    public void On_A_Roof_A_Bridge_Or_The_Ground_No_One_Falls()
    {
        MakeRooftops();
        _map.SetBlock(14, 10, 2, 2);     // a bridge's deck over the street
        _map.ApplyStory();
        foreach (var (x, story) in new[] { (12, 0), (14, 0), (15, 1) })
        {
            var pawn = PlayerAt(x, 10, story);
            _map.Falling.Tick(pawn, 1);
            Assert.That(pawn.Falling, Is.False, $"at {x},10 on story {_map.StoryOf(pawn)}");
        }
    }

    [Test]
    public void Falling_Its_Drop_Is_What_The_View_And_Sprite_Are_Lowered_By()
    {
        MakeRooftops();
        var pawn = PlayerAt(14, 10);
        for (int i = 0; i < 6; i++)
            _map.Falling.Tick(pawn, 1);
        Assert.That(pawn.FallZ, Is.LessThan(0));
        Assert.That(_map.FloorRise(pawn), Is.EqualTo((int)Math.Round(pawn.FallZ)));
        Assert.That(pawn.FallZ, Is.InRange(-32.0, 32.0), "within half a story of its story's floor");
    }

    [Test]
    public void A_Fall_Is_Saved_With_The_Actor()
    {
        var snapshot = ActorSnapshot.Capture(new Monster { Name = "Guard", FallZ = -12.5, FallSpeed = 3, FallFrom = 3 });
        using var stream = new MemoryStream();
        snapshot.Write(new BinaryWriter(stream));
        stream.Position = 0;
        var read = ActorSnapshot.Read(new BinaryReader(stream));
        Assert.That((read.FallZ, read.FallSpeed, read.FallFrom), Is.EqualTo((-12.5, 3.0, 3)));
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
