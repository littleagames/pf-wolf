using PFWolf.Constants;
using PFWolf.Entities.Actors;
using PFWolf.Enums;

namespace PFWolf.Tests;

/// <summary>Something the player rides (Gameplay/Vehicles.cs: Midnight Assault's boat)</summary>
public class VehiclesTests
{
    // A boat with a top speed of 100, picking up 10 a tic and slowing 25 a tic; a tank with a
    // reverse gear, drag, a cannon, getting out anywhere and running enemies down; a pistol to
    // start with, and a dog to run down
    private const string Yaml = """
        Inventory:
          properties:
            "inventory.amount": 1
            "inventory.maxamount": 1
        Weapon:
          parent: Inventory
        Pistol:
          parent: Weapon
          properties:
            "weapon.slot": 2
        Cannon:
          parent: Weapon
          properties:
            "weapon.slot": 3
            "weapon.mounted": true
        Monster: {}
        Dog:
          parent: Monster
          states:
            Spawn:
              - sprite: DOGG
                frames: [A]
                tics-per-frame: -1
        Tank:
          properties:
            "vehicle.maxspeed": 100
            "vehicle.accel": 10
            "vehicle.brake": 25
            "vehicle.reverse": 40
            "vehicle.drag": 5
            "vehicle.exitanywhere": true
            "vehicle.weapon": Cannon
            "vehicle.damagetaken": 0.25
            "vehicle.crushdamage": 30
            "vehicle.crushspeed": 50
            "vehicle.crushsound": "tank/crush"
            "vehicle.wreck": TankWreck
          states:
            Spawn:
              - sprite: TANK
                frames: [A]
                tics-per-frame: -1
        Mech:
          properties:
            "vehicle.movement": walk
            "vehicle.maxspeed": 700
            "vehicle.reverse": 350
            "vehicle.strafespeed": 210
            "vehicle.crushdamage": 30
            "vehicle.crushspeed": 200
          states:
            Spawn:
              - sprite: MECH
                frames: [A]
                tics-per-frame: -1
        PlainMech:
          properties:
            "vehicle.movement": Walk
            "vehicle.maxspeed": 600
          states:
            Spawn:
              - sprite: MECH
                frames: [A]
                tics-per-frame: -1
        Boat:
          properties:
            "vehicle.maxspeed": 100
            "vehicle.accel": 10
            "vehicle.brake": 25
            "vehicle.exitmessage": "Out of the boat"
            "vehicle.exitsound": "boat/out"
            "vehicle.noexit": "Nowhere to get out"
            "vehicle.exithint": "BOATOUT"
            "vehicle.dockmessage": "Use: step onto the dock"
          states:
            Spawn:
              - sprite: BOAT
                frames: [A]
                tics-per-frame: -1
        """;

    private MapManager _map = null!;
    private GameSession _session = null!;
    private InventoryManager _inventory = null!;
    private Vehicles _vehicles = null!;
    private PlayerPawn _pawn = null!;
    private Entities.Actors.Actor _boat = null!;
    private List<string> _sounds = null!, _messages = null!;
    private List<(int X, int Y, string Class, int Angles)> _respawned = null!;
    private bool _drawnTurning;
    private List<(Monster Victim, int Damage)> _crushed = null!;
    private List<(PlayerPawn Victim, int Damage)> _crushedPlayers = null!;
    private List<string> _wrecked = null!;

