namespace PFWolf.Tests;

/// <summary>
/// Planet Strike floor 1's teleporter wall at 11,42 (MAP02, 0xF414) to secret floor 1 (MAP21):
/// the player comes out at that floor's start (49,4), not on the tile they left from, as Planet
/// Strike's teleporters don't line up (game-info teleport-to-floor-start); the one back puts them
/// where they left floor 1. Needs the Planet Strike data files.
/// </summary>
[Category("GameData")]
public class PlanetStrikeTeleportGameTests
{
    [Test]
    public void A_Teleporter_To_Another_Floor_Comes_Out_At_Its_Start_And_Back_Where_The_Player_Left()
    {
        // Arrange: facing the teleporter from 10,42, then the secret floor's own one north of its start
        var workFolder = Path.Combine(Path.GetTempPath(), "pfwolf-pstele-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(workFolder);
        try
        {
            HeadlessGame.PrepareFolder(workFolder, "planetstrike");
            var commands = "wait 5; god; tp 10 42 0; wait 2; use; wait 300; where; tp 49 4 90; wait 2; use; wait 300; where; quit";

            // Act
            var (exitCode, output) = HeadlessGame.Run(workFolder, "planetstrike", commands,
                TimeSpan.FromMinutes(2), extraArgs: ["--warp", "MAP02", "--cheats"]);
            var log = string.Join(Environment.NewLine, output);
            TestContext.Out.WriteLine(log);

            // Assert
            Assert.That(exitCode, Is.Zero, log);
            var tiles = output.Where(line => line.StartsWith("Tile: ")).ToList();
            Assert.That(tiles, Has.Count.EqualTo(2), log);
            Assert.That(tiles[0], Does.StartWith("Tile: 49,4 ").And.Contains("Map: MAP21"), log);
            Assert.That(tiles[1], Does.StartWith("Tile: 10,42 ").And.Contains("Map: MAP02"), log);
        }
        finally
        {
            try { Directory.Delete(workFolder, recursive: true); } catch (IOException) { }
        }
    }

    [Test]
    public void Teleport_To_Floor_Start_Is_Off_Unless_Set()
    {
        Assert.That(new PFWolf.Assets.GameInfoAsset().Rules.TeleportToFloorStart, Is.False);
        Assert.That(PFWolf.Loaders.YamlDataEntryLoader.Deserialize<PFWolf.Assets.GameInfoAsset>("teleport-to-floor-start: true\n").Rules.TeleportToFloorStart, Is.True);
    }
}
