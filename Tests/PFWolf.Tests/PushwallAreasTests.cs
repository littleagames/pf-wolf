using System.Reflection;
using PFWolf.Assets;
using PFWolf.Constants;
using PFWolf.Entities.Actors;

namespace PFWolf.Tests;

/// <summary>
/// A pushwall starting to move joins the areas either side of it (game-info pushwall-joins-areas,
/// bstone's PushWall → TransformAreas), so the room behind a secret wall is by the player at once
/// </summary>
public class PushwallAreasTests
{
    private const int AreaTile = 108;
    private const int WallId = 12;
    private const int NumAreas = 45;

    private MapManager _map = null!;
    private GameSession _session = null!;
    private int _connects;

    [SetUp]
    public void MakeLevel()
    {
        _session = new GameSession();
        _map = new MapManager(new Lazy<AssetManager>(() => throw new InvalidOperationException("no assets in this test")), null!, _session, null)
        {
            MapWidth = MapConstants.ClassicMapSize, MapHeight = MapConstants.ClassicMapSize,
            TileMap = new ushort[MapConstants.ClassicMapSize, MapConstants.ClassicMapSize],
            ActorAt = new Actor?[MapConstants.ClassicMapSize, MapConstants.ClassicMapSize],
            LevelWallStories = 1,
        };
        typeof(MapManager).GetField("mapsegs", BindingFlags.NonPublic | BindingFlags.Instance)!
            .SetValue(_map, Enumerable.Range(0, MapManager.LevelPlanes).Select(_ => new ushort[MapConstants.ClassicMapArea]).ToArray());
        typeof(MapManager).GetField("_floors", BindingFlags.NonPublic | BindingFlags.Instance)!
            .SetValue(_map, new FloorCodes(AreaTile, NumAreas, 106, -1, 162));
        typeof(MapManager).GetField("_levelMapData", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(_map, new MapObjectTranslationAsset
        {
            Walls = { [WallId] = new MapTextureTranslation { North = "PLAIN" } },
        });

        // area 0 west of the wall at 10,10 (Planet Strike M1F1's elevator floor), area 7 east of it
        for (int y = 0; y < MapConstants.ClassicMapSize; y++)
            for (int x = 0; x < MapConstants.ClassicMapSize; x++)
                _map.SetMapSpot(x, y, 0, (ushort)(AreaTile + (x < 10 ? 0 : 7)));
        _map.SetMapSpot(10, 10, 0, WallId);
        _map.TileMap[10, 10] = WallId;
        _map.ActorAt[10, 10] = new Wall(WallId);

        _session.PlayerState.Pawn = new PlayerPawn
        {
            State = _session.PlayerState, X = (9 << MapConstants.TileShift) + 0x8000, Y = (10 << MapConstants.TileShift) + 0x8000, AreaNumber = 0,
        };
        _session.Areas.Reset(NumAreas);
        _session.Areas.InitAreas([0], NumAreas);
        _connects = 0;
    }

    private PushWalls Walls(bool joins) => new(_map, null!, _session, () => 2)
    {
        JoinsAreas = () => joins,
        AreaNumberAt = (x, y) => _map.TileMap[x, y] != 0 ? -1 : _map.FloorCode(x, y) - AreaTile,
        ConnectAreas = () =>
        {
            _connects++;
            _session.Areas.ConnectAreas([_session.Player.AreaNumber], NumAreas);
        },
    };

    [Test]
    public void Pushing_A_Wall_Joins_The_Room_Behind_It_At_Once()
    {
        // Arrange
        var pushWalls = Walls(joins: true);

        // Act
        bool pushed = pushWalls.PushWall(10, 10, ControlDir.East);

        // Assert: area 7 is by the player while they still stand in area 0, joined for good
        Assert.That(pushed, Is.True);
        Assert.That(_session.Areas.AreaByPlayer[7], Is.EqualTo(1));
        Assert.That(_session.Areas.AreaConnect[0, 7], Is.EqualTo(1));
        Assert.That(_session.Areas.AreaConnect[7, 0], Is.EqualTo(1));
        Assert.That(_connects, Is.EqualTo(1));
    }

    [Test]
    public void Without_Game_Info_The_Room_Behind_Stays_Apart()
    {
        // Arrange
        var pushWalls = Walls(joins: false);

        // Act
        pushWalls.PushWall(10, 10, ControlDir.East);

        // Assert: Wolf3D's way, which its demos play back by
        Assert.That(_session.Areas.AreaByPlayer[7], Is.Zero);
        Assert.That(_session.Areas.AreaConnect[0, 7], Is.Zero);
        Assert.That(_connects, Is.Zero);
    }

    [Test]
    public void A_Refused_Push_Joins_Nothing()
    {
        // Arrange: something stands in the tile the wall would slide into
        var pushWalls = Walls(joins: true);
        _map.TileMap[11, 10] = WallId;
        _map.ActorAt[11, 10] = new Wall(WallId);

        // Act
        bool pushed = pushWalls.PushWall(10, 10, ControlDir.East);

        // Assert
        Assert.That(pushed, Is.False);
        Assert.That(_session.Areas.AreaByPlayer[7], Is.Zero);
        Assert.That(_connects, Is.Zero);
    }

    [Test]
    public void Game_Info_Reads_Pushwall_Joins_Areas()
    {
        Assert.That(new GameInfoAsset().Pushwalls.JoinsAreas, Is.False);
        Assert.That(PFWolf.Loaders.YamlDataEntryLoader.Deserialize<GameInfoAsset>("pushwall-joins-areas: true\n").Pushwalls.JoinsAreas, Is.True);
    }
}
