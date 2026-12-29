namespace PFWolf.Tests;

/// <summary>
/// The Vehicles Demo (examples/mods/vehicles-demo) played headless in Wolf3D: a game saved in
/// the mech (tile 17,26) and loaded. Needs the Wolf3D data files.
/// </summary>
[Category("GameData")]
public class VehiclesDemoGameTests
{
    private static string Mod => Path.Combine(TestPaths.RepoRoot(), "examples", "mods", "vehicles-demo");

    [Test]
    public void A_Game_Saved_In_The_Mech_Loads_With_The_View_Already_At_Its_Height()
    {
        var workFolder = Path.Combine(Path.GetTempPath(), "pfwolf-vehicles-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(workFolder);
        try
        {
            HeadlessGame.PrepareFolder(workFolder, "wolf3d");

            // Act: into the mech from the tile south of it, and the view given time to rise; the
            // eye height read out, then again a tic after a save and load
            var (exitCode, output) = HeadlessGame.Run(workFolder, "wolf3d",
                "wait 10; tp 17 27 90; wait 2; use; wait 40; eyeheight; save mech; wait 5; load mech; wait 1; eyeheight; quit",
                TimeSpan.FromMinutes(2), extraArgs: ["--warp", "MAP01", "--cheats", "--file", Mod]);
            var log = string.Join(Environment.NewLine, output.TakeLast(40));
            var heights = output.Where(line => line.StartsWith("Eye height is ")).Select(line => line.Split(' ')[3]).ToList();

            // Assert
            Assert.That(exitCode, Is.Zero, log);
            Assert.That(heights, Is.EqualTo(new[] { "54", "54" }), log);
        }
        finally
        {
            try { Directory.Delete(workFolder, recursive: true); } catch (IOException) { }
        }
    }
}
