using PFWolf.Assets;

namespace PFWolf.Tests;

/// <summary>game-info close-door-on-leave: off unless a pack turns it on (Wolf3D keeps a level just as it's left)</summary>
public class CloseDoorOnLeaveSettingTests
{
    [Test]
    public void Off_By_Default_And_Read_From_Game_Info()
    {
        Assert.That(new GameInfoAsset().Rules.CloseDoorOnLeave, Is.False);
        Assert.That(PFWolf.Loaders.YamlDataEntryLoader.Deserialize<GameInfoAsset>("close-door-on-leave: true\n").Rules.CloseDoorOnLeave, Is.True);
    }
}

/// <summary>
/// Blake Stone's floors keep the door diagonal to Blake shut behind him as he leaves (game-info
/// close-door-on-leave, bstone's ClearNClose: the elevator's door, beside its panel). Played
/// headless on floor 1 (MAP02): Blake stands at 49,23, south-west of the door at 50,22, which is
/// opened; he leaves for floor 2 and comes back, and the `doors` cheat says how it was kept.
/// Needs the Aliens of Gold data files.
/// </summary>
[Category("GameData")]
public class BlakeElevatorDoorGameTests
{
    [Test]
    public void The_Door_Beside_Blake_Is_Shut_When_He_Comes_Back()
    {
        Assert.That(DoorAfterLeaving(closeDoorOnLeave: null), Is.EqualTo("Closed"));
    }

    [Test]
    public void Without_It_The_Door_Is_Kept_Open()
    {
        Assert.That(DoorAfterLeaving(closeDoorOnLeave: false), Is.EqualTo("Open"));
    }

    // The door at 50,22's state on floor 1 once Blake's back from floor 2
    private static string DoorAfterLeaving(bool? closeDoorOnLeave)
    {
        var workFolder = Path.Combine(Path.GetTempPath(), "pfwolf-elevdoor-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(workFolder);
        try
        {
            HeadlessGame.PrepareFolder(workFolder, "blake");
            var mods = new List<string>();
            if (closeDoorOnLeave is { } on)
            {
                var mod = Path.Combine(workFolder, "door-mod");
                Directory.CreateDirectory(mod);
                File.WriteAllText(Path.Combine(mod, "modinfo.yaml"), "name: Door test\nversion: \"1\"\ngame-packs: [blake]\n");
                File.WriteAllText(Path.Combine(mod, "game-info.yaml"), $"close-door-on-leave: {(on ? "true" : "false")}\n");
                mods.Add(mod);
            }

            // Opened (64 tics to slide all the way) and left well before it would close itself
            var (exitCode, output) = HeadlessGame.Run(workFolder, "blake",
                "wait 5; killall; tp 49 23 90; doors open 50 22; wait 80; doors; "
                + "map MAP03; wait 30; map MAP02; wait 10; where; doors; quit",
                TimeSpan.FromMinutes(2), extraArgs: ["--warp", "MAP02", "--cheats"], mods: mods.ToArray());
            foreach (var line in output.Where(line => !line.StartsWith("Movie ")))
                TestContext.Out.WriteLine(line);
            Assert.That(exitCode, Is.Zero, string.Join(Environment.NewLine, output.TakeLast(30)));

            var states = output.Where(line => line.TrimStart().StartsWith("door 0 at 50,22:"))
                .Select(line => line.Split(':')[1].Trim()).ToList();
            Assert.That(states, Has.Count.EqualTo(2), "the door listed before leaving and after coming back");
            Assert.That(states[0], Is.EqualTo("Open"), "opened before leaving");
            Assert.That(output, Has.Some.Contains("Tile: 49,23"), "back where he left");
            return states[1];
        }
        finally
        {
            try { Directory.Delete(workFolder, recursive: true); } catch (IOException) { }
        }
    }
}