    [SetUp]
    public void MakeLevel()
    {
        _session = new GameSession();
        _map = new MapManager(new Lazy<AssetManager>(() => throw new InvalidOperationException("no assets in this test")), null!, _session, null)
        {
            TileMap = new ushort[MapConstants.ClassicMapSize, MapConstants.ClassicMapSize],
            ActorAt = new Actor?[MapConstants.ClassicMapSize, MapConstants.ClassicMapSize],
        };
        _inventory = new InventoryManager(ActorDefs.Metadata(Yaml));
        _inventory.SetHolder(_session.PlayerState.Items);
        _inventory.Give("Pistol", 1);
        _session.PlayerState.Weapon = _session.PlayerState.ChosenWeapon = "Pistol";
        _session.PlayerState.Health = 100;

        // The player at 10,10 facing east, the boat a tile ahead
        _pawn = new PlayerPawn { State = _session.PlayerState, Angle = 0 };
        _pawn.SetPosition(10, 10);
        _session.PlayerState.Pawn = _pawn;
        _boat = _inventory.CreateActor("Boat")!;
        _boat.SetPosition(11, 10);
        _map.GetActors().AddLast(_boat);

        var bar = new StatusBarDrawing(null!, null, null!, null!, _inventory, null!, null!, null!, _session,
            new Configuration.GameSettings(), new StatusBarHooks(map => map, (text, _, _) => [text]));
        var weapons = new PlayerWeapons(_inventory, null!, bar, _session, new PlayerWeaponsHooks(_ => { }));
        (_sounds, _messages, _respawned, _crushed, _crushedPlayers, _wrecked) = ([], [], [], [], [], []);
        _drawnTurning = false;
        _vehicles = new Vehicles(_map, _inventory, _session,
            new VehiclesHooks(_sounds.Add, _messages.Add, () => { }, (x, y, vehicle, angles) => _respawned.Add((x, y, vehicle, angles)),
                (victim, damage) => _crushed.Add((victim, damage)),
                (victim, damage) => _crushedPlayers.Add((victim, damage)),
                _wrecked.Add, _ => _drawnTurning),
            weapons);
    }

    // The tank in the boat's place, boarded
    private Entities.Actors.Actor BoardTank() => BoardInstead("Tank");

    private Entities.Actors.Actor BoardInstead(string vehicle)
    {
        _map.GetActors().Remove(_boat);
        var tank = _inventory.CreateActor(vehicle)!;
        tank.SetPosition(11, 10);
        _map.GetActors().AddLast(tank);
        _vehicles.Board(tank, []);
        return tank;
    }

    [Test]
    public void Back_From_A_Stop_Goes_Into_Reverse_And_Forward_Brakes_Out_Of_It()
    {
        // Arrange
        BoardTank();

        // Act / Assert: back from a stop reverses, up to its reverse speed
        Assert.That(_vehicles.Throttle(1, 2), Is.EqualTo(-20 * 2));
        _vehicles.Throttle(1, 10);
        Assert.That(_session.PlayerState.VehicleSpeed, Is.EqualTo(-40));
        Assert.That(_session.PlayerState.VehicleThrottle, Is.EqualTo(100));    // all of its reverse
        Assert.That(_vehicles.Throttle(-1, 1), Is.EqualTo(-15));               // forward brakes...
        _vehicles.Throttle(-1, 1);
        Assert.That(_session.PlayerState.VehicleSpeed, Is.Zero);               // ...to a stop, not past it
        Assert.That(_vehicles.Throttle(-1, 1), Is.EqualTo(10));                // then forward
    }

    [TestCase(-140, 0, 1400, 0)]        // a run ahead (RunMove a tic), two tics of it at 700
    [TestCase(-70, 0, 700, 0)]          // a walk
    [TestCase(-900, 0, 1400, 0)]        // a mouse shoved forward is no faster
    [TestCase(140, 0, -700, 0)]
    [TestCase(0, 140, 0, 420)]
    [TestCase(0, -140, 0, -420)]
    [TestCase(-140, 70, 1400, 210)]     // both at once
    [TestCase(0, 0, 0, 0)]
    public void One_That_Walks_Answers_The_Controls_At_Once(int controlY, int controlSide, int ahead, int right)
    {
        // Arrange
        BoardInstead("Mech");

        // Act / Assert: and stops at once, with no speed kept
        Assert.That(_vehicles.Walk(controlY, controlSide, 2), Is.EqualTo(((int, int)?)(ahead, right)));
        Assert.That(_vehicles.Walk(0, 0, 2), Is.EqualTo(((int, int)?)(0, 0)));
        Assert.That((_session.PlayerState.VehicleSpeed, _session.PlayerState.VehicleThrottle), Is.EqualTo((0, 0)));
    }

    [Test]
    public void One_That_Walks_Goes_Back_And_Sideways_As_On_Foot_When_Its_Not_Said()
    {
        BoardInstead("PlainMech");

        Assert.That(_vehicles.Walk(70, 70, 1), Is.EqualTo(((int, int)?)(-400, 600)));
    }

