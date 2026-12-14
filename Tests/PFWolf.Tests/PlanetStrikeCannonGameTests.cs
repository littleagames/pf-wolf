using System.Text.RegularExpressions;

namespace PFWolf.Tests;

/// <summary>
/// Planet Strike's anti-plasma cannon, as bstone's bfg_shotobj: an arc barrier it hits flickers
/// out for good (`struckby`: DamageActor's arc_barrierobj case, T_BarrierShutdown); a door it flies
/// into is blown open for good (`missile.blastdoor`: TryBlastDoor); and its second blast hurts
/// Blake (ExplodeRadius(BFG_DAMAGE, true): blast-player-damage's 20). Headless on Planet Strike
/// floor 1 (MAP02). Needs the Planet Strike data files.
/// </summary>
[Category("GameData")]
public class PlanetStrikeCannonGameTests
{
    [Test]
    public void A_Shot_Blows_A_Door_Open_For_Good()
    {
        // Act: Blake at 40,55 facing south down the corridor, door 8 (40,58) shut three tiles off; one shot
        var output = Play("tp 40 55 270; wait 2; give AntiPlasmaCannon; wait 2; press attack 1; wait 70; "
            + "echo AFTER; doors; quit", skill: 1);

        // Assert: blown open (Jammed), the door at the far end (46,58) as it was
        var after = output.SkipWhile(line => line != "AFTER").ToList();
        Assert.That(after, Has.Some.StartsWith("door 8 at 40,58: Open  blown open"), Log(output));
        Assert.That(after, Has.Some.EqualTo("door 9 at 46,58: Closed"), Log(output));
    }

    [Test]
    public void Its_Second_Blast_Hurts_Blake()
    {
        // Act: no god mode, Expert; the shot into door 8 (40,58) two tiles off, its blasts
        // reaching back to him at 40,56 (the first 0 to Blake, the second blast-player-damage's 20)
        var output = Play("tp 40 56 270; wait 2; give AntiPlasmaCannon; wait 2; press attack 1; wait 70; hurt 4; quit",
            skill: 3, god: false);

        Assert.That(output, Has.Some.StartsWith("Health is 76"), Log(output));
    }

    [Test]
    public void A_Shot_Knocks_Out_An_Arc_Barrier_For_Good()
    {
        // Act: an arc barrier at 6,58, west of Blake (god) at 9,58; one shot of the cannon, then
        // long enough for its 15 flickers (at most about 16 + 8 x 20 + 7 x 8 tics)
        var output = Play("summon ArcBarrier 0 6 58; wait 2; actors ArcBarrier; "
            + "give AntiPlasmaCannon; wait 2; press attack 1; wait 30; actors ArcBarrier; wait 300; "
            + "echo AFTER; actors ArcBarrier; actors ArcBarrierDead; quit", skill: 1);

        // Assert: struck by the shot, then gone, a dead one left in its place
        Assert.That(output.Any(line => line.StartsWith("ArcBarrier at 6,58") && line.Contains("Struck")), "it flickers: " + Log(output));
        var after = output.SkipWhile(line => line != "AFTER").ToList();
        Assert.That(after.Any(line => line.StartsWith("ArcBarrier at")), Is.False, "the barrier's gone: " + Log(output));
        Assert.That(after.Any(line => line.StartsWith("ArcBarrierDead at 6,58")), "a dead one left: " + Log(output));
    }

    private static List<string> Play(string commands, int skill, bool god = true)
    {
        var workFolder = Path.Combine(Path.GetTempPath(), "pfwolf-pscannon-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(workFolder);
        try
        {
            HeadlessGame.PrepareFolder(workFolder, "planetstrike");
            var (exitCode, output) = HeadlessGame.Run(workFolder, "planetstrike", (god ? "wait 5; god; " : "wait 5; killall; ") + "tp 9 58 180; wait 2; " + commands,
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

    private static string Log(IEnumerable<string> output) => string.Join(Environment.NewLine, output);
}
