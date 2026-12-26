using PFWolf.Assets;
using PFWolf.Loaders;

namespace PFWolf.Tests;

/// <summary>
/// End of Destiny's own rules (game-info rules.enemy-space, chasers-sleep, items-stepped-on). They
/// play out in PlayerMovementTests, ScriptHookGameTests and PlayerViewTests.
/// </summary>
public class EnemyAndItemRulesTests
{
    [Test]
    public void Wolf3Ds_Way_Is_The_Default()
    {
        var rules = new GameInfoAsset().Rules;
        Assert.That((rules.EnemySpace, rules.ChasersSleep, rules.ItemsSteppedOn), Is.EqualTo((64, true, false)));

        var session = new GameSession();
        Assert.That((session.EnemySpace, session.ChasersSleep, session.ItemsSteppedOn), Is.EqualTo((64, true, false)));
    }

    [Test]
    public void Game_Info_Sets_Them()
    {
        var rules = YamlDataEntryLoader.Deserialize<GameInfoAsset>("rules:\n  enemy-space: 54\n  chasers-sleep: false\n  items-stepped-on: true\n").Rules;
        Assert.That((rules.EnemySpace, rules.ChasersSleep, rules.ItemsSteppedOn), Is.EqualTo((54, false, true)));
    }
}
