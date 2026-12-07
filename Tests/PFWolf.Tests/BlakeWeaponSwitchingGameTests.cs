using System.Text.RegularExpressions;

namespace PFWolf.Tests;

/// <summary>
/// Blake Stone's weapon changes (game-info weapon-switching), as bstone's: a weapon key says
/// whether its weapon can be used (CheckWeaponChange); an energy weapon left without the energy
/// for a shot goes back to the auto charge pistol as its attack ends, with a warning (T_Attack);
/// energy picked up then takes the weapon back in Planet Strike only (GiveAmmo); and a weapon
/// picked up is taken in hand when its slot is above the weapon in hand's (GiveWeapon). Played
/// headless on floor 1 (MAP02) with its enemies killed and the bonus message for that gone, in god
/// mode; `press` holds a control down, and a script prints each change of the weapon in hand.
/// Needs the Aliens of Gold and Planet Strike data files.
/// </summary>
[Category("GameData")]
public class BlakeWeaponSwitchingGameTests
{
    private const string Aog = "blake-aog", Ps = "blake-ps";

    [Test]
    public void A_Weapon_Key_Says_The_Weapon_Is_Ready()
    {
        // Act: the pistol's key, with the pistol in hand
        var output = Play(Aog, "press slot1; wait 10");

        // Assert
        Assert.That(Messages(output), Has.Some.EqualTo("SELECTED WEAPON ACTIVATED AND READY."));
    }

    [Test]
    public void A_Weapon_Key_Without_Its_Weapon_Says_It_Isnt_Available()
    {
        // Act: the rapid assault weapon's key, not having one
        var output = Play(Aog, "press slot3; wait 10");

        // Assert: and nothing changed hands
        Assert.That(Messages(output), Has.Some.EqualTo("SELECTED WEAPON NOT CURRENTLY AVAILABLE."));
        Assert.That(Switches(output), Is.Empty);
    }

    [TestCase(Aog)]
    [TestCase(Ps)]
    public void Firing_The_Energy_Out_Goes_Back_To_The_Pistol(string release)
    {
        // Act: the dual neutron disruptor, fired until the energy's all gone
        var output = Play(release, "give DualNeutronDisruptor; wait 10; press attack 2000; wait 2000");

        // Assert: taken up on pickup, then the pistol (not the best weapon left, as Wolf3D's way would)
        Assert.That(Switches(output), Is.EqualTo(new[]
        {
            "AutoChargePistol -> DualNeutronDisruptor",
            "DualNeutronDisruptor -> AutoChargePistol",
        }));
        Assert.That(Messages(output), Has.Some.EqualTo("WARNING: ENERGY PACK DEPLETED SWITCHING TO AUTOCHARGE PISTOL."));
    }

    [Test]
    public void Too_Little_Energy_For_A_Grenade_Goes_Back_To_The_Pistol()
    {
        // Act: the plasma discharge unit (4 a shot) fired until under 4 are left: the game's start
        // and the pickup make a multiple of 4, so one more unit leaves 1
        var output = Play(Aog, "give PlasmaDischargeUnit; give ChargeUnit 1; wait 10; press attack 2000; wait 2000");

        // Assert: some energy left, so it's the not-enough message
        Assert.That(Switches(output).Last(), Is.EqualTo("PlasmaDischargeUnit -> AutoChargePistol"));
        Assert.That(Messages(output), Has.Some.EqualTo("NOT ENOUGH ENERGY FOR SELECTED WEAPON SWITCHING TO AUTOCHARGE PISTOL."));
        Assert.That(Messages(output), Has.None.Contains("DEPLETED"));
    }

    // Aliens of Gold leaves the pistol in hand when energy's picked up; Planet Strike takes the
    // weapon picked back up
    [TestCase(Aog, false)]
    [TestCase(Ps, true)]
    public void Energy_Picked_Up_After_Falling_Back(string release, bool takenBack)
    {
        // Act
        var output = Play(release, "give DualNeutronDisruptor; wait 10; press attack 2000; wait 2000; " +
            "give ChargeUnit 10; wait 20");

        // Assert
        Assert.That(Switches(output).Last(), Is.EqualTo(takenBack
            ? "AutoChargePistol -> DualNeutronDisruptor"
            : "DualNeutronDisruptor -> AutoChargePistol"));
    }

    [Test]
    public void A_Weapon_Picked_Up_Above_The_One_In_Hand_Is_Taken_Up()
    {
        // Act: the pistol picked by its key over the dual neutron disruptor, then the slow fire
        // protector picked up: above the pistol, though not the best weapon held
        var output = Play(Aog, "give DualNeutronDisruptor; wait 10; press slot1; wait 10; give SlowFireProtector; wait 10");

        // Assert
        Assert.That(Switches(output), Is.EqualTo(new[]
        {
            "AutoChargePistol -> DualNeutronDisruptor",
            "DualNeutronDisruptor -> AutoChargePistol",
            "AutoChargePistol -> SlowFireProtector",
        }));
    }

    [Test]
    public void A_Weapon_Picked_Up_Below_The_One_In_Hand_Isnt()
    {
        // Act: the slow fire protector picked up with the dual neutron disruptor in hand
        var output = Play(Aog, "give DualNeutronDisruptor; wait 10; give SlowFireProtector; wait 10");

        // Assert
        Assert.That(Switches(output), Is.EqualTo(new[] { "AutoChargePistol -> DualNeutronDisruptor" }));
    }

    // The preamble: the floor's enemies killed, then their bonus message (which keeps others out
    // for 420 tics) left to run out; god mode; a script printing each weapon change
    private const string Preamble = "wait 5; killall; wait 450; god 1; " +
        "lua game.onweaponswitch(function(p, f, t) print('Switch ' .. f .. ' -> ' .. t) end); ";

    private static List<string> Play(string release, string commands)
    {
        var game = release == Ps ? "planetstrike" : "blake";
        var workFolder = Path.Combine(Path.GetTempPath(), "pfwolf-weaponswitch-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(workFolder);
        try
        {
            HeadlessGame.PrepareFolder(workFolder, release);
            var (exitCode, output) = HeadlessGame.Run(workFolder, game, Preamble + commands + "; quit",
                TimeSpan.FromMinutes(3), extraArgs: ["--warp", "MAP02", "--cheats"]);
            foreach (var line in output.Where(line => !line.StartsWith("Movie ")))
                TestContext.Out.WriteLine(line);
            Assert.That(exitCode, Is.Zero, string.Join(Environment.NewLine, output.TakeLast(30)));
            return output;
        }
        finally
        {
            try { Directory.Delete(workFolder, recursive: true); } catch (IOException) { }
        }
    }

    // The weapon changes the script printed, as "from -> to"
    private static List<string> Switches(List<string> output) =>
        [.. output.Where(line => line.StartsWith("Switch ")).Select(line => line["Switch ".Length..].Trim())];

    // The info area's messages as the console printed them, each one's lines run together
    private static List<string> Messages(List<string> output)
    {
        var text = string.Join("\n", output);
        return [.. new[]
            {
                "SELECTED WEAPON ACTIVATED AND READY.",
                "SELECTED WEAPON NOT CURRENTLY AVAILABLE.",
                "WARNING: ENERGY PACK DEPLETED SWITCHING TO AUTOCHARGE PISTOL.",
                "NOT ENOUGH ENERGY FOR SELECTED WEAPON SWITCHING TO AUTOCHARGE PISTOL.",
            }.Where(message => Regex.Replace(text, @"\s+", " ").Contains(message))];
    }
}
