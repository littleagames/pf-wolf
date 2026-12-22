using PFWolf.Entities.Actors;
using PFWolf.Enums;

namespace PFWolf.Tests;

public class PickupsTests
{
    private const string Yaml = """
        Inventory:
          properties:
            "inventory.amount": 1
            "inventory.maxamount": 1
        Health:
          parent: Inventory
          properties:
            "inventory.maxamount": 0
        Medikit:
          parent: Health
          properties:
            "inventory.amount": 25
        RandomKit:
          parent: Health
          properties:
            "inventory.amount": 4
            "inventory.randomamount": [1, 8]
        CustomInventory:
          parent: Inventory
        Cross:
          parent: CustomInventory
          flags: [COUNTITEM]
        Clue:
          parent: CustomInventory
          flags: [INVENTORY.ALWAYSPICKUP]
          properties:
            "inventory.amount": 0
        Ammo:
          parent: Inventory
        Weapon:
          parent: Inventory
        Knife:
          parent: Weapon
          properties:
            "weapon.uncounted": true
        Pistol:
          parent: Weapon
        Clip:
          parent: Ammo
          properties:
            "inventory.maxamount": 99
        RifleMag:
          parent: Ammo
          properties:
            "inventory.maxamount": 5
        Rifle:
          parent: Weapon
          properties:
            "weapon.ammotype1": Clip
            "weapon.ammouse1": 1
            "weapon.ammogive1": 8
            "weapon.magazine": RifleMag
        Shotgun:
          parent: Weapon
          flags: [INVENTORY.ALWAYSPICKUP]
        OfficerCap:
          parent: CustomInventory
          properties:
            "inventory.restrictedto": [Officer]
        Emblem:
          parent: CustomInventory
        LifeToken:
          parent: CustomInventory
          states:
            Pickup:
              - sprite: TNT1
                frames: [A]
                tics-per-frame: 0
        Player:
          properties:
            "player.maxhealth": 100
        Officer:
          parent: Player
        """;

    private sealed class Rig
    {
        public readonly GameSession Session = new();
        public readonly InventoryManager Inventory = new(ActorDefs.Metadata(Yaml));
        public readonly MapManager Map;
        public readonly Pickups Pickups;
        public bool HasWeapon, ItemRespawn;
        public bool Died { get => Session.PlayState == PlayState.Died; set => Session.PlayState = value ? PlayState.Died : PlayState.StillPlaying; }
        public readonly List<string> Sounds = [];
        public readonly List<Inventory> Respawning = [];
        public Func<Inventory, bool>? MayTake;
        public readonly List<(string Item, int? Amount)> PickedUp = [];
        public Assets.WeaponLimitInfo Limit = new();

        public Rig()
        {
            Map = new(new Lazy<AssetManager>(() => throw new InvalidOperationException("no assets in this test")), null!, Session, null);
            // Acting as a second player: no pickup flash or message, which only the local player has
            Session.Players.Add(new Entities.PlayerState());
            Session.ActingChanged = p => Inventory.SetHolder(p.Items);
            Session.SetActing(Session.Players[1]);
            Session.PlayerState.PlayerClass = "Player";
            Session.PlayerState.Health = 50;

            var bar = new StatusBarDrawing(null!, null, null!, null!, Inventory, null!, null!, null!, Session,
                new Configuration.GameSettings(), new StatusBarHooks(map => map, (text, _, _) => [text]));
            var classes = new PlayerClassRules(null!, Inventory, Session);
            var weapons = new PlayerWeapons(Inventory, null!, bar, Session, new PlayerWeaponsHooks(_ => { }, Limit: () => Limit));
            var stats = new PlayerStats(null!, null!, null!, Inventory, bar, classes, weapons, Session,
                new Configuration.GameSettings(), new PlayerStatsHooks(() => 1, () => { }, _ => { }));
            Pickups = new Pickups(Map, null!, null!, classes, stats, weapons, Session,
                new PickupHooks(Sounds.Add, _ => HasWeapon, () => ItemRespawn, Respawning.Add,
                    MayTake: item => MayTake?.Invoke(item) ?? true, PickedUp: (item, amount) => PickedUp.Add((item.Name, amount))));
        }

