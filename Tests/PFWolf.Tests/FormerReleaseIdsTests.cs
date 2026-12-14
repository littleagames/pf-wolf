using PFWolf.Assets;
using PFWolf.Managers;

namespace PFWolf.Tests;

/// <summary>
/// Blake Stone's and Planet Strike's gamepack-info entries are named by their packs (blake,
/// planetstrike); the keys they had before (blake-aog, blake-ps) are still taken where a mod or the
/// command line names a release
/// </summary>
public class FormerReleaseIdsTests
{
    private static GamePackInfoAsset Info() => new(new Dictionary<string, GamePack>(StringComparer.OrdinalIgnoreCase)
    {
        ["blake"] = new() { Title = "Aliens of Gold" },
        ["planetstrike"] = new() { BasePack = "blake" },
        ["my-blake"] = new() { BasePack = "blake-aog" },
        ["my-strike"] = new() { BasePack = "blake-ps", MenusLike = "blake-aog" },
    });

    [Test]
    public void Every_Release_Is_Named_By_Its_Pack()
    {
        foreach (var type in Enum.GetValues<GameType>())
            Assert.That(GameTypes.GetReleaseId(type), Is.EqualTo(GameTypes.GetGamePackId(type)));
    }

    [TestCase("blake-aog", "blake")]
    [TestCase("BLAKE-PS", "planetstrike")]
    [TestCase("blake", "blake")]
    [TestCase("my-game", "my-game")]
    public void A_Former_Id_Is_Its_Packs(string id, string current)
        => Assert.That(GameTypes.CurrentReleaseId(id), Is.EqualTo(current));

    [Test]
    public void A_Mods_Game_Built_On_A_Former_Id_Is_Built_On_The_Pack()
    {
        Assert.That(Info().GetBasePackChain("my-blake"), Is.EqualTo(new[] { "blake" }));
        Assert.That(Info().GetBasePackChain("my-strike"), Is.EqualTo(new[] { "planetstrike", "blake" }));
        Assert.That(Info().GetMenuPackChain("my-strike"), Is.EqualTo(new[] { "planetstrike", "blake" }));
    }

    [Test]
    public void A_Former_Id_Finds_The_Entry()
    {
        Assert.That(Info().GetGamePack("blake-aog").Title, Is.EqualTo("Aliens of Gold"));
        Assert.That(Info().GetBasePackChain("blake-ps"), Is.EqualTo(new[] { "blake" }));
        Assert.That(GameTypes.ReleaseIdOfPack("blake-aog"), Is.EqualTo("blake"));
    }
}
