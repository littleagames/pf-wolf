using System.Text.RegularExpressions;

namespace PFWolf.Tests;

/// <summary>
/// Planet Strike's enemies where they differ from Aliens of Gold's, as bstone's: the mutant human
/// ("dog boy") fires electro bolts, not spit (T_Shoot: is_ps() ? electroshotobj : scanshotobj); the
/// cyborg warrior, reptilian warrior and bio-mech guardian leave a charge pack (KillActor's
/// PlaceItemNearTile(bo_clip2) when is_ps()); and an armed fission detonator's blast deals
/// PLASMA_DETONATOR_DAMAGE 500. Headless on Planet Strike floor 1 (MAP02), in the corridor west of
/// the secret wall (row 58, x 4-9), Blake in god mode at 9,58 facing west. Needs the Planet Strike
/// data files.
/// </summary>
[Category("GameData")]
public class PlanetStrikeEnemiesGameTests
{
    [Test]
    public void The_Dog_Boy_Fires_Electro_Bolts()
    {
        // Act: the mutant human at 6,58, pinned, put straight into its attack
        var output = Play("summon MutantHuman2 0 6 58; wait 2; "
            + "lua for _, a in ipairs(game.actors('MutantHuman2')) do a.speed = 0 a:jump('Attack') end; "
            + "lua game.ontick(function(t) local e = 0 local s = 0 "
            + "for _ in ipairs(game.actors('ElectroShot')) do e = e + 1 end "
            + "for _ in ipairs(game.actors('ScanSpit')) do s = s + 1 end print('SHOTS', e, s) end); "
            + "wait 60; quit");

        var shots = output.Where(line => line.StartsWith("SHOTS"))
            .Select(line => Regex.Split(line, @"\s+")).Select(parts => (Electro: int.Parse(parts[1]), Spit: int.Parse(parts[2]))).ToList();
        Assert.That(shots, Is.Not.Empty, Log(output));
        Assert.That(shots.Any(count => count.Electro > 0), "it fired an electro bolt: " + Log(output));
        Assert.That(shots.All(count => count.Spit == 0), "and no spit: " + Log(output));
    }

    [TestCase("CyborgWarrior")]
    [TestCase("ReptilianWarrior")]
    [TestCase("BioMechGuardian")]
    public void A_Boss_Leaves_A_Charge_Pack(string boss)
    {
        // Act: the boss at 6,58, pinned; Blake holds the dual neutron disruptor's fire on it
        var output = Play($"summon {boss} 0 6 58; wait 2; "
            + $"lua for _, a in ipairs(game.actors('{boss}')) do a.speed = 0 end; "
            + Packs + "give DualNeutronDisruptor; wait 2; press attack 900; wait 1000; "
            + $"actors {boss}; " + Packs + "quit");

        var packs = output.Where(line => line.StartsWith("PACKS")).Select(line => int.Parse(Regex.Split(line, @"\s+")[1])).ToList();
        Assert.That(packs, Has.Count.EqualTo(2), Log(output));
        Assert.That(output.Any(line => line.StartsWith(boss + " at") && line.Contains("Death")), "it was killed: " + Log(output));
        Assert.That(packs[1], Is.EqualTo(packs[0] + 1), "it left a charge pack: " + Log(output));
    }

    // Prints how many charge packs lie on the floor
    private const string Packs = "lua local n = 0 for _ in ipairs(game.actors('ChargePack')) do n = n + 1 end print('PACKS', n); ";

    [Test]
    public void A_Fission_Detonator_Blast_Kills_A_Swat_Guard()
    {
        // Act: an armed detonator at 7,58 beside a pinned SWAT guard at 6,58 (78 health on the
        // first skill: a 20 blast, doubled while it's unaware, couldn't kill it); it goes off after
        // its four seconds
        var output = Play("summon SwatGuard 0 6 58; summon PlasmaDetonatorArmed 0 7 58; wait 2; "
            + "lua for _, a in ipairs(game.actors('SwatGuard')) do a.speed = 0 end; "
            + "wait 400; actors SwatGuard; quit");

        var guard = output.FirstOrDefault(line => line.StartsWith("SwatGuard at 6,58"));
        Assert.That(guard, Is.Not.Null, Log(output));
        Assert.That(guard, Does.Contain("Death"), "the blast killed it: " + Log(output));
    }

    private static List<string> Play(string commands)
    {
        var workFolder = Path.Combine(Path.GetTempPath(), "pfwolf-psenemies-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(workFolder);
        try
        {
            HeadlessGame.PrepareFolder(workFolder, "planetstrike");
            var (exitCode, output) = HeadlessGame.Run(workFolder, "planetstrike", "wait 5; god; tp 9 58 180; wait 2; " + commands,
                TimeSpan.FromMinutes(2), extraArgs: ["--warp", "MAP02", "--skill", "1", "--cheats"]);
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