    [Test]
    public void One_With_A_Throttle_Doesnt_Walk()
    {
        Assert.That(_vehicles.Walk(-70, 70, 1), Is.Null, "on foot");
        BoardTank();
        Assert.That(_vehicles.Walk(-70, 70, 1), Is.Null);
    }

    // Facing east at 11,10 (north is y less): what's trodden down is what's in the way it's going
    [TestCase(-70, 0, 12, 10, true)]
    [TestCase(-35, 0, 12, 10, true)]
    [TestCase(-15, 0, 12, 10, false)]   // too slow
    [TestCase(-70, 0, 10, 10, false)]   // behind
    [TestCase(70, 0, 10, 10, true)]
    [TestCase(0, 70, 11, 11, true)]     // to its right, south
    [TestCase(0, 70, 11, 9, false)]
    [TestCase(0, -70, 11, 9, true)]     // to its left, north
    [TestCase(0, -70, 12, 10, false)]   // ahead, stepping sideways
    [TestCase(0, 0, 12, 10, false)]
    public void One_That_Walks_Treads_Down_What_Is_In_The_Way_Its_Going(int controlY, int controlSide, int x, int y, bool trodden)
    {
        // Arrange
        BoardInstead("Mech");
        var dog = (Monster)_inventory.CreateActor("Dog")!;
        dog.SetPosition(x, y);
        dog.RuntimeFlags |= ObjFlags.Shootable;
        _map.GetActors().AddLast(dog);

        // Act
        _vehicles.Walk(controlY, controlSide, 1);

        // Assert
        Assert.That(_crushed, Has.Count.EqualTo(trodden ? 1 : 0));
    }

    [Test]
    public void Drag_Slows_It_With_Nothing_Pressed()
    {
        // Arrange
        BoardTank();
        _vehicles.Throttle(-1, 5);

        // Act
        _vehicles.Throttle(0, 4);

        // Assert
        Assert.That(_session.PlayerState.VehicleSpeed, Is.EqualTo(50 - 4 * 5));
    }

    [Test]
    public void Running_Into_Something_Stops_It_Dead()
    {
        // Arrange
        BoardTank();
        _vehicles.Throttle(-1, 5);

        // Act
        _vehicles.Stalled();

        // Assert
        Assert.That((_session.PlayerState.VehicleSpeed, _session.PlayerState.VehicleThrottle), Is.EqualTo((0, 0)));
    }

    [Test]
    public void Exit_Anywhere_Gets_Out_At_The_Side_With_No_Dock()
    {
        // Arrange: a wall to the north, so the south side
        BoardTank();
        _map.TileMap[11, 9] = 1;

        // Act
        bool wasRiding = _vehicles.TryLeave();

        // Assert
        Assert.That(wasRiding, Is.True);
        Assert.That(_vehicles.IsRiding, Is.False);
        Assert.That((_pawn.TileX, _pawn.TileY), Is.EqualTo(((byte)11, (byte)11)));
        Assert.That(_respawned, Is.EqualTo(new[] { (11, 10, "Tank", 0) }));
    }

    [Test]
    public void Exit_Anywhere_Never_Puts_Them_Where_Players_Are_Kept_Out()
    {
        // Arrange: walls all round but behind, where players are kept out
        BoardTank();
        (_map.TileMap[11, 9], _map.TileMap[11, 11], _map.TileMap[12, 10]) = (1, 1, 1);
        _map.SetMonsterBlock(10, 10, MapManager.MonsterBlock.Players);

        // Act
        _vehicles.TryLeave();

        // Assert
        Assert.That(_vehicles.IsRiding, Is.True);
        Assert.That(_vehicles.ExitBeside(), Is.Null);
    }

    [Test]
    public void Its_Weapon_Is_In_Hand_While_Riding_And_The_Old_One_Comes_Back()
    {
        // Act
        BoardTank();

        // Assert: the cannon in hand, kept there
        Assert.That(_session.PlayerState.Weapon, Is.EqualTo("Cannon"));
        Assert.That(_inventory.Has("Cannon"), Is.True);
        _session.PlayerState.Weapon = _session.PlayerState.ChosenWeapon = "Pistol";
        _vehicles.Tick();
        Assert.That(_session.PlayerState.Weapon, Is.EqualTo("Cannon"));

        // Getting out: the cannon goes, the pistol's back
        _vehicles.TryLeave();
        Assert.That(_session.PlayerState.Weapon, Is.EqualTo("Pistol"));
        Assert.That(_inventory.Has("Cannon"), Is.False);
        Assert.That(_session.PlayerState.VehicleGun, Is.Null);
    }

