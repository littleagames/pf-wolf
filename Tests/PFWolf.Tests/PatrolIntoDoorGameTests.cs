using System.Globalization;
using PFWolf.Editor.Editing;
using PFWolf.Loaders;

namespace PFWolf.Tests;

/// <summary>
/// A Wolf3D patroller placed right beside a door, facing it. Wolf3D's SpawnPatrol steps onto the
/// tile ahead without looking, which put it in the shut door: walking on, it took the door's entry
/// out of ActorAt[] with it, and everyone could walk through the door from then on. Needs Wolf3D's
/// data files, as DemoRegressionTests does.
/// </summary>
[Category("GameData")]
public class PatrolIntoDoorGameTests
{
    private static readonly TimeSpan Timeout = TimeSpan.FromMinutes(3);

    private const ushort Wall = 1, North = 108, South = 109, PlayerFacingNorth = 19;
    private const ushort Door = 91, SilverDoor = 95;

    // The door is at 30,32, between a room north of it (y 25-31) and one south (y 33-40)
    private const int DoorX = 30, DoorY = 32;

    private string _workFolder = "";

    [SetUp]
    public void SetUp()
    {
        _workFolder = Path.Combine(Path.GetTempPath(), "pfwolf-patroldoor-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_workFolder);
        HeadlessGame.PrepareFolder(_workFolder, "wolf3d");
    }

    [TearDown]
    public void TearDown()
    {
        try
        {
            Directory.Delete(_workFolder, recursive: true);
        }
        catch (IOException)
        {
            // The game may still be letting go of a file; it's only a temp folder
        }
    }

    // South of the door is scanned after the thing as the map loads, north of it before
    [TestCase(Door, 115, DoorY - 1, TestName = "A_Guard_Patrolling_South_Into_A_Door")]
    [TestCase(Door, 113, DoorY + 1, TestName = "A_Guard_Patrolling_North_Into_A_Door")]
    [TestCase(SilverDoor, 115, DoorY - 1, TestName = "A_Guard_Patrolling_South_Into_A_Silver_Door")]
    public void Opens_It_And_Leaves_It_Solid(int door, int guard, int guardY)
    {
        // Act: time enough for it to go through and the door to shut again behind it
        var (guardAt, doorState, playerY) = Play((ushort)door, (ushort)guard, guardY, "Guard");

        // Assert
        Assert.That(Math.Sign(guardAt - DoorY), Is.EqualTo(Math.Sign(DoorY - guardY)), "it went through to the other side");
        Assert.That(doorState, Is.EqualTo("Closed"));
        Assert.That(playerY, Is.GreaterThan(DoorY + 1), "the shut door stops the player");
    }

    [Test]
    public void A_Dog_Which_Opens_No_Doors_Stays_On_Its_Side_And_The_Door_Solid()
    {
        // Act
        var (dogAt, doorState, playerY) = Play(Door, 141,DoorY - 1, "Dog");

        // Assert
        Assert.That(dogAt, Is.LessThan(DoorY));
        Assert.That(doorState, Is.EqualTo("Closed"));
        Assert.That(playerY, Is.GreaterThan(DoorY + 1), "the shut door stops the player");
    }

    // Plays the level with the patroller in line with the door: the row it ends up on, the door's
    // state, and how far north a player walking into the door from the south gets
    private (int PatrollerY, string Door, double PlayerY) Play(ushort door, ushort patroller, int patrollerY, string className)
    {
        var mod = Path.Combine(_workFolder, "patrol");
        Directory.CreateDirectory(Path.Combine(mod, "maps"));
        var map = MapFiles.NewMap("Patrol", wall: Wall, floor: Wall, width: 64, height: 64);
        for (int x = 26; x <= 34; x++)
        {
            for (int y = 25; y < DoorY; y++)
                map.MapData[0][y * 64 + x] = North;
            for (int y = DoorY + 1; y <= 40; y++)
                map.MapData[0][y * 64 + x] = South;
        }
        map.MapData[0][DoorY * 64 + DoorX] = door;
        map.MapData[1][patrollerY * 64 + DoorX] = patroller;
        map.MapData[1][38 * 64 + 27] = PlayerFacingNorth;
        File.WriteAllBytes(Path.Combine(mod, "maps", "MAP01.wad"), EcWolfMapLoader.Save(map, "MAP01"));
        File.WriteAllText(Path.Combine(mod, "modinfo.yaml"), "name: Patrol\nversion: \"1\"\ngame-packs: [wolf3d]\n");

        var (exitCode, output) = HeadlessGame.Run(_workFolder, "wolf3d",
            $"wait 1; notarget; wait 1200; actors {className}; doors; tp {DoorX} {DoorY + 2} 90; wait 2; "
            + "lua for i = 1, 20 do game.players()[1]:move(0, -0.2) end; wait 2; lua print('ME ' .. game.players()[1].y); quit",
            Timeout, ["--warp", "MAP01", "--cheats"], mod);

        var log = string.Join(Environment.NewLine, output.TakeLast(30));
        TestContext.Out.WriteLine(log);
        Assert.That(exitCode, Is.Zero, log);
        Assert.That(output, Has.None.Contains("Exception"), log);

        var at = output.Single(line => line.StartsWith($"{className} at ")).Split(' ')[2].Split(',')[1];
        var state = output.Single(line => line.StartsWith("door 0 at ")).Split(": ")[1].Split(' ')[0];
        var me = output.Single(line => line.StartsWith("ME "))[3..];
        return (int.Parse(at, CultureInfo.InvariantCulture), state, double.Parse(me, CultureInfo.InvariantCulture));
    }
}
