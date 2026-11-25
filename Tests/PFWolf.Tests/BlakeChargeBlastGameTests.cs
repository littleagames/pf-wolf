using System.Text.RegularExpressions;

namespace PFWolf.Tests;

/// <summary>
/// Planet Strike's charge pickups blow up in a blast (bstone's ExplodeStatics, `blast.becomes`):
/// an explosion on a charge pickup's tile or next to it turns it into a ChargeExplosion, whose own
/// blast sets off the next one along; one two tiles from every blast is left. Aliens of Gold's are
/// left be (bstone does it for Planet Strike only). Needs the Planet Strike and Aliens of Gold data.
/// </summary>
[Category("GameData")]
public class BlakeChargeBlastGameTests
{
    [Test]
    public void Planet_Strike_Charge_Pickups_Next_To_A_Blast_Go_Up_In_A_Chain()
    {
        // Arrange: on floor 1 (MAP02), pickups at 7,58, 6,58 and 4,58 in the corridor west of the
        // secret wall, and a blast at 8,58
        const string commands = "wait 5; god; tp 9 58 0; wait 2; "
            + "summon ChargeUnit 0 7 58; summon ChargePack 0 6 58; summon ChargeUnit 0 4 58; wait 2; "
            + "echo BEFORE; actors Charge; summon ChargeExplosion 0 8 58; wait 140; echo AFTER; actors Charge; quit";

        // Act
        var (exitCode, output) = Play("blake-ps", "planetstrike", commands);

        // Assert: after, only the one at 4,58 (two tiles from 6,58's blast) is left
        static bool Row58(int x, int y) => y == 58 && x <= 8;
        Assert.That(exitCode, Is.Zero, Log(output));
        Assert.That(Pickups(output, "BEFORE", Row58), Is.EquivalentTo(new[] { "ChargeUnit 7,58", "ChargePack 6,58", "ChargeUnit 4,58" }), Log(output));
        Assert.That(Pickups(output, "AFTER", Row58), Is.EquivalentTo(new[] { "ChargeUnit 4,58" }), Log(output));
    }

    [Test]
    public void Aliens_Of_Gold_Charge_Pickups_Are_Not_Blown_Up()
    {
        // Arrange: on floor 1 (MAP02), a crate at 11,60 blown up beside the charge units at 10-12,59
        const string commands = "wait 5; god; tp 11 61 90; wait 2; summon BlakeCrate 0 11 60; wait 2; "
            + "echo BEFORE; actors Charge; killall; wait 140; actors BlakeCrate; echo AFTER; actors Charge; quit";

        // Act
        var (exitCode, output) = Play("blake-aog", "blake", commands);

        // Assert: the crate went, the pickups beside it didn't
        static bool Near(int x, int y) => Math.Abs(x - 11) <= 1 && Math.Abs(y - 60) <= 1;
        Assert.That(exitCode, Is.Zero, Log(output));
        Assert.That(output.Any(line => line.StartsWith("BlakeCrate at 11,60 ")), Is.False, Log(output));
        Assert.That(Pickups(output, "BEFORE", Near), Has.Count.EqualTo(3), Log(output));
        Assert.That(Pickups(output, "AFTER", Near), Is.EquivalentTo(Pickups(output, "BEFORE", Near)), Log(output));
    }

    private static (int ExitCode, List<string> Output) Play(string release, string game, string commands)
    {
        var workFolder = Path.Combine(Path.GetTempPath(), "pfwolf-chargeblast-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(workFolder);
        try
        {
            HeadlessGame.PrepareFolder(workFolder, release);
            var (exitCode, output) = HeadlessGame.Run(workFolder, game, commands,
                TimeSpan.FromMinutes(2), extraArgs: ["--warp", "MAP02", "--cheats"]);
            TestContext.Out.WriteLine(Log(output));
            return (exitCode, output);
        }
        finally
        {
            try { Directory.Delete(workFolder, recursive: true); } catch (IOException) { }
        }
    }

    // The charge pickups in a part of the map that `actors Charge` listed after the marker line
    // (up to the next marker)
    private static List<string> Pickups(IEnumerable<string> output, string marker, Func<int, int, bool> where) =>
        output.SkipWhile(line => line != marker).Skip(1).TakeWhile(line => line is not ("BEFORE" or "AFTER"))
            .Select(line => Regex.Match(line, @"^(Charge(?:Unit|Pack)) at (\d+),(\d+)")).Where(m => m.Success)
            .Where(m => where(int.Parse(m.Groups[2].Value), int.Parse(m.Groups[3].Value)))
            .Select(m => $"{m.Groups[1].Value} {m.Groups[2].Value},{m.Groups[3].Value}").ToList();

    private static string Log(IEnumerable<string> output) => string.Join(Environment.NewLine, output);
}