        public string? InHand
        {
            get => Session.PlayerState.Weapon;
            set => Session.PlayerState.Weapon = Session.PlayerState.ChosenWeapon = value;
        }

        // An item lying on the level
        public Inventory Item(string name)
        {
            var item = (Inventory)Inventory.CreateActor(name)!;
            Map.GetActors().AddLast(item);
            return item;
        }

        public bool OnTheFloor(Inventory item) => Map.GetActors().Contains(item);
    }

    [Test]
    public void An_Item_Taken_Gives_What_It_Gives_And_Goes()
    {
        // Arrange
        var rig = new Rig();
        var medikit = rig.Item("Medikit");

        // Act
        rig.Pickups.GetBonus(medikit);

        // Assert
        Assert.That(rig.Session.PlayerState.Health, Is.EqualTo(75));
        Assert.That(rig.OnTheFloor(medikit), Is.False);
    }

    [Test]
    public void A_Pickup_Is_Told_With_What_It_Gave()
    {
        // Arrange
        var rig = new Rig();
        var medikit = rig.Item("Medikit");

        // Act
        rig.Pickups.GetBonus(medikit);

        // Assert
        Assert.That(rig.PickedUp, Is.EqualTo(new[] { ("Medikit", (int?)25) }));
    }

    [Test]
    public void One_A_Script_Refuses_Stays_And_Gives_Nothing()
    {
        // Arrange
        var rig = new Rig { MayTake = item => item.Name != "Medikit" };
        var medikit = rig.Item("Medikit");

        // Act
        rig.Pickups.GetBonus(medikit);

        // Assert
        Assert.That(rig.OnTheFloor(medikit), Is.True);
        Assert.That(rig.Session.PlayerState.Health, Is.EqualTo(50));
        Assert.That(rig.PickedUp, Is.Empty);
    }

    [Test]
    public void One_The_Player_Cant_Take_Isnt_Told_As_Taken()
    {
        // Arrange: health already full
        var rig = new Rig();
        rig.Session.PlayerState.Health = 100;

        // Act
        rig.Pickups.GetBonus(rig.Item("Medikit"));

        // Assert
        Assert.That(rig.PickedUp, Is.Empty);
    }

    [Test]
    public void A_Random_Amount_Is_Within_Its_Range_And_Varies()
    {
        // Arrange
        var rig = new Rig();
        var kit = rig.Item("RandomKit");

        // Act: a whole turn of the random table
        var amounts = Enumerable.Range(0, 256).Select(_ => rig.Pickups.PickupAmount(kit, 4)).ToList();

        // Assert: each of 1 to 8 comes up, and nothing else
        Assert.That(amounts.Distinct().Order(), Is.EqualTo(Enumerable.Range(1, 8)));
    }

    [Test]
    public void Without_A_Random_Amount_The_Amount_Is_Given()
    {
        var rig = new Rig();
        Assert.That(rig.Pickups.PickupAmount(rig.Item("Medikit"), 25), Is.EqualTo(25));
    }

    [Test]
    public void One_The_Player_Cant_Take_Stays()
    {
        // Arrange: health already full
        var rig = new Rig();
        rig.Session.PlayerState.Health = 100;
        var medikit = rig.Item("Medikit");

        // Act
        rig.Pickups.GetBonus(medikit);

        // Assert
        Assert.That(rig.OnTheFloor(medikit), Is.True);
    }

    [Test]
    public void One_For_Another_Class_Stays()
    {
        var rig = new Rig();
        var cap = rig.Item("OfficerCap");
        rig.Pickups.GetBonus(cap);
        Assert.That(rig.OnTheFloor(cap), Is.True);
    }

    [Test]
    public void An_Always_Pickup_Item_Goes_Even_When_It_Gives_Nothing()
    {
        var rig = new Rig();
        var clue = rig.Item("Clue");
        rig.Pickups.GetBonus(clue);
        Assert.That(rig.OnTheFloor(clue), Is.False);
    }

    [Test]
    public void A_Custom_Item_Without_A_Pickup_State_Is_Held()
    {
        // Arrange: the Hub Demo's emblems, which its vault door's locks: name
        var rig = new Rig();
        var emblem = rig.Item("Emblem");

        // Act
        rig.Pickups.GetBonus(emblem);

        // Assert
        Assert.That(rig.Inventory.GetCount("Emblem"), Is.EqualTo(1));
        Assert.That(rig.OnTheFloor(emblem), Is.False);
    }

