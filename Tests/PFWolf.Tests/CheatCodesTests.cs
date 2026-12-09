using PFWolf.Assets;
using PFWolf.Loaders;
using PFWolf.Ui;

namespace PFWolf.Tests;

/// <summary>
/// The secret cheat codes in play (game-info cheats): Wolf3D's held MLI and BAT when unset,
/// Blake Stone's typed JAM then Enter (none in its shareware), and how typing one is matched.
/// </summary>
public class CheatCodesTests
{
    private static readonly ScanCodes[] Jam = [ScanCodes.J, ScanCodes.A, ScanCodes.M];

    [Test]
    public void JAM_Typed_Then_Enter_Is_The_Code()
    {
        var typed = new List<ScanCodes>();

        // Act: J, A, M over three frames (another key between them doesn't count), then Enter
        Assert.That(PlayKeys.TypedSequence(typed, Jam, [ScanCodes.J], false), Is.False);
        Assert.That(PlayKeys.TypedSequence(typed, Jam, [ScanCodes.W, ScanCodes.A], false), Is.False);
        Assert.That(PlayKeys.TypedSequence(typed, Jam, [ScanCodes.M], false), Is.False);
        var entered = PlayKeys.TypedSequence(typed, Jam, [], true);

        // Assert: and it starts over
        Assert.That(entered, Is.True);
        Assert.That(typed, Is.Empty);
        Assert.That(PlayKeys.TypedSequence(typed, Jam, [], true), Is.False);
    }

    [Test]
    public void The_Wrong_Order_Or_No_Enter_Is_Not()
    {
        var typed = new List<ScanCodes>();
        Assert.That(PlayKeys.TypedSequence(typed, Jam, [ScanCodes.M, ScanCodes.A, ScanCodes.J], true), Is.False);
        Assert.That(PlayKeys.TypedSequence(typed, Jam, [ScanCodes.A, ScanCodes.M], false), Is.False);
        // a key held down repeating counts once: J A A M is J A M
        Assert.That(PlayKeys.TypedSequence(typed, Jam, [ScanCodes.J, ScanCodes.A, ScanCodes.A, ScanCodes.M], true), Is.True);
    }

    [Test]
    public void Wolf3Ds_Codes_Are_MLI_And_BAT_Held()
    {
        Assert.That(PlayKeys.DefaultCheats.Select(cheat => string.Concat(cheat.Keys)), Is.EqualTo(new[] { "MLI", "BAT" }));
        Assert.That(PlayKeys.DefaultCheats.All(cheat => !cheat.Typed));
        var mli = PlayKeys.DefaultCheats[0];
        Assert.That(mli is { Heal: true, AllKeys: true, AllWeapons: true, Ammo: 99, ResetScore: true, KeepScoreInDebug: false, Time: 42000 });
    }

    [TestCase("wolf3d", "wolf3d", null)]
    [TestCase("spear", "spear", null)]
    [TestCase("blake", "blake-aog", "JAM")]
    [TestCase("planetstrike", "blake-ps", "JAM")]
    [TestCase("blake-shareware", "blake-shareware", "")]
    [Category("Content")]
    public void Each_Game_Has_Its_Own_Codes(string pack, string release, string? codes)
    {
        var cheats = new PfWolfPk3Loader([new DirectoryAssetSource(TestPaths.Pk3SourceFolder())], pack, release)
            .Load<GameInfoAsset>($"{pack}/game-info").Cheats;

        Assert.That(cheats == null ? null : string.Join(",", cheats.Select(cheat => string.Concat(cheat.Keys))), Is.EqualTo(codes));
        if (codes == "JAM")
            Assert.That(cheats![0] is { Typed: true, Heal: true, AllKeys: true, AllWeapons: true, ResetScore: true, KeepScoreInDebug: true, Time: 42000 });
    }
}
