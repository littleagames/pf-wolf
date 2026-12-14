using System.Text.RegularExpressions;

namespace PFWolf.Tests;

/// <summary>
/// Planet Strike's crates, floating bombs and volatile transports breaking, as bstone's KillActor
/// has them in Planet Strike: a crate breaks without a blast, 3 to 10 tics a frame (a deadobj, not
/// Aliens of Gold's explosionobj), and the bomb's and transport's death frames take 5 tics, not
/// 20. Headless on Planet Strike floor 1 (MAP02), Blake at 9,58 facing west. Needs the Planet
/// Strike data files.
/// </summary>
[Category("GameData")]
public class PlanetStrikeDeathsGameTests
{
    [Test]
    public void A_Crate_Breaks_Quickly_Without_Hurting_Blake()
    {
        // Act: on Expert (the whole of a blast), a crate right beside Blake broken; its four frames
        // take at most 40 tics here (Aliens of Gold's 96 and up), then `hurt 4` reads his health
        var output = Play("summon BlakeCrate 0 8 58; wait 2; "
            + "lua for _, c in ipairs(game.actors('BlakeCrate')) do c:jump('Death') end; "
            + "wait 45; echo AFTER; actors BlakeCrate; hurt 4; quit");

        // Assert: gone, and no blast: 100 - 4
        Assert.That(output.SkipWhile(line => line != "AFTER").Any(line => line.StartsWith("BlakeCrate at")), Is.False,
            "the crate's done breaking: " + Log(output));
        Assert.That(Healths(output), Is.EqualTo(new[] { 96 }), Log(output));
    }

    [TestCase("FloatingBombFixed")]
    [TestCase("VolatileTransportFixed")]
    public void A_Machine_Blows_Up_In_5_Tic_Frames(string machine)
    {
        // Act: one at 5,58, set off; its blast is its third frame (10 tics in), and Blake at 7,58
        // is in it. 20 tics on the blast has gone off (Aliens of Gold's waits 40 and more).
        var output = Play($"tp 9 58 180; wait 2; summon {machine} 0 8 58; wait 2; "
            + $"killall {machine}; "
            + "wait 20; hurt 4; quit");

        // Assert: the blast's 20 taken already: 100 - 20 - 4
        Assert.That(Healths(output), Is.EqualTo(new[] { 76 }), Log(output));
    }

    [Test]
    public void The_Detonator_Key_With_None_Says_So()
    {
        // Act: slot key 7 with no fission detonator (bstone's pd_donthaveany)
        // (no killall first: its bonus message would hold the info area)
        var output = Play("press slot7 1; wait 3; msg_list; quit", killAll: false);

        Assert.That(output.Any(line => line.StartsWith("Message up:") && line.Contains("NO FISSION")), Log(output));
    }

    private static List<string> Play(string commands, bool killAll = true)
    {
        var workFolder = Path.Combine(Path.GetTempPath(), "pfwolf-psdeaths-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(workFolder);
        try
        {
            HeadlessGame.PrepareFolder(workFolder, "planetstrike");
            var (exitCode, output) = HeadlessGame.Run(workFolder, "planetstrike", (killAll ? "wait 5; killall; " : "wait 5; ") + "tp 9 58 180; wait 2; " + commands,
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

    private static List<int> Healths(List<string> output) =>
        [.. output.Where(line => line.StartsWith("Health is "))
            .Select(line => int.Parse(Regex.Match(line, @"^Health is (\d+)").Groups[1].Value))];

    private static string Log(IEnumerable<string> output) => string.Join(Environment.NewLine, output);
}
