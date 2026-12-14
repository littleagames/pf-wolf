using System.Globalization;
using System.Text.RegularExpressions;

namespace PFWolf.Tests;

/// <summary>
/// Blake Stone's bodies sliding back from the shot that kills them (T_BlowBack), as bstone's: the
/// classes bstone spawns with FL_NO_SLIDE (NOSLIDE here) drop where they stand, the others slide.
/// Planet Strike's mutant human out of a statue slides, as bstone's morph keeps the statue's flags.
/// Headless on Planet Strike floor 1 (MAP02), in the corridor west of the secret wall (row 58,
/// x 4-9): the alien, pinned (speed 0), 3 tiles west of Blake, who fires the dual neutron
/// disruptor at it (a 0.25-tile knockback). Needs the Planet Strike data files.
/// </summary>
[Category("GameData")]
public class BlakeNoSlideGameTests
{
    [TestCase("GeneticGuard")]
    [TestCase("MutantHuman1")]
    [TestCase("MutantHuman2")]
    [TestCase("LcanAlien")]
    [TestCase("GurneyMutant")]
    public void A_NoSlide_Alien_Drops_Where_It_Stands(string alien)
    {
        var (alive, dead) = ShootDead(alien);

        Assert.That(dead, Is.EqualTo(alive).Within(0.0001), "didn't slide");
    }

    [TestCase("ScanAlien")]
    [TestCase("MorphedMutantHuman2")]
    public void Another_Alien_Slides_Back_From_The_Shot(string alien)
    {
        var (alive, dead) = ShootDead(alien);

        // West, away from Blake, about the disruptor's 0.25 of a tile
        Assert.That(alive - dead, Is.InRange(0.15, 0.3), "slid back");
    }

    // The alien's x as it last stood alive and where its body ended up
    private static (double Alive, double Dead) ShootDead(string alien)
    {
        // Act: the alien summoned at 6,58 and pinned; Blake at 9,58 facing west holds fire
        var output = Play($"wait 5; god; tp 9 58 180; wait 2; summon {alien} 0 6 58; wait 2; "
            + $"lua for _, a in ipairs(game.actors('{alien}')) do a.speed = 0 end; "
            + $"lua game.ontick(function(t) for _, a in ipairs(game.actors('{alien}')) do "
            + "print('ALIEN', a.x, a.state) end end); "
            + "give DualNeutronDisruptor; wait 2; press attack 240; wait 300; quit");

        var places = output.Where(line => line.StartsWith("ALIEN"))
            .Select(line => Regex.Split(line, @"\s+"))
            .Select(parts => (X: double.Parse(parts[1], CultureInfo.InvariantCulture), State: parts.Length > 2 ? parts[2] : ""))
            .ToList();
        Assert.That(places.Any(place => place.State == "Death"), "it was killed: " + Log(output));
        var alive = places.TakeWhile(place => place.State != "Death").Last().X;
        return (alive, places.Last().X);
    }

    private static List<string> Play(string commands)
    {
        var workFolder = Path.Combine(Path.GetTempPath(), "pfwolf-noslide-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(workFolder);
        try
        {
            HeadlessGame.PrepareFolder(workFolder, "planetstrike");
            var (exitCode, output) = HeadlessGame.Run(workFolder, "planetstrike", commands,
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
