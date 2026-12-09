using PFWolf.Assets;
using PFWolf.Loaders;
using PFWolf.SaveGames;

namespace PFWolf.Tests;

/// <summary>
/// game-info quick-load-after-death (Blake Stone's "Auto Quick Load?", bstone's pickquick):
/// asked after a death only once a quicksave was made or loaded in this game and is there, never
/// in a demo or with others, and only where the game sets it.
/// </summary>
public class QuickLoadAfterDeathTests
{
    [TestCase("Auto Quick Load?", true, true, false, true)]
    [TestCase("Auto Quick Load?", false, true, false, false)]     // no quicksave made or loaded this game
    [TestCase("Auto Quick Load?", true, false, false, false)]     // the file's gone
    [TestCase("Auto Quick Load?", true, true, true, false)]       // a demo, or with others
    [TestCase(null, true, true, false, false)]                    // Wolf3D: never
    [TestCase("", true, true, false, false)]
    public void Asked_Only_When(string? question, bool used, bool exists, bool demoOrNet, bool asked) =>
        Assert.That(GameSaves.AsksQuickLoadAfterDeath(question, used, exists, demoOrNet), Is.EqualTo(asked));

    [TestCase("wolf3d", "wolf3d", false)]
    [TestCase("spear", "spear", false)]
    [TestCase("blake", "blake-aog", true)]
    [TestCase("planetstrike", "blake-ps", true)]
    [Category("Content")]
    public void Only_Blake_Asks(string pack, string release, bool asks)
    {
        var question = new PfWolfPk3Loader([new DirectoryAssetSource(TestPaths.Pk3SourceFolder())], pack, release)
            .Load<GameInfoAsset>($"{pack}/game-info").QuickLoadAfterDeath;

        Assert.That(question?.Trim(), asks ? Is.EqualTo("Auto Quick Load?") : Is.Null);
    }
}
