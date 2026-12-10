using System.Text.RegularExpressions;

namespace PFWolf.Tests;

/// <summary>
/// game-info missiles-step-each-tic (Blake Stone): the plasma discharge unit's grenade flies a tic
/// at a time and stops on the tile a solid thing holds, as bstone's ProjectileTryMove (it went by
/// actorat, not by how near the thing's middle is). Before, a grenade passing along the edge of a
/// thing's tile, or over it between two frames, flew on by (Goldfire in Aliens of Gold's demo 1,
/// floor 9). Headless on Aliens of Gold floor 1 (MAP02), along row 54 west of the player's start.
/// Needs the Aliens of Gold data files.
/// </summary>
[Category("GameData")]
public class BlakeGrenadeHitsGameTests
{
    [Test]
    public void A_Grenade_Passing_Through_The_Edge_Of_A_Things_Tile_Hits_It()
    {
        // Act: a generator at 35,54; a grenade summoned at 33,54 and turned to fly 17 degrees north
        // of east (the room's open to the north), so it crosses the north edge of the generator's
        // tile, never within 0.375 tile of its middle both ways (what the old check needed)
        var output = Play("wait 5; killall; god; give PlasmaDischargeUnit; tp 38 54 180; wait 2; "
            + "summon ProjectionGenerator 0 35 54; wait 2; echo BEFORE; actors ProjectionGenerator; "
            + "summon PlasmaGrenade 0 33 54; "
            + "lua for _, g in ipairs(game.actors('PlasmaGrenade')) do g.angle = 17 print('GRENADE', g.angle) end; "
            + "wait 30; echo AFTER; actors ProjectionGenerator; quit");

        // Assert: it flew that way, and hit the generator
        var flight = output.FirstOrDefault(line => line.StartsWith("GRENADE"));
        Assert.That(flight, Is.Not.Null, Log(output));
        Assert.That(Regex.Split(flight!, @"\s+")[1], Is.EqualTo("17"), "the grenade's angle: " + Log(output));
        Assert.That(GeneratorHealth(output, "AFTER"), Is.LessThan(GeneratorHealth(output, "BEFORE")), Log(output));
    }

    private static List<string> Play(string commands)
    {
        var workFolder = Path.Combine(Path.GetTempPath(), "pfwolf-grenade-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(workFolder);
        try
        {
            HeadlessGame.PrepareFolder(workFolder, "blake-aog");
            var (exitCode, output) = HeadlessGame.Run(workFolder, "blake", commands,
                TimeSpan.FromMinutes(2), extraArgs: ["--warp", "MAP02", "--skill", "3", "--cheats"]);
            TestContext.Out.WriteLine(Log(output));
            Assert.That(exitCode, Is.Zero, Log(output));
            return output;
        }
        finally
        {
            try { Directory.Delete(workFolder, recursive: true); } catch (IOException) { }
        }
    }

    // The summoned generator's health as `actors ProjectionGenerator` listed it after the marker line
    private static int GeneratorHealth(IEnumerable<string> output, string marker)
    {
        var line = output.SkipWhile(l => l != marker).Skip(1)
            .FirstOrDefault(l => l.StartsWith("ProjectionGenerator at 35,54"));
        Assert.That(line, Is.Not.Null, $"no generator at 35,54 after {marker}");
        return int.Parse(Regex.Match(line!, @"hp (-?\d+)").Groups[1].Value);
    }

    private static string Log(IEnumerable<string> output) => string.Join(Environment.NewLine, output);
}
