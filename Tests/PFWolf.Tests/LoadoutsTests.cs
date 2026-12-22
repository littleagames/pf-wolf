using PFWolf.Assets;

namespace PFWolf.Tests;

/// <summary>The weapons a player picks to start with (game-info loadout, Gameplay/Loadouts.cs), and per-class limits</summary>
public class LoadoutsTests
{
    private const string Yaml = """
        Inventory:
          properties:
            "inventory.amount": 1
            "inventory.maxamount": 1
        Ammo:
          parent: Inventory
        Clip:
          parent: Ammo
          properties:
            "inventory.maxamount": 99
        ShotgunTube:
          parent: Ammo
          properties:
            "inventory.maxamount": 6
        Weapon:
          parent: Inventory
        WeaponGiver:
          parent: Weapon
        Knife:
          parent: Weapon
          properties:
            "weapon.uncounted": true
            "weapon.selectionorder": 3000
        Pistol:
          parent: Weapon
          properties:
            "weapon.selectionorder": 2000
            "inventory.icon": PISTPIC
        MachineGun:
          parent: Weapon
          properties:
            "weapon.selectionorder": 1500
        Shotgun:
          parent: Weapon
          properties:
            "tag": "Pump Gun"
            "weapon.selectionorder": 1000
            "weapon.ammotype1": Clip
            "weapon.ammouse1": 1
            "weapon.magazine": ShotgunTube
        Bazooka:
          parent: Weapon
          properties:
            "weapon.selectionorder": 2500
        Upgrade:
          parent: WeaponGiver
        Player:
          properties:
            "player.startitem": { Knife: 1, Pistol: 1, Clip: 8 }
        Medic:
          parent: Player
          properties:
            "player.weapons": [Knife, Pistol, Shotgun]
        Scout:
          parent: Player
          properties:
            "player.weaponlimit": 1
        Mule:
          parent: Player
          properties:
            "player.weaponlimit": 0
        """;

    private sealed class Rig
    {
        public readonly GameSession Session = new();
        public readonly InventoryManager Inventory = new(ActorDefs.Metadata(Yaml));
        public readonly PlayerWeapons Weapons;
        public readonly PlayerStats Stats;
        public readonly Loadouts Loadouts;
        public WeaponLimitInfo Limit = new() { Count = 2 };
        public LoadoutInfo Info = new()
        {
            Weapons = new()
            {
                ["Pistol"] = null, ["Shotgun"] = new() { Items = new() { ["ShotgunTube"] = 6 } }, ["MachineGun"] = new() { Name = "$TOMMY" }, ["Bazooka"] = new(),
            },
        };

        public Rig()
        {
            Session.ActingChanged = p => Inventory.SetHolder(p.Items);
            Session.Players.Add(new Entities.PlayerState { Number = 1 });
            Session.SetActing(Session.Players[1]);      // not the local player: no status bar to draw on
            Session.PlayerState.PlayerClass = "Player";
            var bar = new StatusBarDrawing(null!, null, null!, null!, Inventory, null!, null!, null!, Session,
                new Configuration.GameSettings(), new StatusBarHooks(map => map, (text, _, _) => [text]));
            var classes = new PlayerClassRules(null!, Inventory, Session);
            Weapons = new PlayerWeapons(Inventory, null!, bar, Session, new PlayerWeaponsHooks(_ => { }, Limit: () => Limit));
            Loadouts = new Loadouts(() => Info, Inventory, classes, Weapons);
            Stats = new PlayerStats(null!, null!, null!, Inventory, bar, classes, Weapons, Session,
                new Configuration.GameSettings(), new PlayerStatsHooks(() => 1, () => { }, _ => { }, GiveLoadout: Loadouts.Give));
        }

        public string[] Held => [.. Inventory.Items.Keys.Order(StringComparer.Ordinal)];
    }

    [Test]
    public void A_Class_Picks_As_Many_As_It_Can_Carry_From_The_Ones_It_Can_Use()
    {
        // Arrange
        var rig = new Rig();

        // Assert: the limit's two; the scout's own one; with no limit, one unless the loadout says
        Assert.That(rig.Loadouts.Needed("Player"), Is.EqualTo(2));
        Assert.That(rig.Loadouts.Choices("Medic"), Is.EqualTo(new[] { "Pistol", "Shotgun" }));
        Assert.That(rig.Loadouts.Needed("Scout"), Is.EqualTo(1));
        Assert.That(rig.Loadouts.Needed("Mule"), Is.EqualTo(1));
        rig.Info = rig.Info with { Count = 3 };
        Assert.That(rig.Loadouts.Needed("Mule"), Is.EqualTo(3));
        Assert.That(rig.Loadouts.Needed("Player"), Is.EqualTo(2), "never more than the limit");
    }

