namespace PFWolf.Tests;

/// <summary>
/// Blake Stone's debug keys with no console command before, now commands: `notarget`
/// (Backspace+D, PlayerInvisable: enemies don't see Blake), `unlockfloors` (Backspace+U: every
/// floor open in the teleporter), `winmission` (Backspace+E: playstate ex_victorious) and the
/// informants in `count`/`totals` (Backspace+K). Headless on Planet Strike floor 1 (MAP02).
/// Needs the Planet Strike data files.
/// </summary>
[Category("GameData")]
public class BlakeDebugCommandsGameTests
{
    [TestCase(false, true)]
    [TestCase(true, false)]
    public void A_Guard_Facing_Blake_Sees_Him_Unless_Notarget(bool notarget, bool seen)
    {
        // Act: a rent-a-cop at 40,57 facing north up the corridor at Blake (god) on 40,54, three tiles off
        // (not 9,58, a floor code that hides him)
        var output = Play((notarget ? "notarget 1; " : "") + "tp 40 54 270; wait 2; summon RentACop 90 40 57; wait 140; echo AFTER; actors RentACop; quit");

        // Assert: it's gone after him (Chase or shooting), or still stands
        var after = output.SkipWhile(line => line != "AFTER").Where(line => line.StartsWith("RentACop at") && !line.Contains("state Death")).ToList();
        Assert.That(after, Is.Not.Empty, Log(output));
        Assert.That(after.Any(line => !line.Contains("Spawn")), Is.EqualTo(seen), Log(output));
        if (notarget)
            Assert.That(output, Has.Some.EqualTo("Player invisible"), Log(output));
    }

    [Test]
    public void Unlockfloors_Opens_The_Missions_Floors()
    {
        var output = Play("unlockfloors; unlockfloors; quit");

        // Assert: the first opens the others (floor 1, being on it, is open already), the second none
        var counts = output.Where(line => line.EndsWith("floor(s) unlocked")).ToList();
        Assert.That(counts, Has.Count.EqualTo(2), Log(output));
        Assert.That(int.Parse(counts[0].Split(' ')[0]), Is.GreaterThan(10), Log(output));
        Assert.That(counts[1], Is.EqualTo("0 floor(s) unlocked"), Log(output));
    }

    [Test]
    public void Totals_Counts_The_Informants()
    {
        // Arrange: an informant of its own at 40,57. The map's bio-techs each spawn as an informant
        // or a plain scientist at random (spawn.random, from a random table the level starts at a
        // time-seeded place in), so the map may have none: one run in three or so did.
        var output = Play("summon Informant 90 40 57; wait 2; totals; quit");

        Assert.That(output, Has.Some.StartsWith("Kills: "), Log(output));
        Assert.That(output, Has.Some.Matches(@"^Informants: [1-9]\d*  alive: [1-9]"), Log(output));
    }

    private static List<string> Play(string commands)
    {
        var workFolder = Path.Combine(Path.GetTempPath(), "pfwolf-blakedebug-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(workFolder);
        try
        {
            HeadlessGame.PrepareFolder(workFolder, "planetstrike");
            var (exitCode, output) = HeadlessGame.Run(workFolder, "planetstrike", "wait 5; god; killall; tp 9 58 180; wait 2; " + commands,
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
