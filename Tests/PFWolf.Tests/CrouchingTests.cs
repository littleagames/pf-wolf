using PFWolf.Constants;
using PFWolf.Entities;
using PFWolf.Entities.Actors;
using PFWolf.Enums;

namespace PFWolf.Tests;

/// <summary>The crouch button: the view, the walk, and what enemies and back-stabs make of it (Gameplay/Crouching.cs)</summary>
public class CrouchingTests
{
    private const string Yaml = """
        Inventory:
          properties:
            "inventory.amount": 1
            "inventory.maxamount": 1
        Weapon:
          parent: Inventory
        Knife:
          parent: Weapon
          properties:
            "weapon.backstab": true
        SneakKnife:
          parent: Knife
          properties:
            "weapon.backstabcrouched": true
        Player:
          properties:
            "player.eyeheight": 32
        Sneak:
          parent: Player
          properties:
            "player.crouchheight": 16
            "player.crouchspeed": 0.5
        Boat: {}
        Mech:
          properties:
            "vehicle.eyeheight": 54
        Monster: {}
        Guard:
          parent: Monster
          states:
            Spawn:
              - sprite: GARD
                frames: [A]
                tics-per-frame: -1
            Chase:
              - sprite: GARD
                frames: [B]
                tics-per-frame: -1
        """;

    private const int Tile = (int)MapConstants.TileGlobal;

    private GameSession _session = null!;
    private InventoryManager _actors = null!;
    private MapManager _map = null!;
    private PlayerClassRules _classes = null!;
    private Crouching _crouching = null!;

