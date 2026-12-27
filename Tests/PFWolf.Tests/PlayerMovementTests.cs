using PFWolf.Constants;
using PFWolf.Entities;
using PFWolf.Entities.Actors;

namespace PFWolf.Tests;

public class PlayerMovementTests
{
    private const int Tile = 1 << MapConstants.TileShift;

    private MapManager _map = null!;
    private PushWalls _pushWalls = null!;
    private GameSession _session = null!;
    private List<string> _sounds = null!;
    private bool _noclip { get => _session.NoClip != 0; set => _session.NoClip = (byte)(value ? 1 : 0); }
    private PlayerMovement _movement = null!;

    [SetUp]
    public void MakeMap()
    {
        // An open map with nothing on it; the tests put walls and actors where they need them
        _session = new GameSession();
        _map = new MapManager(new Lazy<AssetManager>(() => throw new InvalidOperationException("no assets in this test")), null!, _session, null)
        {
            TileMap = new ushort[MapConstants.ClassicMapSize, MapConstants.ClassicMapSize],
            ActorAt = new Actor?[MapConstants.ClassicMapSize, MapConstants.ClassicMapSize],
            MapWidth = 64,
            MapHeight = 64,
        };
        _pushWalls = new PushWalls(null!, null!, new GameSession());
        _session.PlayerState.Pawn = new PlayerPawn { State = _session.PlayerState };
        _sounds = [];
        _noclip = false;
        _movement = new PlayerMovement(_map, new AudioManager(new Lazy<AssetManager>(() => null!), _session), _pushWalls, _session,
            new PlayerMovementHooks(_ => 1, () => 20, _sounds.Add,
                (_, _, _, _, _, _, _) => null, (_, _) => { }, (_, _, _, _) => { }));
    }

    // In the middle of tile (10, 10)
    private PlayerPawn Player()
    {
        var pawn = _session.Player;
        (pawn.X, pawn.Y) = (10 * Tile + Tile / 2, 10 * Tile + Tile / 2);
        return pawn;
    }

    [TestCase(0, "East")]
    [TestCase(44, "East")]
    [TestCase(46, "North")]
    [TestCase(90, "North")]
    [TestCase(180, "West")]
    [TestCase(270, "South")]
    [TestCase(359, "East")]
    public void Facing_Is_The_Nearest_Of_The_Four_Directions(int angle, string dir)
    {
        Assert.That(PlayerMovement.FacingDir(angle).ToString(), Is.EqualTo(dir));
    }

    [Test]
    public void Turning_Keeps_What_Doesnt_Make_A_Whole_Degree()
    {
        // Arrange: AngleScale (20) of ControlX turns a degree, to the right for positive
        var pawn = Player();
        pawn.Angle = 90;
        _session.PlayerInput.Begin(new TicCmd { ControlX = 45 });

        // Act
        _movement.ControlMovement(pawn);

        // Assert
        Assert.That(pawn.Angle, Is.EqualTo(88));
        Assert.That(_session.PlayerState.AngleFrac, Is.EqualTo(5));
    }

