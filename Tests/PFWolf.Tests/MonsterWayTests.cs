using System.Reflection;
using PFWolf.Constants;
using PFWolf.Entities.Actors;
using PFWolf.Enums;

namespace PFWolf.Tests;

/// <summary>What a monster finding its way (Monster.PathTo, the scripts' actor:pathto) takes as in it: things that never move, and the doors it won't open</summary>
public class MonsterWayTests
{
    private const string Yaml = """
        Inventory: {}
        Key: { parent: Inventory }
        GoldKey: { parent: Key }
        Monster: {}
        Guard:
          parent: Monster
          properties: { speed: 512 }
          states:
            Spawn: [{ sprite: GARD, frames: [A], tics-per-frame: -1 }]
        Soldier: { parent: Guard, flags: [NEEDSPLAYERKEY] }
        Alien: { parent: Guard, flags: [NOLOCKEDDOORS] }
        Dog: { parent: Guard, flags: [NODOORS] }
        Tree:
          parent: Guard
          properties: { speed: 0 }
        Crate: { parent: Guard, flags: [STATIONARY] }
        """;

    private MapManager _map = null!;
    private GameSession _session = null!;
    private InventoryManager _actors = null!;
    private ActorWorld _world = null!;
    private Doors _doors = null!;

    [SetUp]
    public void MakeLevel()
    {
        _session = new GameSession();
        _map = new MapManager(new Lazy<AssetManager>(() => new AssetManager()), null!, _session, null)
        {
            MapWidth = MapConstants.ClassicMapSize, MapHeight = MapConstants.ClassicMapSize,
            TileMap = new ushort[MapConstants.ClassicMapSize, MapConstants.ClassicMapSize],
            ActorAt = new Actor?[MapConstants.ClassicMapSize, MapConstants.ClassicMapSize],
        };
        typeof(MapManager).GetField("mapsegs", BindingFlags.NonPublic | BindingFlags.Instance)!
            .SetValue(_map, Enumerable.Range(0, MapManager.LevelPlanes).Select(_ => new ushort[MapConstants.ClassicMapArea]).ToArray());
        _actors = new InventoryManager(ActorDefs.Metadata(Yaml));
        _actors.SetHolder(_session.PlayerState.Items);
        _session.ActingChanged = p => _actors.SetHolder(p.Items);
        _session.PlayerState.Pawn = new PlayerPawn { State = _session.PlayerState };
        _map.GetActors().AddFirst(_session.PlayerState.Pawn);
        _doors = new Doors(null!, null!, _map, _actors, null!, _session, null!);
        _world = new ActorWorld(null!, null!, null!, _actors, null!, _map, null!, null!, _doors, null!, null!, null!,
            null!, null!, null!, null!, null!, null!, null!, null, null, _session);
    }

    private Monster Make(string className, int x, int y)
    {
        var monster = (Monster)_actors.CreateActor(className)!;
        monster.World = _world;
        monster.SetPosition(x, y);
        monster.RuntimeFlags |= ObjFlags.Shootable;
        _map.GetActors().AddLast(monster);
        _map.MarkActorTile(monster);
        return monster;
    }

    // A door on the tile in a wall right across the level, the only way from one side to the other
    private void DoorInAWall(int x, int y, string lockItem)
    {
        for (int row = 0; row < MapConstants.ClassicMapSize; row++)
            _map.ActorAt[x, row] = new Wall(1);
        _doors.DoorObjList[0] = new DoorObject { TileX = (byte)x, TileY = (byte)y, MapLock = lockItem };
        _map.ActorAt[x, y] = new Door(0);
    }

    [TestCase("Tree")]
    [TestCase("Crate")]
    public void Its_Way_Goes_Round_Something_Living_That_Never_Moves(string inTheWay)
    {
        // Arrange: right in front of it
        var guard = Make("Guard", 10, 10);
        Make(inTheWay, 11, 10);

        // Act, Assert: not straight on, nor cutting its corner
        Assert.That(guard.PathTo(14, 10), Is.EqualTo(ObjDir.North).Or.EqualTo(ObjDir.South));
        Assert.That(guard.CanPassTile(11, 10), Is.False);
        Assert.That(guard.CanPassDiagonally(11, 10), Is.False);
    }

    [Test]
    public void Once_It_Is_Broken_The_Way_Is_Open()
    {
        var guard = Make("Guard", 10, 10);
        Make("Tree", 11, 10).RuntimeFlags &= ~ObjFlags.Shootable;

        Assert.That(guard.PathTo(14, 10), Is.EqualTo(ObjDir.East));
    }

    [Test]
    public void Another_Enemy_Does_Not_Count_As_It_Moves_On()
    {
        var guard = Make("Guard", 10, 10);
        Make("Guard", 11, 10);

        Assert.That(guard.PathTo(14, 10), Is.EqualTo(ObjDir.East));
    }

    [TestCase("Guard", "", true)]
    [TestCase("Soldier", "", true)]
    [TestCase("Alien", "", true)]
    [TestCase("Dog", "", false)]            // no doors at all
    [TestCase("Guard", "GoldKey", true)]    // Wolf3D's guards open any
    [TestCase("Soldier", "GoldKey", false)]
    [TestCase("Alien", "GoldKey", false)]
    public void Which_Doors_It_Goes_Through_Is_Its_Flags(string className, string lockItem, bool goes)
    {
        // Arrange
        DoorInAWall(12, 10, lockItem);
        var monster = Make(className, 11, 10);

        // Act: finding its way, and stepping into the doorway
        int door = -1;
        _session.DemoPlayback = true;       // CheckSide leaves opening it to TryWalk
        var step = monster.CheckSide(12, 10, ref door);

        // Assert
        Assert.That(monster.PathTo(14, 10), goes ? Is.EqualTo(ObjDir.East) : Is.Null);
        Assert.That(step, Is.EqualTo(goes ? 2 : 0));
        Assert.That(door, Is.EqualTo(goes ? 0 : -1));
    }

    [Test]
    public void A_Player_With_The_Key_Lets_A_Soldier_Through_But_Not_An_Alien()
    {
        // Arrange
        DoorInAWall(12, 10, "GoldKey");
        var soldier = Make("Soldier", 11, 10);
        var alien = Make("Alien", 11, 12);

        // Act
        _actors.Give("GoldKey", 1);

        // Assert
        Assert.That(soldier.PathTo(14, 10), Is.EqualTo(ObjDir.East));
        Assert.That(alien.CanPassTile(12, 10), Is.False);
    }
}