    [Test]
    public void With_No_Loadout_There_Is_Nothing_To_Pick()
    {
        var rig = new Rig { Info = new() };
        Assert.That(rig.Loadouts.Needed("Player"), Is.Zero);
        Assert.That(rig.Loadouts.FromText("Player", "Shotgun,Pistol"), Is.Null);
        Assert.That(rig.Loadouts.Combinations("Player"), Is.Empty);
    }

    [Test]
    public void One_That_Isnt_A_Weapon_To_Hold_Is_Left_Out()
    {
        var rig = new Rig { Info = new() { Weapons = new() { ["Clip"] = null, ["Nothing"] = null, ["Upgrade"] = null, ["Pistol"] = null } } };
        Assert.That(rig.Loadouts.Choices("Player"), Is.EqualTo(new[] { "Pistol" }));
    }

    [TestCase("Bazooka,shotgun", "Shotgun,Bazooka", Description = "in game-info's order, however they were sent")]
    [TestCase("Shotgun", "Pistol,Shotgun", Description = "too few: the first ones")]
    [TestCase("Shotgun,Shotgun", "Pistol,Shotgun", Description = "one twice")]
    [TestCase("Shotgun,Knife", "Pistol,Shotgun", Description = "one that isn't offered")]
    [TestCase("Pistol,Shotgun,Bazooka", "Pistol,Shotgun", Description = "too many")]
    [TestCase("", "Pistol,Shotgun")]
    [TestCase(null, "Pistol,Shotgun")]
    public void What_Another_Machine_Sent_Is_Checked(string? sent, string expected)
    {
        Assert.That(Loadouts.Join(new Rig().Loadouts.FromText("Player", sent)), Is.EqualTo(expected));
    }

    [Test]
    public void The_Lobby_Steps_Through_Every_Set_Once()
    {
        var sets = new Rig().Loadouts.Combinations("Player").Select(Loadouts.Join);
        Assert.That(sets, Is.EqualTo(new[]
        {
            "Pistol,Shotgun", "Pistol,MachineGun", "Pistol,Bazooka", "Shotgun,MachineGun", "Shotgun,Bazooka", "MachineGun,Bazooka",
        }));
    }

    [Test]
    public void Picks_Take_The_Place_Of_The_Starting_Weapons_But_Not_The_Knife()
    {
        // Arrange
        var rig = new Rig();
        rig.Session.PlayerState.Loadout = ["Shotgun", "Bazooka"];

        // Act: twice, as a new game and then a death
        rig.Stats.GiveStartingInventory();
        rig.Stats.GiveStartingInventory();

        // Assert
        Assert.That(rig.Held, Is.EqualTo(new[] { "Bazooka", "Clip", "Knife", "Shotgun", "ShotgunTube" }));
        Assert.That(rig.Inventory.GetCount("ShotgunTube"), Is.EqualTo(6));
        Assert.That(rig.Session.PlayerState.Weapon, Is.EqualTo("Shotgun"));
    }

    [Test]
    public void Without_Picks_The_Class_Starts_As_It_Ever_Did()
    {
        var rig = new Rig();
        rig.Stats.GiveStartingInventory();
        Assert.That(rig.Held, Is.EqualTo(new[] { "Clip", "Knife", "Pistol" }));
    }

    [Test]
    public void A_Part_In_The_Mode_Has_Its_Own_Weapons()
    {
        // Arrange: Prop Hunt's props and hunters
        var rig = new Rig();
        rig.Session.PlayerState.Loadout = ["Shotgun", "Bazooka"];
        rig.Session.PlayerState.RoleClass = "Medic";

        // Act
        rig.Stats.GiveStartingInventory();

        // Assert
        Assert.That(rig.Held, Is.EqualTo(new[] { "Clip", "Knife", "Pistol" }));
    }