    [TestCase(20, 0, 500)]      // turning isn't moving
    [TestCase(0, -20, 0)]
    public void Walking_Starts_The_Wait_For_The_Bored_Face_Again(int turn, int walk, int still)
    {
        // Arrange
        var pawn = Player();
        TrigTables.BuildTables();
        typeof(MapManager).GetField("mapsegs", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
            .SetValue(_map, Enumerable.Range(0, MapManager.LevelPlanes).Select(_ => new ushort[MapConstants.ClassicMapArea]).ToArray());
        typeof(MapManager).GetField("_floors", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
            .SetValue(_map, new FloorCodes(107, 45, 106, -1, 162));
        typeof(MapManager).GetField("_levelMapData", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
            .SetValue(_map, new Assets.MapObjectTranslationAsset());       // no triggers to step onto
        _session.PlayerState.WaitingTics = 500;
        _session.PlayerInput.Begin(new TicCmd { ControlX = turn, ControlY = walk });

        // Act
        _movement.ControlMovement(pawn);

        // Assert
        Assert.That(_session.PlayerState.WaitingTics, Is.EqualTo(still));
    }

    [Test]
    public void Turning_Wraps_Round()
    {
        // Arrange
        var pawn = Player();
        pawn.Angle = 0;
        _session.PlayerInput.Begin(new TicCmd { ControlX = 20 });

        // Act
        _movement.ControlMovement(pawn);

        // Assert
        Assert.That(pawn.Angle, Is.EqualTo(359));
    }

    // A frame with these buttons down and nothing else
    private static TicCmd Buttons(params ButtonType[] buttons)
    {
        var cmd = new TicCmd();
        foreach (var button in buttons)
            cmd.SetDown(button, true);
        return cmd;
    }

    // Frames of a tic each, the first with the buttons down, until the quick turn is done
    private int QuickTurn(PlayerPawn pawn, params ButtonType[] buttons)
    {
        _session.Tics = 1;
        _session.PlayerInput.Begin(Buttons(buttons));
        _movement.ControlMovement(pawn);
        int frames = 1;
        while (_session.PlayerState.TurnAround != 0 && frames < 200)
        {
            _session.PlayerInput.Begin(new TicCmd());
            _movement.ControlMovement(pawn);
            frames++;
        }
        return frames;
    }

    [TestCase(ButtonType.QuickRight, 90, 0, 18)]
    [TestCase(ButtonType.QuickLeft, 90, 180, 18)]
    [TestCase(ButtonType.TurnAround, 90, 270, 36)]
    [TestCase(ButtonType.QuickRight, 10, 280, 18)]       // wrapping round past east
    [TestCase(ButtonType.QuickLeft, 350, 80, 18)]
    public void A_Quick_Turn_Turns_At_Full_Speed_And_Ends_Exactly(object buttonArg, int from, int to, int frames)
    {
        // Arrange: 100 ControlX a tic is 5 degrees
        var pawn = Player();
        pawn.Angle = (short)from;

        // Act
        int took = QuickTurn(pawn, (ButtonType)buttonArg);

        // Assert
        Assert.That(pawn.Angle, Is.EqualTo(to));
        Assert.That(took, Is.EqualTo(frames));
    }

    [Test]
    public void A_Quick_Turn_Goes_On_Without_Its_Button_And_Ignores_Turning_And_Strafing()
    {
        // Arrange: a quarter turn right started
        var pawn = Player();
        pawn.Angle = 90;
        var (x, y) = (pawn.X, pawn.Y);
        _session.Tics = 1;
        _session.PlayerInput.Begin(Buttons(ButtonType.QuickRight));
        _movement.ControlMovement(pawn);

        // Act: strafing and turning left as hard as can be
        var cmd = Buttons(ButtonType.Strafe);
        cmd.ControlX = -100;
        _session.PlayerInput.Begin(cmd);
        _movement.ControlMovement(pawn);

        // Assert: still turning right, not moved sideways
        Assert.That(pawn.Angle, Is.EqualTo(80));
        Assert.That((pawn.X, pawn.Y), Is.EqualTo((x, y)));
    }

    [Test]
    public void A_Quick_Turn_Held_Down_Turns_Again_Once_Done()
    {
        // Arrange
        var pawn = Player();
        pawn.Angle = 90;
        _session.Tics = 1;

        // Act: held for 19 frames, one past the first turn's end
        for (int i = 0; i < 19; i++)
        {
            _session.PlayerInput.Begin(Buttons(ButtonType.QuickLeft));
            _movement.ControlMovement(pawn);
        }

        // Assert: the second has begun
        Assert.That(_session.PlayerState.TurnAround, Is.LessThan(0));
        Assert.That(_session.PlayerState.TurnAngle, Is.EqualTo(270));
        Assert.That(pawn.Angle, Is.EqualTo(185));
    }

    [Test]
    public void Looking_Up_And_Down_Stops_At_The_Views_Limit_And_Centers_Again()
    {
        // Arrange
        var pawn = Player();

        // Act / Assert
        _session.PlayerInput.Begin(new TicCmd { Pitch = 15 });
        _movement.ControlMovement(pawn);
        _session.PlayerInput.Begin(new TicCmd { Pitch = 15 });
        _movement.ControlMovement(pawn);
        Assert.That(_session.PlayerState.Pitch, Is.EqualTo(20));

        _session.PlayerInput.Begin(new TicCmd { CenterView = true });
        _movement.ControlMovement(pawn);
        Assert.That(_session.PlayerState.Pitch, Is.Zero);
    }

    // Riding something that walks (Vehicles.Walk), facing east: what the controls ask of it, and
    // where its step then takes them
    [TestCase(ButtonType.StrafeRight, false, 35)]
    [TestCase(ButtonType.StrafeRight, true, 70)]
    [TestCase(ButtonType.StrafeLeft, false, -35)]
    [TestCase(ButtonType.Strafe, false, 50)]        // turning with strafe held
    public void Riding_One_That_Walks_They_Strafe(object buttonArg, bool run, int asked)
    {
        // Arrange: a map to walk on, its sines and cosines, and a vehicle that steps 100 for each 1 it's asked
        _map = new MapManager(new Lazy<AssetManager>(() => new AssetManager()), null!, _session, null)
        {
            MapWidth = MapConstants.ClassicMapSize, MapHeight = MapConstants.ClassicMapSize,
            TileMap = new ushort[MapConstants.ClassicMapSize, MapConstants.ClassicMapSize],
            ActorAt = new Actor?[MapConstants.ClassicMapSize, MapConstants.ClassicMapSize],
        };
        TrigTables.BuildTables();
        typeof(MapManager).GetField("mapsegs", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
            .SetValue(_map, Enumerable.Range(0, MapManager.LevelPlanes).Select(_ => new ushort[MapConstants.ClassicMapArea]).ToArray());
        (int Y, int Side)? controls = null;
        var movement = new PlayerMovement(_map, new AudioManager(new Lazy<AssetManager>(() => null!), _session), _pushWalls, _session,
            new PlayerMovementHooks(_ => 1, () => 20, _sounds.Add, (_, _, _, _, _, _, _) => null, (_, _) => { }, (_, _, _, _) => { },
                Throttle: (_, _) => throw new InvalidOperationException("it has no throttle"),
                Walk: (y, side, _) => { controls = (y, side); return (-y * 100, side * 100); }));
        var pawn = Player();
        var (x, y) = (pawn.X, pawn.Y);
        _session.Tics = 1;
        _session.PlayerState.Vehicle = "Mech";
        var cmd = run ? Buttons((ButtonType)buttonArg, ButtonType.Run) : Buttons((ButtonType)buttonArg);
        cmd.ControlY = -20;
        cmd.ControlX = (ButtonType)buttonArg == ButtonType.Strafe ? 50 : 0;
        _session.PlayerInput.Begin(cmd);

        // Act
        _movement = movement;
        _movement.ControlMovement(pawn);

        // Assert: right is south, y more
        Assert.That(controls, Is.EqualTo(((int, int)?)(-20, asked)));
        Assert.That(pawn.X - x, Is.EqualTo(2000).Within(2));
        Assert.That(pawn.Y - y, Is.EqualTo(asked * 100).Within(2));
        Assert.That(pawn.Angle, Is.Zero);

        // and in a cutscene they stand still
        _session.PlayerState.CinematicTics = 10;
        _movement.ControlMovement(pawn);
        Assert.That(controls, Is.EqualTo(((int, int)?)(0, 0)));
    }

    [Test]
    public void Open_Floor_Lets_The_Player_Stand()
    {
        Assert.That(_movement.TryMove(Player()), Is.True);
    }

    [Test]
    public void A_Wall_The_Players_Box_Reaches_Into_Blocks()
    {
        // Arrange: a wall east, and the player close to it
        _map.ActorAt[11, 10] = new Wall(1);
        var pawn = Player();
        pawn.X = 11 * Tile - 0x2000;

        // Act / Assert
        Assert.That(_movement.TryMove(pawn), Is.False);
    }

    [Test]
    public void A_Players_Keep_Out_Blocks_On_Foot_But_Not_Riding()
    {
        // Arrange: water east only a boat crosses (blocktile: players), the player close to it
        _map.SetMonsterBlock(11, 10, MapManager.MonsterBlock.Players);
        var pawn = Player();
        pawn.X = 11 * Tile - 0x2000;

        try
        {
            // Act / Assert
            Assert.That(_movement.TryMove(pawn), Is.False, "on foot");
            _session.PlayerState.Vehicle = "Boat";
            Assert.That(_movement.TryMove(pawn), Is.True, "riding");
        }
        finally
        {
            _session.PlayerState.Vehicle = null;
        }
    }

    [TestCase((byte)0, false)]      // just starting off: its back is still at the tile's edge
    [TestCase((byte)32, true)]      // half way across: there's room behind it
    public void A_Pushwalls_Back_Blocks_Only_Where_It_Has_Got_To(byte pos, bool room)
    {
        // Arrange: a pushwall moving away east, the player close behind it
        _map.TileMap[11, 10] = GameConstants.BitWall;
        _map.ActorAt[11, 10] = new Wall(GameConstants.BitWall);
        _pushWalls.MovingWalls.Add(new MovingPushWall { X = 11, Y = 10, Dir = ControlDir.East, Pos = pos, Tile = 1 });
        var pawn = Player();
        pawn.X = 11 * Tile - 0x2000;

        // Act / Assert
        Assert.That(_movement.TryMove(pawn), Is.EqualTo(room));
    }

    [Test]
    public void A_Solid_Actor_Close_By_Blocks()
    {
        // Arrange: a guard marked on the next tile, within MinActorDist
        var guard = new Monster { Name = "Guard", X = 11 * Tile + Tile / 2, Y = 10 * Tile + Tile / 2 };
        guard.RuntimeFlags |= ObjFlags.Shootable;
        _map.ActorAt[11, 10] = guard.Mark;

        // Act / Assert
        Assert.That(_movement.TryMove(Player()), Is.False);

        guard.RuntimeFlags &= ~ObjFlags.Shootable;      // dead
        Assert.That(_movement.TryMove(Player()), Is.True);
    }

    [TestCase(64, 0, 0x10000, false)]    // Wolf3D's: a tile
    [TestCase(64, 0, 0x10001, true)]
    [TestCase(54, 0, 0xD800, false)]     // End of Destiny's, 54 texels
    [TestCase(54, 0, 0xD801, true)]
    [TestCase(54, 16, 0x9801, true)]     // a class's own radius still goes first
    [TestCase(54, 16, 0x9800, false)]
    public void Game_Info_Says_How_Near_An_Enemy_The_Player_Gets(int space, int radius, int apart, bool room)
    {
        // Arrange: a guard on the next tile east, its middle apart from the player's
        _session.EnemySpace = space;
        var guard = new Monster { Name = "Guard", Radius = radius, X = 11 * Tile + Tile / 2, Y = 10 * Tile + Tile / 2 };
        guard.RuntimeFlags |= ObjFlags.Shootable;
        _map.ActorAt[11, 10] = guard.Mark;
        var pawn = Player();
        pawn.X = guard.X - apart;

        // Act / Assert
        Assert.That(_movement.TryMove(pawn), Is.EqualTo(room));
    }

    [TestCase(0, 0x10000, true)]         // no radius: the game's own box, a tile each way
    [TestCase(16, 0x10000, false)]       // a radius of 16 texels: only within it and the player's size (0x5800)
    [TestCase(16, 0x9900, false)]
    [TestCase(16, 0x9800, true)]         // 16 texels (0x4000) and the player's 0x5800: touching
    public void An_Actor_Given_A_Radius_Blocks_Only_Within_It_And_The_Players_Size(int radius, int apart, bool blocked)
    {
        // Arrange: a tree marked on the next tile east, its middle apart from the player's
        var tree = new Monster { Name = "ForestTree", Radius = radius, X = 11 * Tile + Tile / 2, Y = 10 * Tile + Tile / 2 };
        tree.RuntimeFlags |= ObjFlags.Shootable;
        _map.ActorAt[11, 10] = tree.Mark;
        var pawn = Player();
        pawn.X = tree.X - apart;

        // Act / Assert
        Assert.That(_movement.TryMove(pawn), Is.EqualTo(!blocked));
    }

    [TestCase(0x3000, 16, true)]         // 12 texels aside, a radius of 16: the shot passes within it
    [TestCase(0x3000, 8, false)]
    [TestCase(-0x3000, 16, true)]
    public void A_Shot_Hits_An_Actor_Given_A_Radius_Only_If_It_Passes_Within_It(int aside, int radius, bool hit)
    {
        // Arrange: looking east from (10.5, 10.5), the tree five tiles ahead and a little south
        var tree = new Monster { Name = "ForestTree", Radius = radius, X = 15 * Tile + Tile / 2, Y = 10 * Tile + Tile / 2 + aside };
        var east = (10 * Tile + Tile / 2, 10 * Tile + Tile / 2, 0, 0x10000);

        // Act / Assert
        Assert.That(PlayerAttacks.WithinRadius(tree, east), Is.EqualTo(hit));
    }

    [Test]
    public void Running_Into_A_Wall_Slides_Along_It_And_Bumps()
    {
        // Arrange: a wall east; the player moves east and a little south
        _map.ActorAt[11, 10] = new Wall(1);
        var pawn = Player();
        pawn.X = 11 * Tile - 0x6000;
        var (x, y) = (pawn.X, pawn.Y);

        // Act
        _movement.ClipMove(pawn, 0x2000, 0x1000);

        // Assert: only the move south was taken
        Assert.That((pawn.X, pawn.Y), Is.EqualTo((x, y + 0x1000)));
        Assert.That(_sounds, Is.EqualTo(new[] { "world/hitwall" }));
    }

    [Test]
    public void Boxed_In_The_Player_Stays_Put()
    {
        // Arrange: walls east and south, moving into the corner
        _map.ActorAt[11, 10] = new Wall(1);
        _map.ActorAt[10, 11] = new Wall(1);
        _map.ActorAt[11, 11] = new Wall(1);
        var pawn = Player();
        (pawn.X, pawn.Y) = (11 * Tile - 0x6000, 11 * Tile - 0x6000);
        var (x, y) = (pawn.X, pawn.Y);

        // Act
        _movement.ClipMove(pawn, 0x2000, 0x2000);

        // Assert
        Assert.That((pawn.X, pawn.Y), Is.EqualTo((x, y)));
    }

    [Test]
    public void Noclip_Walks_Through_Walls()
    {
        // Arrange
        _noclip = true;
        _map.ActorAt[11, 10] = new Wall(1);
        var pawn = Player();
        pawn.X = 11 * Tile - 0x6000;
        var x = pawn.X;

        // Act
        _movement.ClipMove(pawn, 0x2000, 0);

        // Assert
        Assert.That(pawn.X, Is.EqualTo(x + 0x2000));
        Assert.That(_sounds, Is.Empty);
    }
}