    [Test]
    public void Dying_In_It_Takes_Its_Weapon_Away()
    {
        // Arrange
        BoardTank();
        _session.PlayerState.Health = 0;

        // Act
        _vehicles.Tick();

        // Assert
        Assert.That(_vehicles.IsRiding, Is.False);
        Assert.That(_inventory.Has("Cannon"), Is.False);
    }

    [Test]
    public void Dying_In_It_Leaves_Its_Wreck_Where_They_Died()
    {
        // Arrange: driven a tile on, then killed
        BoardTank();
        _pawn.SetPosition(12, 10);
        _session.PlayerState.Health = 0;

        // Act
        _vehicles.Tick();

        // Assert: the wreck put down there, and the tank to come back
        Assert.That(_respawned, Is.EqualTo(new[] { (12, 10, "TankWreck", 0) }));
        Assert.That(_wrecked, Is.EqualTo(new[] { "Tank" }));
        Assert.That(_vehicles.IsRiding, Is.False);
    }

    [Test]
    public void A_New_Level_Ends_The_Ride_With_No_Wreck()
    {
        // Arrange
        BoardTank();
        _session.GameState.MapOn = "NEXTMAP";

        // Act
        _vehicles.Tick();

        // Assert
        Assert.That(_respawned, Is.Empty);
        Assert.That(_wrecked, Is.Empty);
    }

    // Another player a tile ahead of the tank, on a team
    private PlayerPawn OtherPlayerAhead(int team)
    {
        var other = new Entities.PlayerState { Health = 100, Team = team };
        var pawn = new PlayerPawn { State = other, Active = ActiveType.Yes };
        pawn.SetPosition(12, 10);
        other.Pawn = pawn;
        _session.Players.Add(other);
        return pawn;
    }

    [Test]
    public void At_Speed_It_Runs_Down_A_Rival_Player_Ahead()
    {
        // Arrange: a deathmatch, someone a tile ahead
        _session.SetGameMode(GameMode.Deathmatch);
        _pawn.Active = ActiveType.Yes;
        BoardTank();
        var rival = OtherPlayerAhead(0);

        // Act
        _vehicles.Throttle(-1, 5);
        _vehicles.Throttle(-1, 1);

        // Assert: hit once, and not again so soon
        Assert.That(_crushedPlayers, Is.EqualTo(new[] { (rival, 30) }));
    }

    [Test]
    public void It_Never_Runs_Down_A_Teammate_Or_A_Coop_Partner()
    {
        // Arrange: team deathmatch, a teammate ahead
        _session.SetGameMode(GameMode.TeamDeathmatch);
        BoardTank();
        OtherPlayerAhead(_session.PlayerState.Team);

        // Act / Assert
        _vehicles.Throttle(-1, 8);
        Assert.That(_crushedPlayers, Is.Empty);

        // and in co-op
        _session.SetGameMode(GameMode.Coop);
        _vehicles.Throttle(-1, 8);
        Assert.That(_crushedPlayers, Is.Empty);
    }

    [Test]
    public void At_Speed_It_Runs_Down_An_Enemy_Ahead_Once_In_A_While()
    {
        // Arrange: a dog a tile ahead, up to crushing speed
        BoardTank();
        var dog = (Monster)_inventory.CreateActor("Dog")!;
        dog.SetPosition(12, 10);
        dog.RuntimeFlags |= ObjFlags.Shootable;
        _map.GetActors().AddLast(dog);
        _vehicles.Throttle(-1, 4);
        Assert.That(_crushed, Is.Empty);        // 40: too slow

        // Act
        _vehicles.Throttle(-1, 1);
        _vehicles.Throttle(-1, 1);

        // Assert: hit once, and not again so soon
        Assert.That(_crushed, Is.EqualTo(new[] { (dog, 30) }));
        Assert.That(_sounds, Is.EqualTo(new[] { "tank/crush" }));
    }

