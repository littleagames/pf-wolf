using System.Reflection;
using PFWolf.Assets;
using PFWolf.Constants;
using PFWolf.Entities.Actors;
using PFWolf.Enums;

namespace PFWolf.Tests;

/// <summary>A monster at speed 0 (an MG nest's gunner) picking its next way (Monster.SelectDodgeDir, SelectChaseDir, SelectRunDir)</summary>
public class EmplacedMonsterTests
{
    private const string Yaml = """
        Monster: {}
        Guard:
          parent: Monster
          states:
            Spawn:
              - sprite: GARD
                frames: [A]
                tics-per-frame: -1
        """;

    private MapManager _map = null!;
    private Monster _gunner = null!;

    [SetUp]
    public void MakeLevel()
    {
        var session = new GameSession();
        _map = new MapManager(new Lazy<AssetManager>(() => new AssetManager()), null!, session, null)
        {
            MapWidth = MapConstants.ClassicMapSize, MapHeight = MapConstants.ClassicMapSize,
            TileMap = new ushort[MapConstants.ClassicMapSize, MapConstants.ClassicMapSize],
            ActorAt = new Actor?[MapConstants.ClassicMapSize, MapConstants.ClassicMapSize],
        };
        typeof(MapManager).GetField("mapsegs", BindingFlags.NonPublic | BindingFlags.Instance)!
            .SetValue(_map, Enumerable.Range(0, MapManager.LevelPlanes).Select(_ => new ushort[MapConstants.ClassicMapArea]).ToArray());
        var actors = new InventoryManager(ActorDefs.Metadata(Yaml));
        var factions = new FactionManager(new Lazy<AssetManager>(() => new AssetManager()), new Lazy<InventoryManager>(() => actors));
        var world = new ActorWorld(null!, null!, null!, actors, null!, _map, factions, null!, null!, null!, null!, null!,
            null!, null!, null!, null!, null!, null!, null!, null, null, session);

        Monster Make(int x, int y)
        {
            var monster = (Monster)actors.CreateActor("Guard")!;
            monster.World = world;
            monster.SetPosition(x, y);
            monster.Dir = ObjDir.NoDir;
            monster.Hitpoints = 25;
            monster.RuntimeFlags |= ObjFlags.Shootable;
            _map.GetActors().AddLast(monster);
            return monster;
        }

        _gunner = Make(10, 10);
        var target = Make(4, 8);
        target.Faction = FactionTable.DefaultPlayerFaction;
        _gunner.Target = target;
    }

    private static void Pick(Monster monster, string way)
    {
        switch (way)
        {
            case "dodge": monster.SelectDodgeDir(); break;
            case "chase": monster.SelectChaseDir(); break;
            case "run": monster.SelectRunDir(); break;
        }
    }

    [TestCase("dodge")]
    [TestCase("chase")]
    [TestCase("run")]
    public void At_Speed_0_It_Stays_On_Its_Tile_And_Keeps_No_Facing(string way)
    {
        // Arrange
        _gunner.Speed = 0;

        // Act
        Pick(_gunner, way);

        // Assert
        Assert.That((_gunner.TileX, _gunner.TileY), Is.EqualTo(((byte)10, (byte)10)));
        Assert.That(_gunner.Dir, Is.EqualTo(ObjDir.NoDir));
    }

    [TestCase("dodge")]
    [TestCase("chase")]
    [TestCase("run")]
    public void One_That_Walks_Sets_Off_For_The_Next_Tile(string way)
    {
        // Arrange
        _gunner.Speed = 512;

        // Act
        Pick(_gunner, way);

        // Assert
        Assert.That((_gunner.TileX, _gunner.TileY), Is.Not.EqualTo(((byte)10, (byte)10)));
        Assert.That(_gunner.Dir, Is.Not.EqualTo(ObjDir.NoDir));
    }
}
