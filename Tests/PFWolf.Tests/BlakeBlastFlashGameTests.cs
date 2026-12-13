using System.Text.RegularExpressions;
using PFWolf.Assets;

namespace PFWolf.Tests;

/// <summary>game-info blast-flash: none unless set</summary>
public class BlastFlashSettingTests
{
    [Test]
    public void It_Is_Off_By_Default_And_Read_From_Game_Info()
    {
        Assert.That(new GameInfoAsset().BlastFlash, Is.Null);
        var info = PFWolf.Loaders.YamlDataEntryLoader.Deserialize<GameInfoAsset>("blast-flash: BlastFlash\n");
        Assert.That(info.BlastFlash, Is.EqualTo("BlastFlash"));
    }
}

/// <summary>
/// Blake Stone's blasts as bstone's: a small burst (game-info blast-flash, bstone's SpawnFlash) on
/// each thing a blast hurts, but not on a floating bomb (`blast.noflash`); and explosions alerting
/// enemies by themselves (bstone's MakeAlertNoise): a crate shot with the silent auto charge pistol
/// wakes an enemy that couldn't otherwise know. Headless on Aliens of Gold floor 1 (MAP02), in the
/// corridor on row 54 by the player's start. Needs the Aliens of Gold data.
/// </summary>
[Category("GameData")]
public class BlakeBlastFlashGameTests
{
    [Test]
    public void A_Crates_Blast_Flashes_Once_On_The_Enemy_Beside_It()
    {
        // Act: a rent-a-cop (pinned) at 34,54 beside a crate at 35,54 that's blown up
        var output = Play(Blast("RentACop"));

        // Assert: one flash, on the cop, for the few tics it lasts
        var flashes = Flashes(output);
        Assert.That(flashes, Is.Not.Empty, Log(output));
        Assert.That(flashes.Select(f => f.At).Distinct(), Is.EqualTo(new[] { "34,54" }), Log(output));
        Assert.That(flashes.Max(f => f.Count), Is.EqualTo(1), Log(output));
        // 6 tics, then four frames of 1 to 8 tics at random (bstone's SpawnFlash: rnd & 7), so 10
        // to 38 tics; counted here in frames, a tic or more each
        Assert.That(flashes.Select(f => f.Tic).Distinct().Count(), Is.InRange(4, 40), "it lasts a few tics: " + Log(output));
    }

    [Test]
    public void A_Floating_Bomb_Caught_In_A_Blast_Shows_No_Flash()
    {
        // Act: the same with a floating bomb in the cop's place (the blast sets it off)
        var output = Play(Blast("FloatingBombFixed"));

        // Assert
        Assert.That(Flashes(output), Is.Empty, Log(output));
    }

    [Test]
    public void A_Game_Saved_Mid_Flash_Loads_With_It_And_It_Ends()
    {
        // Act: the crate blown up beside a cop, saved while the flash is up, played on past it,
        // then loaded. The crate blows up 96 tics after it starts to break and the flash lasts 10
        // to 38 tics (6, then four frames of one delay rolled for them all: 10 tics one time in
        // 8), so it's up from 96 to at least 106. `wait` counts real-time tics, which a slow frame
        // hands out up to 10 at once, so the save comes soon after 96 to land inside that even
        // then (at 102, a frame of 5 tics or more with the shortest flash could miss it).
        var output = Play("wait 5; killall; god; tp 38 54 180; wait 2; "
            + "summon RentACop 0 34 54; summon BlakeCrate 0 35 54; wait 2; "
            + "lua for _, a in ipairs(game.actors('RentACop')) do a.speed = 0 end; "
            + "lua for _, c in ipairs(game.actors('BlakeCrate')) do if c.tilex == 35 then c:jump('Death') end end; "
            + "wait 98; echo SAVED; actors BlastFlash; save midflash; wait 60; "
            + "load midflash; wait 1; echo LOADED; actors BlastFlash; wait 60; echo LATER; actors BlastFlash; quit");

        // Assert: one flash on the cop when saved and again once loaded; gone a little later
        string[] FlashesAfter(string marker) => [.. output.SkipWhile(l => l != marker).Skip(1)
            .TakeWhile(l => !l.EndsWith("actor(s)")).Where(l => l.StartsWith("BlastFlash"))];
        Assert.That(FlashesAfter("SAVED"), Has.Length.EqualTo(1).And.All.StartsWith("BlastFlash at 34,54"), Log(output));
        Assert.That(FlashesAfter("LOADED"), Has.Length.EqualTo(1).And.All.StartsWith("BlastFlash at 34,54"), Log(output));
        Assert.That(FlashesAfter("LATER"), Is.Empty, Log(output));
    }