    [Test]
    public void A_Custom_Item_Already_At_Its_Max_Is_Still_Taken()
    {
        // Arrange: one held already (maxamount 1)
        var rig = new Rig();
        rig.Pickups.GetBonus(rig.Item("Emblem"));
        var second = rig.Item("Emblem");

        // Act
        rig.Pickups.GetBonus(second);

        // Assert
        Assert.That(rig.Inventory.GetCount("Emblem"), Is.EqualTo(1));
        Assert.That(rig.OnTheFloor(second), Is.False);
    }

    [Test]
    public void A_Custom_Item_With_A_Pickup_State_Isnt_Held()
    {
        // Arrange: its Pickup state does what it does (the extra life's A_GiveExtraMan)
        var rig = new Rig();
        var token = rig.Item("LifeToken");

        // Act
        rig.Pickups.GetBonus(token);

        // Assert
        Assert.That(rig.Inventory.Has("LifeToken"), Is.False);
        Assert.That(rig.OnTheFloor(token), Is.False);
    }

    [Test]
    public void Treasure_Counts_Toward_The_Levels_Ratio()
    {
        var rig = new Rig();
        rig.Pickups.GetBonus(rig.Item("Cross"));
        Assert.That(rig.Session.GameState.TreasureCount, Is.EqualTo(1));
    }

    [Test]
    public void Nothing_Is_Picked_Up_The_Tic_The_Player_Dies()
    {
        // Arrange
        var rig = new Rig { Died = true };
        var medikit = rig.Item("Medikit");

        // Act
        rig.Pickups.GetBonus(medikit);

        // Assert
        Assert.That(rig.Session.PlayerState.Health, Is.EqualTo(50));
        Assert.That(rig.OnTheFloor(medikit), Is.True);
    }

    [Test]
    public void In_Deathmatch_A_Weapon_Stays_For_Everyone_Else()
    {
        // Arrange
        var rig = new Rig();
        rig.Session.SetGameMode(GameMode.Deathmatch);
        var pistol = rig.Item("Pistol");

        // Act
        rig.Pickups.GetBonus(pistol);

        // Assert
        Assert.That(rig.Inventory.Has("Pistol"), Is.True);
        Assert.That(rig.OnTheFloor(pistol), Is.True);
    }

    [Test]
    public void In_Deathmatch_A_Weapon_Already_Held_Isnt_Picked_Up_Again()
    {
        // Arrange
        var rig = new Rig { HasWeapon = true };
        rig.Session.SetGameMode(GameMode.Deathmatch);

        // Act
        rig.Pickups.GetBonus(rig.Item("Pistol"));

        // Assert
        Assert.That(rig.Inventory.Has("Pistol"), Is.False);
    }

    // Holding as many weapons as the limit allows (one, besides the knife)
    private static Rig FullRig(string held = "Pistol")
    {
        var rig = new Rig { Limit = new() { Count = 1 } };
        rig.Inventory.Give("Knife", 1);
        rig.Inventory.Give(held, 1);
        rig.InHand = held;
        return rig;
    }

    [Test]
    public void A_Weapon_There_Is_No_Room_For_Stays_Even_One_Always_Picked_Up()
    {
        // Arrange
        var rig = FullRig();
        var shotgun = rig.Item("Shotgun");

        // Act
        rig.Pickups.GetBonus(shotgun);

        // Assert
        Assert.That(rig.Inventory.Has("Shotgun"), Is.False);
        Assert.That(rig.OnTheFloor(shotgun), Is.True);
        Assert.That(rig.PickedUp, Is.Empty);
        Assert.That(rig.Pickups.WeaponWithoutRoom([rig.Item("Medikit"), shotgun]), Is.SameAs(shotgun));
    }

