using System.Text.RegularExpressions;

namespace PFWolf.Tests;

/// <summary>
/// Planet Strike floor 1's secret wall at 10,58 (MAP02), pushed east from 9,58 on area 0: the room
/// behind it (11-17,55-59) joins the player's areas as it starts to move (game-info
/// pushwall-joins-areas, bstone's PushWall → TransformAreas), so its enemies wake without the
/// player stepping off area 0. Needs the Planet Strike data files.
/// </summary>
[Category("GameData")]
public class BlakePushwallAreasGameTests
{
    [Test]
    public void Enemies_Behind_A_Secret_Wall_Wake_While_The_Player_Stays_On_Area_0()
    {
        // Arrange: the player faces the wall from 9,58 and stays there
        var workFolder = Path.Combine(Path.GetTempPath(), "pfwolf-pwareas-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(workFolder);
        try
        {
            HeadlessGame.PrepareFolder(workFolder, "planetstrike");
            var commands = "wait 5; god; tp 9 58 0; wait 2; where; echo BEFORE; actors Warrior; use"
                + string.Concat(Enumerable.Range(0, 12).Select(_ => "; wait 35; where; actors Warrior"))
                + "; quit";

            // Act
            var (exitCode, output) = HeadlessGame.Run(workFolder, "planetstrike", commands,
                TimeSpan.FromMinutes(2), extraArgs: ["--warp", "MAP02", "--cheats"]);
            var log = string.Join(Environment.NewLine, output);
            TestContext.Out.WriteLine(log);

            // Assert: the player never left 9,58, and the room's warriors woke and came out
            Assert.That(exitCode, Is.Zero, log);
            Assert.That(output.Where(line => line.StartsWith("Tile: ")), Has.All.StartsWith("Tile: 9,58 "), log);
            var after = output.SkipWhile(line => line != "BEFORE").Skip(1)
                .Select(line => Regex.Match(line, @"^(\w+Warrior) at \d+,\d+  state (\w+)")).Where(m => m.Success).ToList();
            Assert.That(after.Where(m => m.Groups[2].Value is not ("Spawn" or "Path")), Is.Not.Empty, log);
        }
        finally
        {
            try { Directory.Delete(workFolder, recursive: true); } catch (IOException) { }
        }
    }
}
