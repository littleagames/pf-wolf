using System.Text.RegularExpressions;

namespace PFWolf.Tests;

/// <summary>
/// Blake Stone's door messages (doors.yaml use-message, unlock-message), as bstone's OperateDoor
/// shows them: "OPERATING DOOR." each time an unlocked door is used, and "ACCESS GRANTED / DOOR
/// UNLOCKED." in its place when an access card opens a locked one. Played headless in god mode
/// with the `use` cheat: the plain door at 50,22 on AOG floor 1 (MAP02), and the yellow-card door
/// at 20,19 on floor 2 (MAP03), used from 19,19; and Planet Strike's, which come from the blake
/// pack. Needs the Aliens of Gold and Planet Strike data files.
/// </summary>
[Category("GameData")]
public class BlakeDoorMessagesGameTests
{
    private const string Operating = "OPERATING DOOR.";
    private const string Granted = "ACCESS GRANTED DOOR UNLOCKED.";
    private const string Denied = "YELLOW LEVEL ACCESS DENIED!";

    [Test]
    public void Using_A_Plain_Door_Says_Operating_Door_Each_Time()
    {
        // Act: the door used, then used again once the first message has gone (one still up only
        // has its time restarted, and isn't printed again)
        var output = Play("MAP02", "tp 50 21 270; wait 2; use; wait 300; use; wait 5; doors");

        // Assert
        Assert.That(Count(output, Operating), Is.EqualTo(2));
        Assert.That(Count(output, Granted), Is.Zero);
    }

    [Test]
    public void A_Card_Opening_A_Locked_Door_Says_Access_Granted_And_Then_It_Operates()
    {
        // Act: the yellow card opens the door, then it's used again once it's open
        var output = Play("MAP03", "give YellowCard; tp 19 19 0; wait 2; use; wait 70; use; wait 5; doors");

        // Assert: granted the first time, not operating with it; operating the second; and the
        // door unlocked for good
        Assert.That(Count(output, Granted), Is.EqualTo(1));
        Assert.That(Count(output, Operating), Is.EqualTo(1));
        Assert.That(output, Has.Some.Matches<string>(line => line!.StartsWith("door 0 at 20,19:") && !line.Contains("locked")));
    }

    [Test]
    public void A_Locked_Door_Without_Its_Card_Is_Only_Refused()
    {
        // Act
        var output = Play("MAP03", "tp 19 19 0; wait 2; use; wait 5; doors");

        // Assert
        Assert.That(Count(output, Denied), Is.EqualTo(1));
        Assert.That(Count(output, Operating), Is.Zero);
        Assert.That(Count(output, Granted), Is.Zero);
    }

    [Test]
    public void Planet_Strike_Doors_Say_The_Same()
    {
        // Act: floor 1's (MAP02) yellow-card door at 31,50, used from the north with the card,
        // then again once open
        var output = Play("MAP02", "give YellowCard; tp 31 49 270; wait 2; use; wait 70; use; wait 5", Ps);

        // Assert
        Assert.That(Count(output, Granted), Is.EqualTo(1));
        Assert.That(Count(output, Operating), Is.EqualTo(1));
    }

    private const string Aog = "blake", Ps = "planetstrike";

    private static List<string> Play(string map, string commands, string release = Aog)
    {
        var workFolder = Path.Combine(Path.GetTempPath(), "pfwolf-doormessages-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(workFolder);
        try
        {
            HeadlessGame.PrepareFolder(workFolder, release);
            var game = release == Ps ? "planetstrike" : "blake";
            var (exitCode, output) = HeadlessGame.Run(workFolder, game, "wait 5; god 1; " + commands + "; quit",
                TimeSpan.FromMinutes(2), extraArgs: ["--warp", map, "--cheats"]);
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

    // How many times the console printed a message, its lines run together
    private static int Count(List<string> output, string message) =>
        Regex.Matches(Regex.Replace(string.Join("\n", output), @"\s+", " "), Regex.Escape(message)).Count;
}
