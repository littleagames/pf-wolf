namespace PFWolf.Tests;

/// <summary>
/// A Blake Stone floor starting over after a death shows "Get Ready, Blake!" again, as bstone's
/// GameLoop does on every level load (game-info level-start-message-after-death), where Wolf3D's
/// restart just fizzles in. Seen headless through the message's own ^PM code: a mod's
/// level-start-message plays music 0E (RHUMBAAS), so the music after the restart tells whether
/// it was shown (the restart's StartMusic puts the floor's own music back first). Needs Aliens of
/// Gold's data files.
/// </summary>
[Category("GameData")]
public class BlakeDeathRestartGameTests
{
    private const string GetReady = "level-start-message: \"^ST1^CEGet Ready^PM0E\\r^XX\"\n";

    [TestCase("", true)]                                                    // blake's game-info: on
    [TestCase("level-start-message-after-death: false\n", false)]           // as Wolf3D's
    public void The_Level_Start_Message_Shows_Again_After_A_Death(string setting, bool shown)
    {
        var workFolder = Path.Combine(Path.GetTempPath(), "pfwolf-deathrestart-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(workFolder);
        try
        {
            // Arrange
            HeadlessGame.PrepareFolder(workFolder, "blake-aog");
            var mod = Path.Combine(workFolder, "get-ready-music");
            Directory.CreateDirectory(mod);
            File.WriteAllText(Path.Combine(mod, "game-info.yaml"), GetReady + setting);

            // Act: the music as the floor comes up, then again once it's started over after a death
            var (exitCode, output) = HeadlessGame.Run(workFolder, "blake",
                "wait 5; killall; changemus; hurt 999; wait 20; changemus; quit",
                TimeSpan.FromMinutes(2), extraArgs: ["--warp", "MAP02", "--skill", "3", "--cheats"], mod);
            foreach (var line in output.Where(line => !line.StartsWith("Movie ")))
                TestContext.Out.WriteLine(line);

            // Assert
            Assert.That(exitCode, Is.Zero, string.Join(Environment.NewLine, output.TakeLast(30)));
            var music = output.Where(line => line.StartsWith("Music: ")).ToList();
            Assert.That(music, Has.Count.EqualTo(2), "changemus read out twice");
            Assert.That(music[0], Does.StartWith("Music: RHUMBAAS"), "the message played its music as the floor loaded");
            if (shown)
                Assert.That(music[1], Does.StartWith("Music: RHUMBAAS"), "the message shown again after the death");
            else
                Assert.That(music[1], Does.StartWith("Music: ").And.Not.StartWith("Music: RHUMBAAS"), "the floor's own music, no message");
        }
        finally
        {
            try { Directory.Delete(workFolder, recursive: true); } catch (IOException) { }
        }
    }
}
