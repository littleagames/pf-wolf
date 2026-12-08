namespace PFWolf.Tests;

/// <summary>
/// Aliens of Gold's barrier switch with no F8 code on its tile, headless (bstone's
/// ActivateWallSwitch: "WALL SWITCH NOT OPERATIONAL!!" with NOWAYSND, and it doesn't flip).
/// The only one in the game is on mission 2 floor 1 (MAP17) at 35,61, used from the open tile
/// east of it; a linked one (MAP02 15,25, used from 14,25) still works. The walls.yaml switches
/// have `needs-link`. Needs the Aliens of Gold data files.
/// </summary>
[Category("GameData")]
public class BlakeUnlinkedSwitchGameTests
{
    private const string NotOperational = "WALL SWITCH NOT OPERATIONAL!!";

    private static List<string> Play(string map, string commands)
    {
        var workFolder = Path.Combine(Path.GetTempPath(), "pfwolf-unlinkedswitch-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(workFolder);
        try
        {
            HeadlessGame.PrepareFolder(workFolder, "blake-aog");
            var (exitCode, output) = HeadlessGame.Run(workFolder, "blake", "wait 5; god 1; killall; wait 430; " + commands + "; quit",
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

    // The info area's message lines, as msg_list shows them
    private static List<string> Messages(List<string> output) =>
        [.. output.Where(line => line.StartsWith("Message up: "))];

    [Test]
    public void A_Switch_With_No_Link_Is_Not_Operational_And_Stays_As_It_Is()
    {
        // Act: used, then again once the message has gone; a switch that had flipped would say
        // ACTIVATING the second time
        var output = Play("MAP17", "tp 36 61 180; wait 2; use; wait 2; msg_list; wait 300; use; wait 2; msg_list");

        // Assert
        var messages = Messages(output);
        Assert.That(messages, Has.Count.EqualTo(2));
        Assert.That(messages, Has.All.EndsWith(NotOperational));
        Assert.That(output, Has.None.Contains("BARRIER"));
    }

    [Test]
    public void A_Linked_Switch_Still_Works()
    {
        // Act
        var output = Play("MAP02", "tp 14 25 0; wait 2; use; wait 2; msg_list");

        // Assert
        Assert.That(Messages(output), Has.Some.Contains("DEACTIVATING BARRIER"));
        Assert.That(output, Has.None.Contains(NotOperational));
    }
}
