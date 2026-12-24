using System.Text.RegularExpressions;

namespace PFWolf.Tests;

/// <summary>
/// Blake Stone's wall outlets and Goldfire's warp sites (Managers/LevelAI.cs) in the real game,
/// headless: their waits through a save and load, and Planet Strike's Goldfire morph keeping
/// firing off through one. Needs the Aliens of Gold and Planet Strike data files.
/// </summary>
[Category("GameData")]
public class BlakeLevelAIGameTests
{
    [Test]
    public void Outlet_And_Warp_Site_Waits_Come_Back_With_A_Loaded_Game()
    {
        // Arrange: AOG mission 1 floor 3, six electro-alien outlets and two Goldfire sites (and
        // electro-spheres beside its elevators, which once hung the game there)
        var workFolder = Path.Combine(Path.GetTempPath(), "pfwolf-levelai-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(workFolder);
        try
        {
            HeadlessGame.PrepareFolder(workFolder, "blake");

            // Act: the waits when saved, 300 tics on, then a few tics after the load
            var (exitCode, output) = HeadlessGame.Run(workFolder, "blake",
                "wait 70; levelai; save aitest; wait 300; levelai; load aitest; wait 5; levelai; quit",
                TimeSpan.FromMinutes(2), extraArgs: ["--warp", "MAP04", "--cheats"]);
            var log = string.Join(Environment.NewLine, output.TakeLast(40));
            var waits = output.Where(line => line.StartsWith("Outlet ") || line.StartsWith("Warp sites "))
                .Select(line => int.Parse(Regex.Match(line, @"(?:: |wait )(\d+) tics").Groups[1].Value))
                .ToList();

            // Assert: three read-outs of 7 waits; after the load, each is its saved wait less the
            // same few tics, not a new random one or the one before the load
            Assert.That(exitCode, Is.Zero, log);
            Assert.That(waits, Has.Count.EqualTo(21), log);
            var (saved, later, loaded) = (waits[..7], waits[7..14], waits[14..]);
            var played = saved.Zip(later, (s, l) => s - l).Max();       // 300, and a tic or so for the save
            Assert.That(played, Is.InRange(300, 310), log);
            // (a wait that ran out meanwhile has started again at random)
            Assert.That(later.Zip(saved).Where(w => w.Second > played).Select(w => w.Second - w.First), Has.All.EqualTo(played), "every wait went down while played");
            var gone = saved.Zip(loaded, (s, l) => s - l).Max();
            Assert.That(gone, Is.InRange(1, 30), log);
            Assert.That(loaded.Zip(saved).Where(w => w.Second > gone).Select(w => w.Second - w.First), Has.All.EqualTo(gone), log);
        }
        finally
        {
            try { Directory.Delete(workFolder, recursive: true); } catch (IOException) { }
        }
    }

    [TestCase("MAP04")]     // mission 1 floor 3
    [TestCase("MAP10")]     // floor 9, where he comes back after a second (warpsite.quickfloor)
    public void Goldfires_Next_Wait_Starts_When_He_Is_Shot_Down(string map)
    {
        // Arrange: Goldfire summoned and killed at once, before the level's first wait is up
        var workFolder = Path.Combine(Path.GetTempPath(), "pfwolf-goldwait-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(workFolder);
        try
        {
            HeadlessGame.PrepareFolder(workFolder, "blake");

            // Act: the warp sites' wait while he warps out (about 310 tics), 100 tics apart
            var (exitCode, output) = HeadlessGame.Run(workFolder, "blake",
                "wait 5; god; summon Goldfire; wait 1; killall; wait 20; levelai; actors Goldfire; wait 100; levelai; actors Goldfire; quit",
                TimeSpan.FromMinutes(2), extraArgs: ["--warp", map, "--cheats"]);
            var log = string.Join(Environment.NewLine, output.TakeLast(40));
            var waits = output.Where(line => line.StartsWith("Warp sites "))
                .Select(line => int.Parse(Regex.Match(line, @"wait (\d+) tics").Groups[1].Value))
                .ToList();

            // Assert: bstone's KillActor wait (30 s to 4 minutes, never the quick floor's second),
            // counting down while he's still there warping out
            Assert.That(exitCode, Is.Zero, log);
            Assert.That(output.Count(line => line.StartsWith("Goldfire at ")), Is.EqualTo(2), "still warping out at both read-outs\n" + log);
            Assert.That(waits, Has.Count.EqualTo(2), log);
            Assert.That(waits[0], Is.InRange(30 * 60 - 30, 240 * 60), log);
            Assert.That(waits[0] - waits[1], Is.InRange(99, 102), log);
        }
        finally
        {
            try { Directory.Delete(workFolder, recursive: true); } catch (IOException) { }
        }
    }

    [Test]
    public void Firing_Stays_Off_When_A_Game_Saved_Mid_Morph_Is_Loaded()
    {
        // Arrange: PS Goldfire's Lair, Goldfire summoned and killed: he morphs for 140 tics,
        // and the player can't fire till he's done (A_PlayerFire, bstone's noShots)
        var workFolder = Path.Combine(Path.GetTempPath(), "pfwolf-noshots-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(workFolder);
        try
        {
            HeadlessGame.PrepareFolder(workFolder, "planetstrike");

            // Act: firing mid-morph, saved there; after the morph; loaded; after the morph again
            var (exitCode, output) = HeadlessGame.Run(workFolder, "planetstrike",
                "wait 5; god; summon Goldfire; wait 1; killall; wait 20; levelai; save morph; wait 200; levelai; "
                + "load morph; wait 2; levelai; actors Goldfire; wait 200; levelai; actors Goldfire; quit",
                TimeSpan.FromMinutes(2), extraArgs: ["--warp", "MAP20", "--cheats"]);
            var log = string.Join(Environment.NewLine, output.TakeLast(40));
            var fire = output.Where(line => line.StartsWith("Player fire: ")).Select(line => line["Player fire: ".Length..]).ToList();

            // Assert: off while he morphs, before the save and after the load; on once he has
            Assert.That(exitCode, Is.Zero, log);
            Assert.That(fire, Is.EqualTo(new[] { "off", "on", "off", "on" }), log);
            Assert.That(output, Has.Some.Matches<string>(line => line!.StartsWith("GoldfireMorphed at ")), log);
        }
        finally
        {
            try { Directory.Delete(workFolder, recursive: true); } catch (IOException) { }
        }
    }
}