    [TestCase(true, false)]     // the crate breaking is heard
    [TestCase(false, true)]     // the silent pistol's shot alone isn't
    public void A_Crate_Shot_With_The_Silent_Pistol_Wakes_An_Enemy(bool crate, bool stillAsleep)
    {
        // Act: Blake at 38,54 facing west, with (or without) a crate right in front of him at
        // 37,54 (a sure hit; at two tiles a shot can miss), and a rent-a-cop at 40,54 behind him
        // facing east, out of the blast's reach: it can't see him. He fires the auto charge
        // pistol, which no one hears.
        var output = Play("wait 5; killall; god; tp 38 54 180; wait 2; "
            + "summon RentACop 0 40 54; " + (crate ? "summon BlakeCrate 0 37 54; " : "") + "wait 2; "
            + "lua for _, a in ipairs(game.actors('RentACop')) do if a.tilex == 40 then a.speed = 0 end end; "
            + "echo BEFORE; actors RentACop; press attack 10; wait 140; echo AFTER; actors RentACop; actors BlakeCrate; quit");

        // Assert: asleep before; after, the crate's gone up (if there was one) and the cop woke to it
        Assert.That(CopState(output, "BEFORE"), Is.EqualTo("Spawn"), Log(output));
        if (crate)
            Assert.That(!output.SkipWhile(l => l != "AFTER").Any(l => l.StartsWith("BlakeCrate at 37,54") && !l.Contains("state Death")),
                "the shot broke the crate: " + Log(output));
        Assert.That(CopState(output, "AFTER") == "Spawn", Is.EqualTo(stillAsleep), Log(output));
    }

    // A crate at 35,54 blown up beside a pinned thing of the class at 34,54, Blake well clear at
    // 38,54; every tic a BlastFlash is about lists them: "FLASH tic count x,y"
    private static string Blast(string thing) =>
        "wait 5; killall; god; tp 38 54 180; wait 2; "
        + $"summon {thing} 0 34 54; summon BlakeCrate 0 35 54; wait 2; "
        + $"lua for _, a in ipairs(game.actors('{thing}')) do a.speed = 0 end; "
        + "lua local tic = 0 game.ontick(function(t) tic = tic + 1 local all = game.actors('BlastFlash') "
        + "local n = 0 for _ in ipairs(all) do n = n + 1 end "
        + "for _, f in ipairs(all) do print('FLASH', tic, n, f.tilex .. ',' .. f.tiley) end end); "
        + "lua for _, c in ipairs(game.actors('BlakeCrate')) do if c.tilex == 35 then c:jump('Death') end end; "
        + "wait 160; quit";

    private static List<(int Tic, int Count, string At)> Flashes(IEnumerable<string> output) =>
        [.. output.Where(line => line.StartsWith("FLASH"))
            .Select(line => Regex.Split(line.Trim(), @"\s+"))
            .Select(parts => (int.Parse(parts[1]), int.Parse(parts[2]), parts[3]))];

    // The cop at 40,54's state as `actors RentACop` listed it after the marker line
    private static string CopState(IEnumerable<string> output, string marker)
    {
        var line = output.SkipWhile(l => l != marker).Skip(1).FirstOrDefault(l => l.StartsWith("RentACop at 40,54"));
        Assert.That(line, Is.Not.Null, $"no rent-a-cop at 40,54 after {marker}: " + Log(output));
        return Regex.Match(line!, @"state (\w+)").Groups[1].Value;
    }

    private static List<string> Play(string commands)
    {
        var workFolder = Path.Combine(Path.GetTempPath(), "pfwolf-blastflash-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(workFolder);
        try
        {
            HeadlessGame.PrepareFolder(workFolder, "blake-aog");
            var (exitCode, output) = HeadlessGame.Run(workFolder, "blake", commands,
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

    private static string Log(IEnumerable<string> output) => string.Join(Environment.NewLine, output);
}
