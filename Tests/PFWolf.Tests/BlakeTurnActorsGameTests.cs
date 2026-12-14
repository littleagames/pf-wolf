using System.Globalization;
using System.Text.RegularExpressions;
using PFWolf.Assets;

namespace PFWolf.Tests;

/// <summary>game-info actors-during-turns: off unless a pack turns it on (Wolf3D's death turn holds the world still)</summary>
public class ActorsDuringTurnsSettingTests
{
    [Test]
    public void Off_By_Default_And_Read_From_Game_Info()
    {
        Assert.That(new GameInfoAsset().Rules.ActorsDuringTurns, Is.False);
        Assert.That(PFWolf.Loaders.YamlDataEntryLoader.Deserialize<GameInfoAsset>("actors-during-turns: true\n").Rules.ActorsDuringTurns, Is.True);
    }
}

/// <summary>
/// Blake Stone's enemies going on while Blake dies and his view turns to face the way he was hit
/// from (game-info actors-during-turns, bstone's RotateView running DoActor for each with godmode
/// on). Played headless on floor 1 (MAP02) with its enemies killed first: a rent-a-cop summoned
/// west of the player's start (37,54) chases him, he's killed with `hurt` (no attacker, so a half
/// turn), and game.onhud, drawn every step of the turn, reads where the cop is. Needs the Aliens
/// of Gold data files.
/// </summary>
[Category("GameData")]
public class BlakeTurnActorsGameTests
{
    [Test]
    public void The_Enemies_Go_On_While_Blake_Turns_Dying()
    {
        // Act
        var places = Play(actorsDuringTurns: null);

        // Assert: drawn through the turn, and the cop moved in it
        Assert.That(places, Has.Count.GreaterThan(10), "drawn through the turn");
        Assert.That(places.Distinct().Count(), Is.GreaterThan(1), "the cop moved while Blake turned");
    }

    [Test]
    public void Without_It_The_World_Holds_Still()
    {
        // Act: a mod turns it off
        var places = Play(actorsDuringTurns: false);

        // Assert
        Assert.That(places, Has.Count.GreaterThan(10), "drawn through the turn");
        Assert.That(places.Distinct().Count(), Is.EqualTo(1), "the cop held still");
    }

    // The cop's places drawn after Blake died, up to the floor's restart
    private static List<(double X, double Y)> Play(bool? actorsDuringTurns)
    {
        var workFolder = Path.Combine(Path.GetTempPath(), "pfwolf-turnactors-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(workFolder);
        try
        {
            HeadlessGame.PrepareFolder(workFolder, "blake");
            var mods = new List<string>();
            if (actorsDuringTurns is { } on)
            {
                var mod = Path.Combine(workFolder, "turn-mod");
                Directory.CreateDirectory(mod);
                File.WriteAllText(Path.Combine(mod, "modinfo.yaml"), "name: Turn test\nversion: \"1\"\ngame-packs: [blake]\n");
                File.WriteAllText(Path.Combine(mod, "game-info.yaml"), $"actors-during-turns: {(on ? "true" : "false")}\n");
                mods.Add(mod);
            }

            // The cop faces Blake (east) four tiles off and is after him; Blake faces east, away
            // from it. Once he's dead each frame drawn prints the cop's place, until the floor
            // starts again (the next tic played). The Lua is one command, so no ';' in it (--exec
            // splits on them)
            var (exitCode, output) = HeadlessGame.Run(workFolder, "blake",
                "wait 5; killall; tp 37 54 0; summon RentACop 0 33 54; "
                + "lua dead = false restarted = false "
                + "for _, a in ipairs(game.actors('RentACop')) do if a.x == 33.5 and a.y == 54.5 then cop = a end end "
                + "game.onplayerdeath(function() dead = true print('DEAD') end) "
                + "game.ontick(function() if dead then restarted = true end end) "
                + "game.onhud(function() if dead and not restarted then "
                + "print('COP', cop.x, cop.y) end end); "
                + "wait 20; hurt 999; wait 300; quit",
                TimeSpan.FromMinutes(2), extraArgs: ["--warp", "MAP02", "--cheats"], mods: mods.ToArray());
            foreach (var line in output.Where(line => !line.StartsWith("Movie ")))
                TestContext.Out.WriteLine(line);
            Assert.That(exitCode, Is.Zero, string.Join(Environment.NewLine, output.TakeLast(30)));
            Assert.That(output, Has.Some.EqualTo("DEAD"), "Blake died");

            return [.. output.Where(line => line.StartsWith("COP"))
                .Select(line => Regex.Split(line.Trim(), @"\s+"))
                .Select(parts => (double.Parse(parts[1], CultureInfo.InvariantCulture),
                    double.Parse(parts[2], CultureInfo.InvariantCulture)))];
        }
        finally
        {
            try { Directory.Delete(workFolder, recursive: true); } catch (IOException) { }
        }
    }
}
