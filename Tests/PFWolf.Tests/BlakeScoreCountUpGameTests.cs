namespace PFWolf.Tests;

/// <summary>
/// Blake Stone's LED score in the real game, headless (statusbar.yaml score count-up): points
/// scored are counted up to, a quarter of what's left a tic while that's over 1500, then 8 a tic
/// (bstone's UpdateScore). `give points` says what the score box shows. Aliens of Gold mission 1
/// floor 1 (MAP02) and Planet Strike's first floor (MAP01, its score part from blake's). Needs the
/// Aliens of Gold and Planet Strike data files.
/// </summary>
[Category("GameData")]
public class BlakeScoreCountUpGameTests
{
    [TestCase("blake-aog", "blake", "MAP02")]
    [TestCase("blake-ps", "planetstrike", "MAP01")]
    public void Points_Scored_Are_Counted_Up_To(string release, string game, string map)
    {
        var workFolder = Path.Combine(Path.GetTempPath(), "pfwolf-score-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(workFolder);
        try
        {
            // Act: 100,000 scored, a point more after a tic (to read the box), and again once the
            // climb's had time (bstone: under 3 seconds). God mode, so nothing on the floor ends it.
            HeadlessGame.PrepareFolder(workFolder, release);
            var (exitCode, output) = HeadlessGame.Run(workFolder, game,
                "wait 5; god 1; give points 100000; wait 1; give points 1; wait 400; give points 1; quit",
                TimeSpan.FromMinutes(2), extraArgs: ["--warp", map, "--cheats"]);
            foreach (var line in output.Where(line => !line.StartsWith("Movie ")))
                TestContext.Out.WriteLine(line);
            Assert.That(exitCode, Is.Zero, string.Join(Environment.NewLine, output.TakeLast(30)));

            // Assert: none shown at the moment it's scored; partway after a tic; there in the end
            var shown = output.Where(line => line.StartsWith("The score box shows "))
                .Select(line => int.Parse(line["The score box shows ".Length..]))
                .ToList();
            Assert.That(shown, Has.Count.EqualTo(3));
            Assert.That(shown[0], Is.EqualTo(0));
            Assert.That(shown[1], Is.InRange(1, 99999));
            Assert.That(shown[2], Is.EqualTo(100001));
        }
        finally
        {
            try { Directory.Delete(workFolder, recursive: true); } catch (IOException) { }
        }
    }
}