    [SetUp]
    public void MakeLevel()
    {
        _session = new GameSession { Tics = 1 };
        _map = new MapManager(new Lazy<AssetManager>(() => new AssetManager()), null!, _session, null)
        {
            MapWidth = MapConstants.ClassicMapSize, MapHeight = MapConstants.ClassicMapSize,
            TileMap = new ushort[MapConstants.ClassicMapSize, MapConstants.ClassicMapSize],
            ActorAt = new Actor?[MapConstants.ClassicMapSize, MapConstants.ClassicMapSize],
        };
        // empty planes, as a loaded level has (walking looks at the floor codes)
        typeof(MapManager).GetField("mapsegs", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
            .SetValue(_map, Enumerable.Range(0, MapManager.LevelPlanes).Select(_ => new ushort[MapConstants.ClassicMapArea]).ToArray());
        _actors = new InventoryManager(ActorDefs.Metadata(Yaml));
        var player = _session.PlayerState;
        player.Pawn = new PlayerPawn { State = player };
        player.Health = 100;
        player.PlayerClass = "Sneak";
        _classes = new PlayerClassRules(null!, _actors, _session);
        _crouching = new Crouching(_classes, _session);
        _classes.StandUp(player);
    }

    // So many frames of a tic each, with the crouch button down or not
    private void Hold(bool crouch, int frames = 1)
    {
        for (int i = 0; i < frames; i++)
        {
            var cmd = new TicCmd();
            cmd.SetDown(ButtonType.Crouch, crouch);
            _session.PlayerInput.Begin(cmd);
            _crouching.Tick();
        }
    }

    // A guard facing east in the middle of tile 10,10, and the player so far from it
    private Monster GuardWithPlayerAt(double east, double south, ObjDir facing = ObjDir.East)
    {
        var guard = (Monster)_actors.CreateActor("Guard")!;
        guard.World = new ActorWorld(null!, null!, null!, null!, null!, _map, null!, null!, null!, null!, null!, null!,
            null!, null!, null!, null!, null!, null!, null!, null, null, _session);
        guard.SetPosition(10, 10);
        guard.Dir = facing;
        (_session.Player.X, _session.Player.Y) = (guard.X + (int)(east * Tile), guard.Y + (int)(south * Tile));
        return guard;
    }

    [Test]
    public void The_View_Eases_Down_While_Its_Held_And_Back_Up_After()
    {
        // Arrange
        var player = _session.PlayerState;

        // Act / Assert: crouching at once, the view after it
        Hold(true);
        Assert.That((player.Crouching, player.EyeZ), Is.EqualTo((true, 32 - Crouching.DropPerTic)));
        Hold(true, 30);
        Assert.That((player.Crouching, player.EyeZ), Is.EqualTo((true, 16)));
        Hold(false);
        Assert.That((player.Crouching, player.EyeZ), Is.EqualTo((false, 16 + Crouching.DropPerTic)));
        Hold(false, 30);
        Assert.That((player.EyeZ, player.CrouchDrop), Is.EqualTo((32, 0)));
    }

    [Test]
    public void A_Class_Without_A_Crouch_Height_Cant()
    {
        _session.PlayerState.PlayerClass = "Player";

        Hold(true, 10);

        Assert.That((_session.PlayerState.Crouching, _session.PlayerState.EyeZ), Is.EqualTo((false, 32)));
    }

    [Test]
    public void Riding_Or_Dead_They_Come_Up()
    {
        // Arrange
        Hold(true, 30);

        // Act / Assert
        _session.PlayerState.Vehicle = "Boat";
        Hold(true, 30);
        Assert.That((_session.PlayerState.Crouching, _session.PlayerState.EyeZ), Is.EqualTo((false, 32)), "riding");
        _session.PlayerState.Vehicle = null;
        _session.PlayerState.Health = 0;
        Hold(true);
        Assert.That(_session.PlayerState.Crouching, Is.False, "dead");
    }

    [Test]
    public void A_Vehicles_Eye_Height_Is_Eased_Up_To_And_Back_From()
    {
        // Arrange
        var player = _session.PlayerState;
        player.Vehicle = "Mech";

        // Act / Assert
        Hold(false);
        Assert.That(player.EyeZ, Is.EqualTo(32 + Crouching.DropPerTic));
        Hold(true, 30);
        Assert.That((player.Crouching, player.EyeZ, player.VehicleRise), Is.EqualTo((false, 54, 22)), "no crouching in it");
        player.Vehicle = null;
        Hold(false);
        Assert.That(player.EyeZ, Is.EqualTo(54 - Crouching.DropPerTic));
        Hold(false, 30);
        Assert.That((player.EyeZ, player.VehicleRise), Is.EqualTo((32, 0)));
    }

    [Test]
    public void Climbing_In_From_A_Crouch_Comes_Up_To_The_Vehicles_Height()
    {
        // Arrange
        Hold(true, 30);

        // Act
        _session.PlayerState.Vehicle = "Mech";
        Hold(false, 40);

        // Assert, and back on their feet at once (dead, or a new level) with nothing of it left
        Assert.That(_session.PlayerState.EyeZ, Is.EqualTo(54));
        _classes.StandUp(_session.PlayerState);
        Assert.That((_session.PlayerState.EyeZ, _session.PlayerState.VehicleRise), Is.EqualTo((32, 0)));
    }

    [TestCase("Mech", 54)]
    [TestCase("Boat", 32)]      // no height of its own
    [TestCase(null, 32)]
    public void A_Loaded_Game_Starts_At_The_Vehicles_Height(string? vehicle, int height)
    {
        // Arrange: as a load leaves them, standing, with the vehicle put back
        var player = _session.PlayerState;
        player.Vehicle = vehicle;

        // Act / Assert: there at once, and it stays there
        _classes.SettleEyes(player);
        Assert.That(player.EyeZ, Is.EqualTo(height));
        Hold(false);
        Assert.That(player.EyeZ, Is.EqualTo(height));

        // and getting out still comes back down to standing
        player.Vehicle = null;
        Hold(false, 30);
        Assert.That((player.EyeZ, player.VehicleRise), Is.EqualTo((32, 0)));
    }

    [Test]
    public void An_Eye_Height_Set_Otherwise_Is_Kept()
    {
        // Arrange: the eyeheight command's
        _session.PlayerState.EyeZ = 50;

        // Act / Assert
        Hold(false, 5);
        Assert.That(_session.PlayerState.EyeZ, Is.EqualTo(50));
        Hold(true, 40);
        Assert.That(_session.PlayerState.EyeZ, Is.EqualTo(16));
        Hold(false, 40);
        Assert.That(_session.PlayerState.EyeZ, Is.EqualTo(50));
    }

    [Test]
    public void Standing_Up_At_Once_Leaves_Nothing_Of_The_Crouch()
    {
        Hold(true, 30);

        _classes.StandUp(_session.PlayerState);

        Assert.That((_session.PlayerState.EyeZ, _session.PlayerState.CrouchDrop, _session.PlayerState.Crouching), Is.EqualTo((32, 0, false)));
    }

    [TestCase(false, 1.0)]
    [TestCase(true, 0.5)]
    public void Crouching_They_Walk_At_Their_Classs_Share(bool crouching, double share)
    {
        // Arrange
        var pawn = _session.Player;
        (pawn.X, pawn.Y, pawn.Angle) = (10 * Tile + Tile / 2, 10 * Tile + Tile / 2, 0);
        _session.PlayerState.Crouching = crouching;
        var movement = new PlayerMovement(_map, new AudioManager(new Lazy<AssetManager>(() => null!), _session),
            new PushWalls(null!, null!, _session), _session,
            new PlayerMovementHooks(_classes.PlayerFactor, () => 20, _ => { }, (_, _, _, _, _, _, _) => null, (_, _) => { }, (_, _, _, _) => { }));
        _session.PlayerInput.Begin(new TicCmd { ControlY = -35 });

        // Act
        movement.ControlMovement(pawn);

        // Assert: how far the walk went for
        Assert.That(_session.PlayerState.ThrustSpeed, Is.EqualTo((int)(35 * GameConstants.MoveScale * share)));
    }

    [TestCase(-1.0, 0.0, "East")]       // straight behind it
    [TestCase(-1.2, 0.9, "East")]
    [TestCase(0.0, 1.0, "North")]
    [TestCase(0.0, -1.0, "South")]
    [TestCase(1.0, 0.0, "West")]
    [TestCase(-0.8, 0.8, "NorthEast")]
    public void Behind_An_Enemy_They_Are_Noticed_Standing_But_Not_Crouching(double east, double south, string facing)
    {
        // Arrange
        var guard = GuardWithPlayerAt(east, south, Enum.Parse<ObjDir>(facing));

        // Act / Assert: standing, within a tile and a half is enough, as in Wolf3D
        Assert.That(guard.CanSee(_session.Player), Is.True, "standing");
        _session.PlayerState.Crouching = true;
        Assert.That(guard.CanSee(_session.Player), Is.False, "crouching");
    }

    [TestCase(1.0, 0.0)]
    [TestCase(0.5, 1.2)]
    public void In_Front_Of_An_Enemy_Crouching_Hides_No_One(double east, double south)
    {
        // Arrange
        var guard = GuardWithPlayerAt(east, south);
        _session.PlayerState.Crouching = true;

        // Act / Assert
        Assert.That(guard.CanSee(_session.Player), Is.True);
    }

    [TestCase("Knife", false, true)]        // as ever
    [TestCase("Knife", true, true)]
    [TestCase("SneakKnife", false, false)]
    [TestCase("SneakKnife", true, true)]
    public void A_Crouched_Back_Stab_Needs_The_Crouch(string weapon, bool crouching, bool stabs)
    {
        // Arrange: the player right behind the guard, both facing east
        var (guard, attacks) = KnifeBehindGuard(ObjDir.East, weapon, crouching);

        // Act / Assert
        Assert.That(attacks.BackstabTarget(), stabs ? Is.SameAs(guard) : Is.Null);
    }

    [Test]
    public void One_That_Faces_No_Way_Has_No_Back_To_Stab()
    {
        // Arrange: mapdefs `angles: -1` (its angle is left at 0, east)
        var (_, attacks) = KnifeBehindGuard(ObjDir.NoDir, "Knife", crouching: false);

        // Act / Assert
        Assert.That(attacks.BackstabTarget(), Is.Null);
    }

    // A guard that keeps the blows dealt to it (its type, as Monster.Damage would see it) instead of taking them
    private sealed record BlowRecorder : Monster
    {
        [System.Diagnostics.CodeAnalysis.SetsRequiredMembers]
        public BlowRecorder(Monster guard) : base(guard) { }
        public List<(uint Damage, string? Type)> Blows { get; } = [];
        internal override void Damage(uint damage, PFWolf.Entities.Actors.Actor? attacker = null) => Blows.Add((damage, BlowType));
    }

    [TestCase(false, true)]
    [TestCase(true, false)]     // already fighting: an ordinary blow (at most 15)
    public void A_Back_Stab_Kills_Only_An_Unaware_Enemy(bool fighting, bool stabbed)
    {
        // Arrange: right behind the guard (25 health), both facing east
        var (guard, attacks) = KnifeBehindGuard(ObjDir.East, "Knife", crouching: false);
        var recorder = new BlowRecorder(guard);
        _map.GetActors().Remove(guard);
        _map.GetActors().AddLast(recorder);
        if (fighting)
            recorder.RuntimeFlags |= ObjFlags.AttackMode;

        // Act
        attacks.KnifeAttack(_session.Player);

        // Assert: a back-stab is a blow of all its health, of the Backstab type
        Assert.That(recorder.Blows, Has.Count.EqualTo(1));
        var (damage, type) = recorder.Blows[0];
        if (stabbed)
            Assert.That((damage, type), Is.EqualTo((25u, "Backstab")));
        else
            Assert.That(damage <= 15 && type == null, Is.True, $"{damage} {type}");
    }

    // An unaware guard facing that way, and the player just west of it, facing east, weapon in hand
    private (Monster Guard, PlayerAttacks Attacks) KnifeBehindGuard(ObjDir facing, string weapon, bool crouching)
    {
        var guard = GuardWithPlayerAt(-1.1, 0, facing);
        guard.Hitpoints = 25;
        guard.RuntimeFlags |= ObjFlags.Shootable | ObjFlags.Visible;
        guard.ViewX = 160;
        guard.TransX = 0x10000;
        _map.GetActors().AddLast(guard);
        _session.Player.Angle = 0;
        _session.PlayerState.Weapon = weapon;
        _session.PlayerState.Crouching = crouching;
        var player = _session.Player;
        var attacks = new PlayerAttacks(_map, _actors, new FactionManager(new Lazy<AssetManager>(() => new AssetManager()), new Lazy<InventoryManager>(() => _actors)), null!, _session,
            new PlayerAttackHooks(() => (player.X, player.Y, 0, 0x10000), () => 160, () => 10, (_, _, _) => { }, _ => { }, () => 1));
        return (guard, attacks);
    }
}
