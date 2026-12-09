using PFWolf.Assets;
using PFWolf.Loaders;
using PFWolf.Ui;

namespace PFWolf.Tests;

/// <summary>
/// game-info high-scores refuse-in-debug and big-score: Blake Stone turns a game played with the
/// debug keys on away with NOWAYSND (bstone's CheckHighScore "check for cheaters") and draws scores
/// over 9,999,999 in HIGHLIGHT+1 (DrawHighScores); Wolf3D and Spear do neither
/// </summary>
public class HighScoresRulesTests
{
    private static string PackFile(string pack) => File.ReadAllText(Path.Combine(TestPaths.Pk3SourceFolder(), "gamepacks", pack, "game-info.yaml"));

    /// <summary>A pack's game-info laid over its base packs', as the loader merges them</summary>
    private static GameInfoAsset ReadPack(params string[] packsFromBase)
    {
        var merged = YamlTree.Parse(PackFile(packsFromBase[0]))!;
        foreach (var pack in packsFromBase.Skip(1))
            YamlTree.DeepMerge(merged, YamlTree.Parse(PackFile(pack))!);
        return YamlDataEntryLoader.Deserialize<GameInfoAsset>(YamlTree.ToText(merged));
    }

    private static readonly HighScoresInfo Blake = new() { RefuseInDebug = true, BigScore = 9999999, BigScoreColor = "90" };

    [TestCase(true, true)]
    [TestCase(false, false)]
    public void A_Score_Is_Turned_Away_Only_With_The_Debug_Keys_On(bool debugKeys, bool refused) =>
        Assert.That(HighScoresScreen.Refuses(Blake, debugKeys), Is.EqualTo(refused));

    [Test]
    public void Left_Out_Nothing_Is_Turned_Away() =>
        Assert.That(HighScoresScreen.Refuses(new HighScoresInfo(), debugKeys: true), Is.False);

    [TestCase(9999999, null)]
    [TestCase(10000000, "90")]
    [TestCase(0, null)]
    public void Only_A_Score_Over_Big_Score_Has_Its_Own_Color(int score, string? color) =>
        Assert.That(HighScoresScreen.ScoreColor(Blake, score), Is.EqualTo(color));

    [Test]
    public void Left_Out_No_Score_Has_Its_Own_Color() =>
        Assert.That(HighScoresScreen.ScoreColor(new HighScoresInfo(), int.MaxValue), Is.Null);

    [TestCase("blake")]
    [TestCase("blake", "planetstrike")]
    [TestCase("blake", "blake-v1")]
    [TestCase("blake", "blake-v2")]
    [Category("Content")]
    public void Blake_Stone_Refuses_Debug_Games_And_Colors_Big_Scores(params string[] packs)
    {
        var layout = ReadPack(packs).HighScores;

        // HIGHLIGHT_TEXT_COLOR is 0x59 (89), the rows HIGHLIGHT-1 (88)
        Assert.That(layout is { RefuseInDebug: true, RefuseSound: "bs/noway", BigScore: 9999999, BigScoreColor: "90", Color: "88" });
    }

    [TestCase("wolf3d")]
    [TestCase("wolf3d", "spear")]
    [Category("Content")]
    public void Wolf3D_And_Spear_Do_Neither(params string[] packs)
    {
        var layout = ReadPack(packs).HighScores;

        Assert.That(layout.RefuseInDebug, Is.False);
        Assert.That(layout.BigScore, Is.Null);
    }
}