    [Test]
    public void An_Enemy_Hurt_And_Moved_After_Being_Run_Down_Is_Still_Spared_A_While()
    {
        // Arrange: a dog run down, which then loses health and moves (its record's value changes)
        BoardTank();
        var dog = (Monster)_inventory.CreateActor("Dog")!;
        dog.SetPosition(12, 10);
        dog.RuntimeFlags |= ObjFlags.Shootable;
        _map.GetActors().AddLast(dog);
        _vehicles.Throttle(-1, 5);
        dog.Hitpoints -= 5;
        dog.X += 0x100;

        // Act
        Assert.DoesNotThrow(() => _vehicles.Throttle(-1, 1));
        Assert.DoesNotThrow(() => _vehicles.Throttle(-1, 40));

        // Assert: once at first, then again once its wait was over
        Assert.That(_crushed, Has.Count.EqualTo(2));
    }

    [Test]
    public void Running_Down_An_Enemy_That_Drops_Something_Is_Safe()
    {
        // Arrange: the dog's death adds an actor to the level, as a guard's dropped clip does
        BoardTank();
        var dog = (Monster)_inventory.CreateActor("Dog")!;
        dog.SetPosition(12, 10);
        dog.RuntimeFlags |= ObjFlags.Shootable;
        _map.GetActors().AddLast(dog);
        var drop = _inventory.CreateActor("Dog")!;
        var vehicles = new Vehicles(_map, _inventory, _session,       // riding the same tank, its hook dropping something
            new VehiclesHooks(_ => { }, _ => { }, () => { }, (_, _, _, _) => { }, (victim, _) => _map.GetActors().AddLast(drop)));

        // Act / Assert
        Assert.DoesNotThrow(() => vehicles.Throttle(-1, 8));
        Assert.That(_map.GetActors(), Does.Contain(drop));
    }

    [Test]
    public void It_Doesnt_Run_Down_An_Enemy_Behind_It()
    {
        // Arrange: a dog a tile behind, going forward at speed
        BoardTank();
        var dog = (Monster)_inventory.CreateActor("Dog")!;
        dog.SetPosition(10, 10);
        dog.RuntimeFlags |= ObjFlags.Shootable;
        _map.GetActors().AddLast(dog);

        // Act
        _vehicles.Throttle(-1, 8);

        // Assert
        Assert.That(_crushed, Is.Empty);
    }

    [Test]
    public void A_Board_Puts_The_Player_On_Its_Tile_Riding_It()
    {
        // Arrange: facing a little off east
        _pawn.Angle = 15;

        // Act
        _vehicles.Board(_boat, ["boat/in", "In the boat"]);

        // Assert
        Assert.That(_vehicles.IsRiding, Is.True);
        Assert.That(_session.PlayerState.Vehicle, Is.EqualTo("Boat"));
        Assert.That((_pawn.TileX, _pawn.TileY, _pawn.Angle), Is.EqualTo(((byte)11, (byte)10, (short)0)));
        Assert.That(_sounds, Is.EqualTo(new[] { "boat/in" }));
        Assert.That(_messages, Is.EqualTo(new[] { "In the boat" }));
    }

    [TestCase(true, 90)]      // drawn from its sides: they face the way it faces
    [TestCase(false, 0)]      // seen from the front only: the way they used it from
    public void Getting_Into_One_Drawn_From_Its_Sides_Turns_Them_To_Face_Its_Way(bool drawnTurning, int facing)
    {
        // Arrange: the boat faces north; the player, a little off east
        _drawnTurning = drawnTurning;
        _boat.Dir = ObjDir.North;
        _pawn.Angle = 15;

        // Act
        _vehicles.Board(_boat, []);

        // Assert
        Assert.That(_pawn.Angle, Is.EqualTo((short)facing));
    }

    [Test]
    public void Getting_Out_Leaves_It_Facing_The_Way_Its_Rider_Did()
    {
        // Arrange: a wall to the north, so out at the south side; turned to the northwest-ish
        BoardTank();
        _map.TileMap[11, 9] = 1;
        _pawn.Angle = 140;

        // Act
        _vehicles.TryLeave();

        // Assert
        Assert.That(_respawned, Is.EqualTo(new[] { (11, 10, "Tank", 135) }));
    }

    [Test]
    public void A_Wreck_Faces_The_Way_Its_Rider_Did()
    {
        // Arrange: heading south, then killed
        BoardTank();
        _pawn.Angle = 265;
        _session.PlayerState.Health = 0;

        // Act
        _vehicles.Tick();

        // Assert
        Assert.That(_respawned, Is.EqualTo(new[] { (11, 10, "TankWreck", 270) }));
    }