    [Test]
    public void A_Weapons_Name_Is_The_Loadouts_Its_Tag_Or_Its_Class()
    {
        var rig = new Rig();
        Assert.That(rig.Loadouts.NameOf("MachineGun"), Is.EqualTo("$TOMMY"));
        Assert.That(rig.Loadouts.NameOf("Shotgun"), Is.EqualTo("Pump Gun"));
        rig.Info = new() { Weapons = new() { ["MachineGun"] = null } };
        Assert.That(rig.Loadouts.NameOf("MachineGun"), Is.EqualTo("Machine Gun"));
        Assert.That(rig.Loadouts.PictureOf("Pistol"), Is.EqualTo("PISTPIC"));
    }

    [Test]
    public void One_Pick_Too_Many_Puts_The_Oldest_Back()
    {
        List<string> picks = ["Pistol", "Shotgun"];
        NewGameMenu.TogglePick(picks, "Bazooka", 2);
        Assert.That(picks, Is.EqualTo(new[] { "Shotgun", "Bazooka" }));
        NewGameMenu.TogglePick(picks, "shotgun", 2);
        Assert.That(picks, Is.EqualTo(new[] { "Bazooka" }));
    }

    [TestCase("Player", 2)]
    [TestCase("Scout", 1)]
    [TestCase("Mule", 0)]
    public void A_Classs_Own_Limit_Comes_Before_The_Games(string playerClass, int limit)
    {
        // Arrange
        var rig = new Rig();
        rig.Session.PlayerState.PlayerClass = playerClass;

        // Assert
        Assert.That(rig.Weapons.LimitCount, Is.EqualTo(limit));
        Assert.That(rig.Weapons.HasLimit, Is.EqualTo(limit > 0));
    }

    [Test]
    public void Anyones_Limit_Counts_For_What_Enemies_Drop()
    {
        // Arrange: only one player is limited, and another acts
        var rig = new Rig { Limit = new() };
        Assert.That(rig.Weapons.AnyHasLimit, Is.False);
        rig.Session.Players[0].PlayerClass = "Scout";

        // Assert
        Assert.That(rig.Weapons.HasLimit, Is.False);
        Assert.That(rig.Weapons.AnyHasLimit, Is.True);
    }

    [Test]
    public void The_Drop_Key_Is_For_A_Counted_Weapon_That_Isnt_The_Last()
    {
        // Arrange: Weapons with a Spawn state to lie on the floor by
        var rig = new Rig();
        foreach (var weapon in new[] { "Knife", "Pistol" })
            rig.Inventory.Give(weapon, 1);

        // Assert: none of these can lie on the floor, and the knife's never dropped
        rig.Session.PlayerState.Weapon = "Pistol";
        Assert.That(rig.Weapons.WeaponToDrop(), Is.Null);
        rig.Session.PlayerState.Weapon = "Knife";
        Assert.That(rig.Weapons.WeaponToDrop(), Is.Null);
    }

    [Test]
    public void Taking_The_Weapon_In_Hand_Takes_Up_The_Best_One_Left()
    {
        // Arrange
        var rig = new Rig();
        rig.Session.PlayerState.Loadout = ["Shotgun", "MachineGun"];
        rig.Stats.GiveStartingInventory();

        // Act
        int taken = rig.Weapons.TakeItem("Shotgun", int.MaxValue);

        // Assert: its loaded shells with it
        Assert.That(taken, Is.EqualTo(1));
        Assert.That(rig.Held, Is.EqualTo(new[] { "Clip", "Knife", "MachineGun" }));
        Assert.That(rig.Session.PlayerState.Weapon, Is.EqualTo("MachineGun"));
        Assert.That(rig.Weapons.TakeItem("Clip", 3), Is.EqualTo(3));
        Assert.That(rig.Inventory.GetCount("Clip"), Is.EqualTo(5));
    }

    [Test]
    public void A_Picture_Shrunk_Keeps_The_Color_There_Is_Most_Of()
    {
        // Arrange: 4x2, see-through on the right but for one pixel
        byte[] pixels = [1, 2, 9, 9, 2, 2, 9, 5], mask = [1, 1, 0, 0, 1, 1, 0, 1];

        // Act
        var (small, smallMask, width, height) = GraphicManager.Shrink(pixels, mask, 4, 2, 2);

        // Assert
        Assert.That((width, height), Is.EqualTo((2, 1)));
        Assert.That(small[0], Is.EqualTo(2));
        Assert.That(smallMask, Is.EqualTo(new byte[] { 1, 0 }));
    }
}
