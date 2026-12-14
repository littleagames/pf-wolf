using System.Globalization;
using System.Text.RegularExpressions;

namespace PFWolf.Tests;

/// <summary>
/// Blake Stone's hanging turrets, as bstone's: grenades fly under them (they're NOTSOLID, as
/// bstone's were never in actorat) and blasts don't hurt them (`blast.immune`: bstone's
/// ExplodeRadius skipped hang_terrotobj). Headless on Planet Strike floor 1 (MAP02), in the
/// corridor west of the secret wall (row 58, x 4-9). Needs the Planet Strike data files.
/// </summary>
[Category("GameData")]
public class BlakeTurretGameTests
{
    [Test]
    public void A_Grenade_Flies_Under_A_Turret_And_Its_Blast_Leaves_It_Be()
    {
        // Act: with the plasma discharge unit in hand, a turret at 6,58 and a grenade summoned at
        // 4,58 (summoned missiles fly east), its place logged each tic
        var output = Play("wait 5; god; give PlasmaDischargeUnit; tp 9 58 180; wait 2; summon HangingTurretFixed 0 6 58; wait 2; "
            + "echo BEFORE; actors HangingTurret; "
            + "lua game.ontick(function(t) for _, g in ipairs(game.actors('PlasmaGrenade')) do "
            + "print('GRENADE', g.x, g.state) end end); "
            + "summon PlasmaGrenade 0 4 58; wait 120; echo AFTER; actors HangingTurret; quit");

        // Assert: it went on past the turret's tile, and the turret wasn't hurt
        var flight = output.Where(line => line.StartsWith("GRENADE"))
            .Select(line => double.Parse(Regex.Split(line, @"\s+")[1], CultureInfo.InvariantCulture)).ToList();
        Assert.That(flight, Is.Not.Empty, Log(output));
        Assert.That(flight.Max(), Is.GreaterThan(7.0), "flew past 6,58: " + Log(output));
        Assert.That(TurretHealth(output, "AFTER"), Is.EqualTo(TurretHealth(output, "BEFORE")), Log(output));
    }

    [Test]
    public void A_Blast_Beside_A_Turret_Leaves_It_Be()
    {
        // Act: with the plasma discharge unit in hand (better than the turret's monster.minweapon,
        // so that alone doesn't keep it from harm), a grenade made to go off at 5,58, beside the
        // turret at 6,58; a charge unit at 4,58 shows the blast went off (it blows up: blast.becomes)
        var output = Play("wait 5; god; give PlasmaDischargeUnit; tp 9 58 180; wait 2; "
            + "summon HangingTurretFixed 0 6 58; summon ChargeUnit 0 4 58; wait 2; "
            + "echo BEFORE; actors HangingTurret; summon PlasmaGrenade 0 5 58; "
            + "lua for _, g in ipairs(game.actors('PlasmaGrenade')) do g:jump('Death') end; "
            + "wait 140; echo AFTER; actors HangingTurret; actors ChargeUnit; quit");

        // Assert: the charge unit went up; the turret's health is what it was
        Assert.That(output.SkipWhile(line => line != "AFTER").Any(line => line.StartsWith("ChargeUnit at 4,58")), Is.False,
            "the blast went off: " + Log(output));
        Assert.That(TurretHealth(output, "AFTER"), Is.EqualTo(TurretHealth(output, "BEFORE")), Log(output));
    }

    private static List<string> Play(string commands)
    {
        var workFolder = Path.Combine(Path.GetTempPath(), "pfwolf-turret-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(workFolder);
        try
        {
            HeadlessGame.PrepareFolder(workFolder, "planetstrike");
            var (exitCode, output) = HeadlessGame.Run(workFolder, "planetstrike", commands,
                TimeSpan.FromMinutes(2), extraArgs: ["--warp", "MAP02", "--cheats"]);
            TestContext.Out.WriteLine(Log(output));
            Assert.That(exitCode, Is.Zero, Log(output));
            return output;
        }
        finally
        {
            try { Directory.Delete(workFolder, recursive: true); } catch (IOException) { }
        }
    }

    // The summoned turret's health as `actors HangingTurret` listed it after the marker line
    private static int TurretHealth(IEnumerable<string> output, string marker)
    {
        var line = output.SkipWhile(l => l != marker).Skip(1)
            .FirstOrDefault(l => l.StartsWith("HangingTurretFixed at 6,58"));
        Assert.That(line, Is.Not.Null, $"no turret at 6,58 after {marker}");
        return int.Parse(Regex.Match(line!, @"hp (-?\d+)").Groups[1].Value);
    }

    private static string Log(IEnumerable<string> output) => string.Join(Environment.NewLine, output);
}