    [Test]
    public void A_Swap_Takes_The_Weapon_In_Hand_And_Gives_Up_The_Old_One()
    {
        // Arrange: the pistol has no Spawn state here, so it isn't left on the floor
        var rig = FullRig();
        var shotgun = rig.Item("Shotgun");

        // Act
        bool swapped = rig.Pickups.SwapWeapon((PFWolf.Entities.Actors.Weapon)shotgun);

        // Assert
        Assert.That(swapped, Is.True);
        Assert.That(rig.InHand, Is.EqualTo("Shotgun"));
        Assert.That(rig.Inventory.Has("Pistol"), Is.False);
        Assert.That(rig.Inventory.Has("Knife"), Is.True);
        Assert.That(rig.OnTheFloor(shotgun), Is.False);
        Assert.That(rig.PickedUp.Select(p => p.Item), Is.EqualTo(new[] { "Shotgun" }));
    }

    [Test]
    public void A_Weapon_Gone_In_A_Swap_Gives_Its_Loaded_Rounds_Back()
    {
        // Arrange
        var rig = FullRig("Rifle");
        rig.Inventory.Give("RifleMag", 3);
        rig.Inventory.Give("Clip", 10);

        // Act
        rig.Pickups.SwapWeapon((PFWolf.Entities.Actors.Weapon)rig.Item("Shotgun"));

        // Assert
        Assert.That(rig.Inventory.GetCount("RifleMag"), Is.Zero);
        Assert.That(rig.Inventory.GetCount("Clip"), Is.EqualTo(13));
    }

    [Test]
    public void A_Weapon_Put_Down_Gives_Only_The_Rounds_Left_In_It()
    {
        // Arrange: two loaded in the one put down; one from the map gives its 8
        var rig = new Rig();
        var dropped = rig.Item("Rifle");
        PlayerWeapons.SetDroppedRounds(dropped, 2);

        // Act
        rig.Pickups.GetBonus(dropped);

        // Assert
        Assert.That((rig.Inventory.GetCount("RifleMag"), rig.Inventory.GetCount("Clip")), Is.EqualTo((2, 0)));
        rig.Pickups.GetBonus(rig.Item("Rifle"));
        Assert.That((rig.Inventory.GetCount("RifleMag"), rig.Inventory.GetCount("Clip")), Is.EqualTo((2, 8)));
    }

    [Test]
    public void One_Put_Down_Empty_Gives_No_Ammo()
    {
        var rig = new Rig();
        var dropped = rig.Item("Rifle");
        PlayerWeapons.SetDroppedRounds(dropped, 0);
        rig.Pickups.GetBonus(dropped);
        Assert.That(rig.Inventory.Has("Rifle"), Is.True);
        Assert.That((rig.Inventory.GetCount("RifleMag"), rig.Inventory.GetCount("Clip")), Is.EqualTo((0, 0)));
    }

    [Test]
    public void Nothing_Is_Given_Up_For_A_Weapon_A_Script_Keeps()
    {
        // Arrange
        var rig = FullRig();
        rig.MayTake = _ => false;

        // Act / Assert
        Assert.That(rig.Pickups.SwapWeapon((PFWolf.Entities.Actors.Weapon)rig.Item("Shotgun")), Is.False);
        Assert.That(rig.Inventory.Has("Pistol"), Is.True);
        Assert.That(rig.InHand, Is.EqualTo("Pistol"));
    }

    [Test]
    public void In_Deathmatch_The_Weapon_Swapped_For_Stays_And_The_Old_One_Isnt_Left()
    {
        // Arrange
        var rig = FullRig();
        rig.Session.SetGameMode(GameMode.Deathmatch);
        var shotgun = rig.Item("Shotgun");

        // Act
        rig.Pickups.SwapWeapon((PFWolf.Entities.Actors.Weapon)shotgun);

        // Assert
        Assert.That(rig.Inventory.Has("Shotgun"), Is.True);
        Assert.That(rig.Map.GetActors(), Is.EqualTo(new[] { shotgun }));
    }

    [Test]
    public void In_Deathmatch_Other_Items_Come_Back_When_The_Rules_Say()
    {
        // Arrange
        var rig = new Rig { ItemRespawn = true };
        rig.Session.SetGameMode(GameMode.Deathmatch);
        var medikit = rig.Item("Medikit");

        // Act
        rig.Pickups.GetBonus(medikit);

        // Assert
        Assert.That(rig.Respawning, Is.EqualTo(new[] { medikit }));
        Assert.That(rig.OnTheFloor(medikit), Is.False);
    }
}
