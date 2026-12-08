using System.Text.RegularExpressions;
using PFWolf.Editor.Definitions;

namespace PFWolf.Tests;

/// <summary>
/// Three small Blake Stone differences from bstone, played headless on Aliens of Gold: Goldfire
/// sixteen times as tough on floor 9 (SpawnStand: start hit points * 15, then + start once more),
/// and the vent drips showing each frame 5 to 14 tics, rolled afresh (ventdripobj: 5 + rnd % 10,
/// actordefs `random-tics`). Needs the Aliens of Gold data files.
/// </summary>
[Category("GameData")]
public class BlakeSmallParityGameTests
{
    [Test]
    public void Goldfire_Is_Sixteen_Times_As_Tough_On_Floor_9()
    {
        // Act: Goldfire summoned on floor 1 (MAP02) and floor 9 (MAP10), the same skill
        int floor1 = GoldfireHealth("MAP02");
        int floor9 = GoldfireHealth("MAP10");

        // Assert
        Assert.That(floor9, Is.EqualTo(floor1 * 16));
    }

    [Test]
    public void A_Vent_Drips_Frames_Show_5_To_14_Tics_Each()
    {
        // Act: a water drip summoned at 35,54 (west of floor 1's start), its frame read 300 times a
        // wait of 1 apart. A wait can cover more than one tic, so each read also prints the tics
        // the frame before it took (game.tics), which add up to the time.
        var reads = string.Concat(Enumerable.Repeat("lua print('TICS ' .. game.tics()); actors WaterDrip; wait 1; ", 300));
        var output = Play("MAP02", "wait 5; killall; god; tp 38 54 180; wait 2; summon WaterDrip 0 35 54; wait 1; "
            + reads + "quit");

        // The time each frame was first seen at; the tics between are how long it showed, to within
        // what a read can miss either side
        var changes = new List<(int Tic, string Letter)>();
        int tic = 0, ticReads = 0, slack = 0;
        foreach (var line in output)
        {
            if (Regex.Match(line, @"^TICS (\d+)") is { Success: true } ticMatch)
            {
                int tics = int.Parse(ticMatch.Groups[1].Value);
                if (ticReads++ > 0)       // the first read's is from before the drip was read at all
                {
                    tic += tics;
                    slack = Math.Max(slack, tics - 1);
                }
            }
            else if (Regex.Match(line, @"^WaterDrip at 35,54\s+state \w+ \(AVNT(\w)\)") is { Success: true } frame
                     && (changes.Count == 0 || changes[^1].Letter != frame.Groups[1].Value))
                changes.Add((tic, frame.Groups[1].Value));
        }
        var lengths = changes.Zip(changes.Skip(1), (a, b) => b.Tic - a.Tic).Skip(1).ToList();   // the first is cut short

        // Assert: every whole frame 5 to 14 tics (give or take what a read can miss), and not all the same length
        Assert.That(ticReads, Is.EqualTo(300), "no tics read: " + Log(output));
        Assert.That(lengths, Has.Count.GreaterThanOrEqualTo(15), string.Join(",", lengths));
        Assert.That(lengths, Has.All.InRange(5 - slack, 14 + slack), $"slack {slack}: " + string.Join(",", lengths));
        Assert.That(lengths.Distinct().Count(), Is.GreaterThan(1), string.Join(",", lengths));
    }

    // Goldfire's health as `actors Goldfire` lists him, summoned on a level at skill 3
    private static int GoldfireHealth(string map)
    {
        var output = Play(map, "wait 5; god; summon Goldfire; wait 1; actors Goldfire; quit");
        var health = output.Where(line => line.StartsWith("Goldfire at "))
            .Select(line => int.Parse(Regex.Match(line, @"hp (-?\d+)").Groups[1].Value)).ToList();
        Assert.That(health, Is.Not.Empty, $"no Goldfire on {map}: " + Log(output));
        return health.Max();
    }

    private static List<string> Play(string map, string commands)
    {
        var workFolder = Path.Combine(Path.GetTempPath(), "pfwolf-small-parity-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(workFolder);
        try
        {
            HeadlessGame.PrepareFolder(workFolder, "blake-aog");
            var (exitCode, output) = HeadlessGame.Run(workFolder, "blake", commands,
                TimeSpan.FromMinutes(2), extraArgs: ["--warp", map, "--skill", "3", "--cheats"]);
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

/// <summary>Blake Stone's info-area messages last bstone's DISPLAY_MSG_STD_TIME, 5 * 60 tics</summary>
public class BlakeMessageDurationTests
{
    [Test]
    public void Blake_Default_Messages_Last_300_Tics()
    {
        var file = Path.Combine(TestPaths.RepoRoot(), "pfwolf-pk3", "gamepacks", "blake", "hud-messages.yaml");
        var duration = YamlNodes.Get(YamlText.ParseRoot(File.ReadAllText(file)), ["Default", "duration"]);

        Assert.That((duration as YamlDotNet.RepresentationModel.YamlScalarNode)?.Value, Is.EqualTo("300"));
    }
}
