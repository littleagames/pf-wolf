namespace PFWolf.Tests;

/// <summary>
/// Blake Stone's attack info ("ATTACKING:") ends once an enemy of the attacker's class is killed,
/// as bstone's KillActor (MsgTicsRemain = 1 when LastInfoAttacker is that class). Headless, on AOG
/// mission 1 floor 1 (MAP02): its own enemies are killed first and their bonus message waited out
/// (it holds attack info off); the player, in god mode, starts at 37,54 facing west. Needs the
/// Aliens of Gold data files.
/// </summary>
[Category("GameData")]
public class BlakeAttackInfoGameTests
{
    private static List<string> Play(string commands)
    {
        var workFolder = Path.Combine(Path.GetTempPath(), "pfwolf-attackinfo-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(workFolder);
        try
        {
            HeadlessGame.PrepareFolder(workFolder, "blake");
            var (exitCode, output) = HeadlessGame.Run(workFolder, "blake", "wait 5; killall; wait 420; god; " + commands + "; quit",
                TimeSpan.FromMinutes(2), extraArgs: ["--warp", "MAP02", "--cheats"]);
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

    // What msg_list said before the class was killed (the last killall) and after it
    private static (List<string> Before, List<string> After) AroundKill(List<string> output)
    {
        int kill = output.FindLastIndex(line => line.StartsWith("Killed "));
        Assert.That(kill, Is.GreaterThan(0), "the killall ran");
        Assert.That(output[kill], Is.EqualTo("Killed 1 enemies"), "just the one class");
        return (output[..kill].SkipWhile(line => !line.StartsWith("Killed ")).Skip(1)
                .Where(line => line.StartsWith("Message up:") || line == "No messages up").ToList(),
            output[(kill + 1)..].Where(line => line.StartsWith("Message up:") || line == "No messages up").ToList());
    }

    // A rent-a-cop three tiles off shoots the player six times: any one shot can miss
    private const string CopShoots = "lua local n = 0 game.ontick(function(t) n = n + t if n >= 65 then n = 0 "
        + "for _, a in ipairs(game.actors('RentACop')) do if a.health > 0 then a:jump('Attack') end end end end); "
        + "summon RentACop 0 34 54; wait 400; msg_list; ";

    [Test]
    public void Killing_The_Attackers_Class_Ends_Its_Attack_Info()
    {
        // Act: a rent-a-cop three tiles off shoots the player for a while; then it's killed
        var output = Play(CopShoots + "killall RentACop; wait 2; msg_list");

        // Assert: "ATTACKING:" was up, and isn't two tics after the kill (bstone: the next tic)
        var (before, after) = AroundKill(output);
        Assert.That(before, Has.Some.Contains("ATTACKING:"), "the cop hit the player");
        Assert.That(after, Has.None.Contains("ATTACKING:"));
    }

    [Test]
    public void Killing_Another_Class_Leaves_The_Attack_Info_Up()
    {
        // Act: the same, but a pro guard beyond the closed door at 50,22, out of sight, is killed
        // instead
        var output = Play("summon ProGuard 0 50 21; " + CopShoots + "killall ProGuard; wait 2; msg_list");

        // Assert: the rent-a-cop's attack info is still up
        var (before, after) = AroundKill(output);
        Assert.That(before, Has.Some.Contains("ATTACKING:"), "the cop hit the player");
        Assert.That(after, Has.Some.Contains("ATTACKING:"));
    }
}
