using PFWolf.Assets;
using PFWolf.Loaders;
using PFWolf.Ui;

namespace PFWolf.Tests;

/// <summary>
/// statusbar.yaml info-area idle-goals: the first whose floors and item fit is added after the
/// idle text while the next floor is shut (Planet Strike's DisplayNoMoMsgs lines)
/// </summary>
public class StatusBarIdleGoalTests
{
    private static readonly List<StatusBarIdleGoal> PlanetStrike =
    [
        new() { Text = "GOLDFIRE", Floors = [19] },
        new() { Text = "", Floors = [20, 21, 22, 23] },
        new() { Text = "CUBE", Item = "PlasmaDetonator" },
        new() { Text = "DETONATOR" },
    ];

    [TestCase(0, false, "DETONATOR")]
    [TestCase(0, true, "CUBE")]
    [TestCase(19, true, "GOLDFIRE")]
    [TestCase(21, true, "")]
    [TestCase(24, false, "DETONATOR")]
    public void The_First_Goal_That_Fits_Is_Shown(int floor, bool holdsDetonator, string expected)
    {
        Assert.That(StatusBarDrawing.IdleGoal(PlanetStrike, floor, item => holdsDetonator && item == "PlasmaDetonator"), Is.EqualTo(expected));
    }

    [Test]
    public void None_Fits_None_Is_Shown()
    {
        Assert.That(StatusBarDrawing.IdleGoal([new() { Text = "X", Floors = [3] }], 2, _ => true), Is.Null);
    }

    [Test]
    public void Planet_Strikes_Status_Bar_Has_Them_And_Aliens_Of_Golds_Has_None()
    {
        var source = new DirectoryAssetSource(TestPaths.Pk3SourceFolder());
        var ps = new PfWolfPk3Loader([source], "planetstrike", "blake-ps").Load<StatusBarAsset>("planetstrike/statusbar").Get("info-area")!;
        var aog = new PfWolfPk3Loader([source], "blake", "blake-aog").Load<StatusBarAsset>("blake/statusbar").Get("info-area")!;

        Assert.That(ps.IdleGoals.Select(goal => goal.Text), Is.EqualTo(new[] { "$PS_GOAL_GOLDFIRE", "", "$PS_GOAL_CUBE", "$PS_GOAL_DETONATOR" }));
        Assert.That(ps.IdleGoals[0].Floors, Is.EqualTo(new[] { 19 }));
        Assert.That(ps.IdleGoals[2].Item, Is.EqualTo("PlasmaDetonator"));
        Assert.That(ps.IdleText, Is.EqualTo("$BS_NOMESSAGES"));
        Assert.That(aog.IdleGoals, Is.Empty);
    }
}
