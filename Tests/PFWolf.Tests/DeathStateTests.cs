using PFWolf.Entities.Actors;

namespace PFWolf.Tests;

/// <summary>Which death state a monster dies into (Monster.ChooseDeathState: DEATH STATES)</summary>
public class DeathStateTests
{
    private static readonly string[] AllStates = ["Spawn", "Death", "XDeath", "Death.Fire", "Death.Stealth"];
    private static readonly string[] NoTypes = [];

    private static string Choose(string? type, int blow, int healthLeft = -1, int gibDamage = 0, int gibHealth = -1,
        string[]? gibTypes = null, string[]? states = null) =>
        Monster.ChooseDeathState(states ?? AllStates, type, blow, healthLeft, gibDamage, gibHealth, gibTypes ?? NoTypes);

    [Test]
    public void A_Plain_Kill_Is_Death() =>
        Assert.That(Choose(null, 20), Is.EqualTo("Death"));

    [TestCase("Fire")]
    [TestCase("fire")]          // any case
    public void A_Damage_Type_With_Its_Own_State_Dies_That_Way(string type) =>
        Assert.That(Choose(type, 500, gibDamage: 100), Is.EqualTo("Death.Fire"));

    [Test]
    public void A_Damage_Type_Without_A_State_Dies_As_Usual() =>
        Assert.That(Choose("Melee", 20), Is.EqualTo("Death"));

    [TestCase(99, "Death")]
    [TestCase(100, "XDeath")]   // End of Destiny: over 99 gibs
    public void A_Big_Enough_Blow_Gibs(int blow, string state) =>
        Assert.That(Choose(null, blow, gibDamage: 100), Is.EqualTo(state));

    [Test]
    public void A_Stealth_Kill_Never_Gibs_When_The_Class_Has_A_Stealth_Death() =>
        Assert.That(Choose("Stealth", 1000, gibDamage: 100), Is.EqualTo("Death.Stealth"));

    [TestCase(-25, "Death")]
    [TestCase(-26, "XDeath")]   // Midnight Assault: below -25
    public void Health_Left_Far_Enough_Below_Nothing_Gibs(int healthLeft, string state) =>
        Assert.That(Choose("Explosive", 30, healthLeft, gibHealth: 25), Is.EqualTo(state));

    [TestCase("Explosive", "XDeath")]
    [TestCase("Bullet", "Death")]
    [TestCase(null, "Death")]
    public void Gib_Types_Limit_What_Gibs(string? type, string state) =>
        Assert.That(Choose(type, 30, -100, gibHealth: 25, gibTypes: ["explosive"]), Is.EqualTo(state));

    [Test]
    public void A_Class_Without_XDeath_Dies_As_Usual() =>
        Assert.That(Choose(null, 1000, gibDamage: 100, states: ["Spawn", "Death"]), Is.EqualTo("Death"));

    [Test]
    public void No_Gib_Settings_Never_Gib() =>
        Assert.That(Choose(null, 1000, -1000), Is.EqualTo("Death"));

    // HITS FROM BEHIND: the flamethrower trooper's tank
    private static readonly string[] FlameStates = ["Spawn", "Death", "XDeath", "BackDeath", "Death.Stealth"];

    private static string ChooseFrom(bool fromBehind, string? type = null, int blow = 20, int gibDamage = 0) =>
        Monster.ChooseDeathState(FlameStates, type, blow, -1, gibDamage, -1, NoTypes, fromBehind);

    [Test]
    public void Killed_From_Behind_It_Dies_Its_Back_Death() =>
        Assert.That(ChooseFrom(true), Is.EqualTo("BackDeath"));

    [Test]
    public void Killed_From_The_Front_It_Dies_As_Usual() =>
        Assert.That(ChooseFrom(false), Is.EqualTo("Death"));

    [Test]
    public void A_Back_Death_Comes_Before_Gibbing() =>
        Assert.That(ChooseFrom(true, blow: 500, gibDamage: 100), Is.EqualTo("BackDeath"));

    [Test]
    public void A_Damage_Type_With_Its_Own_State_Comes_Before_A_Back_Death() =>
        Assert.That(ChooseFrom(true, "Stealth"), Is.EqualTo("Death.Stealth"));

    [Test]
    public void From_Behind_Without_A_Back_Death_Dies_As_Usual() =>
        Assert.That(Monster.ChooseDeathState(AllStates, null, 20, -1, 0, -1, NoTypes, fromBehind: true), Is.EqualTo("Death"));

    // Facing east (0); the attacker 2 tiles off at some bearing (degrees, 90 north: y goes down the map)
    [TestCase(180, 60, true)]       // straight behind
    [TestCase(239, 60, true)]       // just inside the edge
    [TestCase(121, 60, true)]
    [TestCase(250, 60, false)]
    [TestCase(90, 60, false)]       // beside it
    [TestCase(0, 60, false)]        // in front
    [TestCase(90, 90, true)]        // a wider back.angle takes in its side
    public void Behind_Is_Within_Its_Back_Angle_Of_Straight_Behind(int bearing, int halfAngle, bool behind)
    {
        int x = 0x100000, y = 0x100000;
        int fromX = x + (int)Math.Round(Math.Cos(bearing * Math.PI / 180) * 0x20000);
        int fromY = y - (int)Math.Round(Math.Sin(bearing * Math.PI / 180) * 0x20000);

        Assert.That(Monster.IsBehind(0, x, y, fromX, fromY, halfAngle), Is.EqualTo(behind));
    }

    [Test]
    public void Behind_Follows_The_Way_It_Faces()
    {
        // Facing north (90): someone due south (further down the map) is behind it
        Assert.That(Monster.IsBehind(90, 0x100000, 0x100000, 0x100000, 0x120000, 60), Is.True);
        Assert.That(Monster.IsBehind(90, 0x100000, 0x100000, 0x100000, 0x0E0000, 60), Is.False);
    }
}