    [TestCase(0, 0)]
    [TestCase(22, 0)]
    [TestCase(23, 45)]
    [TestCase(200, 180)]
    [TestCase(340, 0)]
    [TestCase(-10, 0)]
    [TestCase(359, 0)]
    public void Left_Behind_It_Faces_The_Nearest_Of_The_Eight_Ways(int angle, int angles) =>
        Assert.That(Vehicles.ParkedAngles(angle), Is.EqualTo(angles));

    [Test]
    public void Forward_Picks_Up_Speed_To_The_Top_And_Back_Slows_It()
    {
        // Arrange
        _vehicles.Board(_boat, []);

        // Act / Assert: forward is a negative controlY, as the player's movement has it
        Assert.That(_vehicles.Throttle(-1, 3), Is.EqualTo(30 * 3));
        Assert.That(_session.PlayerState.VehicleThrottle, Is.EqualTo(30));
        _vehicles.Throttle(-1, 20);
        Assert.That(_session.PlayerState.VehicleSpeed, Is.EqualTo(100));
        Assert.That(_vehicles.Throttle(0, 1), Is.EqualTo(100));            // holds its speed with nothing pressed
        _vehicles.Throttle(1, 2);
        Assert.That(_session.PlayerState.VehicleSpeed, Is.EqualTo(50));
        Assert.That(_vehicles.Throttle(1, 10), Is.Zero);                   // never backwards
    }

    [Test]
    public void Getting_Out_Onto_The_Dock_Ahead_Leaves_The_Boat_Behind()
    {
        // Arrange: docks ahead and behind
        _vehicles.Board(_boat, []);
        _vehicles.Throttle(-1, 5);
        _map.SetDock(12, 10, true);
        _map.SetDock(10, 10, true);

        // Act
        Assert.That(_vehicles.Hint(), Is.EqualTo("BOATOUT"));
        Assert.That(_vehicles.DockMessage(), Is.EqualTo("Use: step onto the dock"));
        bool wasRiding = _vehicles.TryLeave();

        // Assert
        Assert.That(wasRiding, Is.True);
        Assert.That(_vehicles.IsRiding, Is.False);
        Assert.That(_session.PlayerState.VehicleSpeed, Is.Zero);
        Assert.That((_pawn.TileX, _pawn.TileY), Is.EqualTo(((byte)12, (byte)10)));
        Assert.That(_respawned, Is.EqualTo(new[] { (11, 10, "Boat", 0) }));
        Assert.That(_sounds, Is.EqualTo(new[] { "boat/out" }));
        Assert.That(_messages, Is.EqualTo(new[] { "Out of the boat" }));
    }

    [Test]
    public void With_No_Dock_Beside_Them_They_Stay_In_And_Are_Told()
    {
        // Arrange
        _vehicles.Board(_boat, []);

        // Act
        bool wasRiding = _vehicles.TryLeave();

        // Assert
        Assert.That(wasRiding, Is.True);
        Assert.That(_vehicles.IsRiding, Is.True);
        Assert.That(_vehicles.Hint(), Is.Null);
        Assert.That(_vehicles.DockMessage(), Is.Null);
        Assert.That(_messages, Is.EqualTo(new[] { "Nowhere to get out" }));
        Assert.That(_respawned, Is.Empty);
    }

    [Test]
    public void Use_When_Not_Riding_Isnt_Getting_Out()
    {
        Assert.That(_vehicles.TryLeave(), Is.False);
    }

    [Test]
    public void Dying_Or_A_New_Level_Ends_The_Ride()
    {
        // Arrange
        _vehicles.Board(_boat, []);
        _session.GameState.MapOn = "NEXTMAP";

        // Act
        _vehicles.Tick();

        // Assert
        Assert.That(_vehicles.IsRiding, Is.False);
    }

    [Test]
    public void A_Dock_Marks_Only_Its_Tile()
    {
        _map.SetDock(3, 4, true);
        Assert.That(_map.IsDock(3, 4), Is.True);
        Assert.That(_map.IsDock(4, 4), Is.False);
        Assert.That(_map.IsDock(-1, 4), Is.False);
    }
}
