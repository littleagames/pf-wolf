using System.Text.RegularExpressions;

namespace PFWolf.Tests;

/// <summary>
/// Blake Stone's Novice skill, as bstone's: TakeDamage quarters what Blake is dealt (gd_baby's
/// points >> 2: skill damage-taken 0.25), and blasts don't hurt him at all (ExplodeRadius: skill
/// blast-damage-taken 0) except the floating bomb's, an attack (A_Explode "attack"), which is then
/// quartered like any hurt. Other skills take it all. Played headless on floor 1 (MAP02) with its
/// enemies killed first; things are summoned next to the player's start (37,54, facing west).
/// Needs the Aliens of Gold and Planet Strike data files.
/// </summary>
[Category("GameData")]
public class BlakeNoviceGameTests
{
    private const int Novice = 1, Expert = 3;

    [TestCase(Novice, 90)]
    [TestCase(Expert, 60)]
    public void A_Hit_Is_Quartered_On_Novice_Only(int skill, int expected)
    {
        // Act: a 40-point hit; `hurt` reads the health out
        var output = Play("blake-aog", "blake", skill, "hurt 40");

        // Assert
        Assert.That(Healths(output), Is.EqualTo(new[] { expected }));
    }

    [Test]
    public void Planet_Strike_Has_The_Same_Novice()
    {
        // Act: Planet Strike takes Aliens of Gold's skills (base-pack blake)
        var output = Play("blake-ps", "planetstrike", Novice, "hurt 40");

        // Assert
        Assert.That(Healths(output), Is.EqualTo(new[] { 90 }));
    }

    // A thing on the tile west of the player, set off by killall; then `hurt 4` (1 on Novice, 4
    // otherwise) reads the health out once its blast has gone off
    [TestCase("BlakeCrate", Novice, 99)]                // blasts don't hurt on Novice
    [TestCase("VolatileTransportFixed", Novice, 99)]
    [TestCase("FloatingBombFixed", Novice, 94)]         // except the bomb's: 20 quartered, then 1
    [TestCase("BlakeCrate", Expert, 76)]                // 20, then 4
    [TestCase("VolatileTransportFixed", Expert, 76)]
    [TestCase("FloatingBombFixed", Expert, 76)]
    public void A_Blast_Next_To_Blake(string thing, int skill, int expected)
    {
        // Act: first the preamble's killall message runs out (as other Blake tests do)
        var output = Play("blake-aog", "blake", skill, $"summon {thing} 0 36 54; wait 2; killall; wait 200; hurt 4");

        // Assert: it went up
        Assert.That(output, Has.Some.EqualTo("Killed 1 enemies"));
        Assert.That(Healths(output), Is.EqualTo(new[] { expected }));
    }

    private static List<string> Play(string release, string game, int skill, string commands)
    {
        var workFolder = Path.Combine(Path.GetTempPath(), "pfwolf-novice-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(workFolder);
        try
        {
            HeadlessGame.PrepareFolder(workFolder, release);
            var (exitCode, output) = HeadlessGame.Run(workFolder, game, "wait 5; killall; " + commands + "; quit",
                TimeSpan.FromMinutes(2), extraArgs: ["--warp", "MAP02", "--skill", skill.ToString(), "--cheats"]);
            foreach (var line in output.Where(line => !line.StartsWith("Movie ")))
                TestContext.Out.WriteLine(line);
            Assert.That(exitCode, Is.Zero, string.Join(Environment.NewLine, output.TakeLast(30)));
            return output;
        }
        finally
        {
            try { Directory.Delete(workFolder, recursive: true); } catch (IOException) { }
        }
    }

    private static List<int> Healths(List<string> output) =>
        [.. output.Where(line => line.StartsWith("Health is "))
            .Select(line => int.Parse(Regex.Match(line, @"^Health is (\d+)").Groups[1].Value))];
}
