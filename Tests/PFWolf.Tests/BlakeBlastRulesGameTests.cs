using System.Text.RegularExpressions;
using PFWolf.Assets;

namespace PFWolf.Tests;

/// <summary>game-info blast-player-damage and blasts-through-moving-doors: off unless set</summary>
public class BlastRulesSettingTests
{
    [Test]
    public void They_Are_Off_By_Default_And_Read_From_Game_Info()
    {
        Assert.That(new GameInfoAsset().Blasts.PlayerDamage, Is.Zero);
        Assert.That(new GameInfoAsset().Blasts.ThroughMovingDoors, Is.False);
        var info = PFWolf.Loaders.YamlDataEntryLoader.Deserialize<GameInfoAsset>("blast-player-damage: 20\nblasts-through-moving-doors: true\n");
        Assert.That(info.Blasts.PlayerDamage, Is.EqualTo(20));
        Assert.That(info.Blasts.ThroughMovingDoors, Is.True);
    }
}

/// <summary>
/// Blake Stone's blasts, as bstone's ExplodeFill: Blake takes 20 from any blast, whatever it does
/// to everything else (game-info blast-player-damage, EXPLODE_DAMAGE); floating bombs and
/// transports take 500 from one (`blast.damage`), so blasts set them off in a chain; and a blast
/// spreads through a door that's only partly open (game-info blasts-through-moving-doors: any
/// door that isn't shut). Headless on Aliens of Gold floor 1 (MAP02). Needs the Aliens of Gold data.
/// </summary>
[Category("GameData")]
public class BlakeBlastRulesGameTests
{
    [Test]
    public void A_Generators_Blast_Hurts_Blake_Exactly_20()
    {
        // Act: on Expert (no blast share cut), a generator west of the player's start (37,54) set
        // off by killall; its 35-50 blast goes off 28 tics on, then `hurt 4` reads the health out
        // before its wreck can win the level
        var output = Play("wait 5; killall; summon ProjectionGenerator 0 36 54; wait 2; killall; wait 40; hurt 4; quit", skill: 3);

        // Assert: 100 - 20 - 4
        Assert.That(Healths(output), Is.EqualTo(new[] { 76 }), Log(output));
    }

    [Test]
    public void A_Crates_Blast_Sets_Off_A_Floating_Bomb_Beside_It()
    {
        // Act: a crate at 35,54 blown up (its 20 would only be 40 to the unaware bomb at 34,54)
        var output = Play("wait 5; killall; god; tp 38 54 180; wait 2; "
            + "summon FloatingBombFixed 0 34 54; summon BlakeCrate 0 35 54; wait 2; echo BEFORE; actors FloatingBomb; "
            + "lua for _, c in ipairs(game.actors('BlakeCrate')) do if c.tilex == 35 then c:jump('Death') end end; "
            + "wait 120; echo AFTER; actors FloatingBomb; quit");

        // Assert: the bomb was whole, and the crate's blast set it off
        Assert.That(BombState(output, "BEFORE"), Is.Not.EqualTo("Death"), Log(output));
        Assert.That(BombState(output, "AFTER"), Is.EqualTo("Death"), Log(output));
    }

    [TestCase(true, "Death")]       // the door opening: the blast goes through it
    [TestCase(false, "Spawn")]      // the door shut: it doesn't
    public void A_Blast_Reaches_Past_A_Door_That_Is_Partly_Open(bool openIt, string crateState)
    {
        // Act: the door at 50,22 (a north-south passage) used from 50,23 (or not), the player
        // stepped back to 50,25, then a grenade goes off at 50,23 a few tics later, while the door
        // is still opening (a door takes 64 tics to open); a crate (1 hp) waits at 50,21
        var output = Play("wait 5; killall; god; tp 50 23 90; wait 2; summon BlakeCrate 0 50 21; wait 2; "
            + (openIt ? "use; " : "") + "tp 50 25 90; summon PlasmaGrenade 0 50 23; "
            + "lua for _, g in ipairs(game.actors('PlasmaGrenade')) do g:jump('Death') end; "
            + "wait 10; echo AFTER; actors BlakeCrate; quit");

        // Assert
        var crate = output.SkipWhile(line => line != "AFTER").FirstOrDefault(line => line.StartsWith("BlakeCrate at 50,21"));
        Assert.That(crate, Is.Not.Null, Log(output));
        Assert.That(Regex.Match(crate!, @"state (\w+)").Groups[1].Value, Is.EqualTo(crateState), Log(output));
    }

    private static List<string> Play(string commands, int skill = 3)
    {
        var workFolder = Path.Combine(Path.GetTempPath(), "pfwolf-blastrules-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(workFolder);
        try
        {
            HeadlessGame.PrepareFolder(workFolder, "blake");
            var (exitCode, output) = HeadlessGame.Run(workFolder, "blake", commands,
                TimeSpan.FromMinutes(2), extraArgs: ["--warp", "MAP02", "--skill", skill.ToString(), "--cheats"]);
            TestContext.Out.WriteLine(Log(output));
            Assert.That(exitCode, Is.Zero, Log(output));
            return output;
        }
        finally
        {
            try { Directory.Delete(workFolder, recursive: true); } catch (IOException) { }
        }
    }

    // The summoned bomb's state as `actors FloatingBomb` listed it after the marker line
    private static string BombState(IEnumerable<string> output, string marker)
    {
        var line = output.SkipWhile(l => l != marker).Skip(1).FirstOrDefault(l => l.StartsWith("FloatingBombFixed at 34,54"));
        Assert.That(line, Is.Not.Null, $"no bomb at 34,54 after {marker}");
        return Regex.Match(line!, @"state (\w+)").Groups[1].Value;
    }

    private static List<int> Healths(List<string> output) =>
        [.. output.Where(line => line.StartsWith("Health is "))
            .Select(line => int.Parse(Regex.Match(line, @"^Health is (\d+)").Groups[1].Value))];

    private static string Log(IEnumerable<string> output) => string.Join(Environment.NewLine, output);
}
