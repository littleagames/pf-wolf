namespace PFWolf.Tests;

/// <summary>
/// Dying alone in a vehicle (examples/mods/vehicles-demo), in play (Wolf3D): the level starts
/// again with the player on foot and their own gun in hand. The restart comes before the player's
/// next think, so the ride ends as they die (PlayerDeath.Died), not then. Needs the full game's
/// data files.
/// </summary>
[Category("GameData")]
public class VehicleDeathGameTests
{
    private static string Say(string when) =>
        $"lua local p=game.players()[1] print('{when}',tostring(p.vehicle),p.weapon,p.health)";

    [TestCase("Jeep", "Pistol")]
    [TestCase("Tank", "TankCannon")]
    [TestCase("Mech", "MechGuns")]
    public void Dying_Alone_In_A_Vehicle_Starts_The_Level_Again_On_Foot(string vehicle, string weapon)
    {
        var workFolder = Path.Combine(Path.GetTempPath(), "pfwolf-vehicledeath-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(workFolder);
        try
        {
            // Arrange
            HeadlessGame.PrepareFolder(workFolder, "wolf3d");

            // Act: aboard the one parked by the start, then killed
            var (exitCode, output) = HeadlessGame.Run(workFolder, "wolf3d",
                $"wait 5; notarget; lua game.actors('{vehicle}')[1]:jump('Use'); wait 10; {Say("aboard")}; hurt 999; wait 20; {Say("again")}; quit",
                TimeSpan.FromMinutes(2), extraArgs: ["--warp", "MAP01", "--skill", "3", "--cheats"],
                Path.Combine(TestPaths.RepoRoot(), "examples", "mods", "vehicles-demo"));
            foreach (var line in output)
                TestContext.Out.WriteLine(line);

            // Assert
            Assert.That(exitCode, Is.Zero, string.Join(Environment.NewLine, output.TakeLast(30)));
            Assert.That(output, Has.Some.EqualTo($"aboard\t{vehicle}\t{weapon}\t100"));
            Assert.That(output, Has.Some.EqualTo("again\tnil\tPistol\t100"));
        }
        finally
        {
            try { Directory.Delete(workFolder, recursive: true); } catch (IOException) { }
        }
    }
}