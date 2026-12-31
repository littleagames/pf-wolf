using System.Globalization;
using PFWolf.Editor.Editing;
using PFWolf.Loaders;

namespace PFWolf.Tests;

/// <summary>
/// The chases id gave only to enemies that open no doors (T_DogChase, T_Strafe) or drift through
/// them (T_Ghosts), on an enemy that does open them. They didn't wait for the door: the step grew
/// and grew, until a dog's chase passed for being beside the player, wherever they were, and the
/// others never came out of it. Needs Wolf3D's data files, as DemoRegressionTests does.
/// </summary>
[Category("GameData")]
public class ChaseThroughDoorGameTests
{
    private static readonly TimeSpan Timeout = TimeSpan.FromMinutes(1);

    private const ushort Wall = 1, Floor = 108, PlayerFacingNorth = 19, Door = 91, Hunter = 900;

    // The door is at 30,32, between a corridor a tile wide north of it (y 25-31) and a room south (y 33-40),
    // all one area, so that it's awake on the far side of the shut door
    private const int DoorX = 30, DoorY = 32;

    private string _workFolder = "";

    [SetUp]
    public void SetUp()
    {
        _workFolder = Path.Combine(Path.GetTempPath(), "pfwolf-chasedoor-" + Guid.NewGuid().ToString("N"));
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

    [TestCase("T_DogChase")]
    [TestCase("T_Strafe")]
    [TestCase("T_Ghosts")]
    public void Waits_For_The_Door_And_Goes_Through(string think)
    {
        // Arrange
        var mod = Path.Combine(_workFolder, "chase");
        foreach (var folder in new[] { "maps", "mapdefs", "actordefs", "scripts" })
            Directory.CreateDirectory(Path.Combine(mod, folder));
        var map = MapFiles.NewMap("Chase", wall: Wall, floor: Wall, width: 64, height: 64);
        for (int y = 25; y < DoorY; y++)
            map.MapData[0][y * 64 + DoorX] = Floor;
        for (int y = DoorY + 1; y <= 40; y++)
            for (int x = 26; x <= 34; x++)
                map.MapData[0][y * 64 + x] = Floor;
        map.MapData[0][DoorY * 64 + DoorX] = Door;
        map.MapData[1][(DoorY - 2) * 64 + DoorX] = Hunter;
        map.MapData[1][39 * 64 + DoorX] = PlayerFacingNorth;
        File.WriteAllBytes(Path.Combine(mod, "maps", "MAP01.wad"), EcWolfMapLoader.Save(map, "MAP01"));
        File.WriteAllText(Path.Combine(mod, "modinfo.yaml"), "name: Chase\nversion: \"1\"\ngame-packs: [wolf3d]\n");
        File.WriteAllText(Path.Combine(mod, "mapdefs", "chase.yaml"), $"things:\n  {Hunter}: {{ class: Hunter, angles: 270 }}\n");
        File.WriteAllText(Path.Combine(mod, "actordefs", "hunter.yaml"), $$"""
            Hunter:
              parent: Guard
              states:
                Chase: [{ sprite: GARD, frames: [A], tics-per-frame: 10, think: {{think}}, next-state: Chase }]
                Attack: [{ sprite: GARD, frames: [A], tics-per-frame: 10, next-state: Chase }]
            """);
        // How near the player (in tiles, the farther way) it was at the farthest of its attacks
        File.WriteAllText(Path.Combine(mod, "scripts", "watch.lua"), """
            farthest = 0
            furthestsouth = 0
            game.ontick(function()
              local me, it = game.players()[1], game.actors("Hunter")[1]
              if not it then return end
              furthestsouth = math.max(furthestsouth, it.y)
              if it.state == "Attack" then
                farthest = math.max(farthest, math.abs(it.x - me.x), math.abs(it.y - me.y))
              end
            end)
            """);

        // Act
        var (exitCode, output) = HeadlessGame.Run(_workFolder, "wolf3d",
            "wait 1; lua game.actors('Hunter')[1]:jump('Chase'); wait 1100; "
            + "lua print('SOUTH ' .. furthestsouth); lua print('ATTACK ' .. farthest); quit",
            Timeout, ["--warp", "MAP01", "--cheats"], mod);

        // Assert
        var log = string.Join(Environment.NewLine, output.TakeLast(30));
        TestContext.Out.WriteLine(log);
        Assert.That(exitCode, Is.Zero, log);
        Assert.That(output, Has.None.Contains("Exception"), log);
        double Printed(string what) => double.Parse(output.Single(line => line.StartsWith(what + " ")).Split(' ')[1], CultureInfo.InvariantCulture);
        Assert.That(Printed("SOUTH"), Is.GreaterThan(DoorY + 1), "it went through the door");
        if (think == "T_DogChase")
            Assert.That(Printed("ATTACK"), Is.InRange(0.5, 1.5), "it only attacks beside the player");
    }
}
