namespace PFWolf.Tests;

/// <summary>
/// A hub away from which the player goes to levels of other clusters (game-info keep-while-away),
/// played headless: the Hub Demo with its Cellblock put in a cluster of its own by a second mod
/// </summary>
[Category("GameData")]
public class HubKeptWhileAwayGameTests
{
    private static readonly TimeSpan Timeout = TimeSpan.FromMinutes(3);

    private string _workFolder = "";

    [SetUp]
    public void SetUp()
    {
        _workFolder = Path.Combine(Path.GetTempPath(), "pfwolf-hubaway-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_workFolder);
    }

    [TearDown]
    public void TearDown()
    {
        try
        {
            Directory.Delete(_workFolder, recursive: true);
        }
        catch (IOException)
        {
        }
    }

    [TestCase(true, 7)]
    [TestCase(false, 0)]        // another cluster forgets the hub, as it always has
    public void A_Hub_Is_Found_As_It_Was_Left_After_Another_Cluster_Only_When_Kept_While_Away(bool kept, int hubTag)
    {
        // Arrange
        HeadlessGame.PrepareFolder(_workFolder, "wolf3d");
        var hubDemo = Path.Combine(TestPaths.RepoRoot(), "examples", "mods", "hub-demo");
        var overlay = Path.Combine(_workFolder, "away");
        Directory.CreateDirectory(overlay);
        File.WriteAllText(Path.Combine(overlay, "game-info.yaml"), $$"""
            clusters:
              7: { hub: true, keep-while-away: {{(kept ? "true" : "false")}} }
            maps:
              HUB1:
                cluster: 70
            """);
        var commands = string.Join("; ",
            "wait 5",
            "god",
            "tag 7 32 30",                                  // something to find again in the hub
            "lua game.trigger(0, 'A_ChangeMap', 'HUB1')",   // a level of another cluster
            "wait 10",
            "tag 5 30 31",                                  // and something that isn't to be found there
            "exitlevel",
            "wait 10", "lua print('hub tag', game.map(), game.tag(32, 30))",
            "lua game.trigger(0, 'A_ChangeMap', 'HUB1')",
            "wait 10", "lua print('mission tag', game.map(), game.tag(30, 31))",
            "quit");

        // Act
        var (exitCode, output) = HeadlessGame.Run(_workFolder, "wolf3d", commands, Timeout, ["--warp", "MAP01", "--cheats"], hubDemo, overlay);

        // Assert
        var log = string.Join(Environment.NewLine, output.TakeLast(40));
        Assert.That(exitCode, Is.Zero, log);
        Assert.That(output, Has.Some.Matches<string>(line => line!.TrimEnd() == $"hub tag\tMAP01\t{hubTag}"), log);
        Assert.That(output, Has.Some.Matches<string>(line => line!.TrimEnd() == "mission tag\tHUB1\t0"), log);     // afresh each time
    }
}
