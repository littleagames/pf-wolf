using PFWolf.Assets;
using PFWolf.Entities.Actors;
using PFWolf.Enums;
using PFWolf.Managers;

namespace PFWolf.Tests;

/// <summary>
/// A weapon's layers (A_Overlay and the rest, Gameplay/WeaponLayers.cs): put on, moved between
/// states, run beside the weapon each tic, and kept by a save. Drawn: SpriteDrawing.LayerPixels
/// here, and turned round in HiResSpriteDrawingTests.
/// </summary>
public class WeaponLayersTests
{
    // Twins fires its right gun, then starts the left one's shot (layer 2) six tics later, as the
    // Vehicles Demo's mech does. The test actions only write down who ran them.
    private const string Yaml = """
        Inventory:
          properties:
            "inventory.amount": 1
            "inventory.maxamount": 1
        Weapon:
          parent: Inventory
        Pistol:
          parent: Weapon
          states:
            Ready:
              - sprite: PISG
                frames: [A]
                tics-per-frame: 1
                next-state: Ready
            Fire:
              - sprite: PISG
                frames: [B]
                tics-per-frame: 6
                next-state: Ready
        Twins:
          parent: Weapon
          states:
            Ready:
              - sprite: CHGG
                frames: [A]
                tics-per-frame: 1
                next-state: Ready
            Fire:
              - sprite: CHGG
                frames: [C]
                tics-per-frame: 6
                action: TestLayer_Shot
              - sprite: CHGG
                frames: [B]
                tics-per-frame: 0
                action: TestLayer_StartLeft
              - sprite: CHGG
                frames: [B]
                tics-per-frame: 6
                next-state: Fire
            LeftReady:
              - sprite: CHGG
                frames: [A]
                tics-per-frame: -1
            LeftShot:
              - sprite: CHGG
                frames: [C]
                tics-per-frame: 6
                action: TestLayer_Shot
              - sprite: CHGG
                frames: [B]
                tics-per-frame: 20
                next-state: LeftReady
            LeftGone:
              - sprite: CHGG
                frames: [B]
                tics-per-frame: 1
                action: TestLayer_TakeOff
                next-state: LeftReady
        """;

    private GameSession _session = null!;
    private WeaponInHand _hand = null!;
    private InventoryManager _inventory = null!;
    private readonly List<(int Tic, bool Left)> _shots = [];
    private int _tic;

    [SetUp]
    public void TakeUpTheTwins()
    {
        _session = new GameSession { Tics = 1 };
        _inventory = new InventoryManager(ActorDefs.Metadata(Yaml));
        _inventory.SetHolder(_session.PlayerState.Items);
        _inventory.Give("Twins", 1);
        _inventory.Give("Pistol", 1);
        var bar = new StatusBarDrawing(null!, null, null!, null!, _inventory, null!, null!, null!, _session,
            new Configuration.GameSettings(), new StatusBarHooks(map => map, (text, _, _) => [text]));
        var weapons = new PlayerWeapons(_inventory, null!, bar, _session, new PlayerWeaponsHooks(_ => { }));
        var map = new MapManager(new Lazy<AssetManager>(() => throw new InvalidOperationException("no assets in this test")), null!, _session, null);
        _hand = new WeaponInHand(_inventory, map, _session, weapons, null!, () => { });
        _shots.Clear();
        _tic = 0;
        ActorActionRegistry.Register("TestLayer_Shot", (Entities.Actors.Actor gun) => _shots.Add((_tic, gun != Weapon)));
        ActorActionRegistry.Register("TestLayer_StartLeft", (Entities.Actors.Actor gun) => _hand.Overlay(gun, ["2", "LeftShot"]));
        ActorActionRegistry.Register("TestLayer_TakeOff", (Entities.Actors.Actor gun) => _hand.Overlay(gun, ["2"]));
        PickUp("Twins");
    }

    private Entities.Actors.Actor Weapon => _session.PlayerState.WeaponSprite!;

    private void PickUp(string weapon)
    {
        _session.PlayerState.Weapon = _session.PlayerState.ChosenWeapon = weapon;
        _hand.SyncWeaponSprite();
    }

    private WeaponLayer? Layer(int number) => Weapon.Layers?.Find(number);

    // So many tics, the game running so many of them at a time
    private void Tick(int tics, int atATime = 1)
    {
        _session.Tics = (uint)atATime;
        for (int i = 0; i < tics; i += atATime)
        {
            _tic += atATime;
            _hand.TickWeapon();
        }
    }

    [Test]
    public void A_Layer_Plays_Its_State_And_A_Second_Overlay_Moves_It_There_In_Its_Place()
    {
        // Act
        _hand.Overlay(Weapon, ["2", "LeftReady"]);
        _hand.OverlayOffset(Weapon, ["2", "-20", "3.5"]);
        _hand.OverlayFlags(Weapon, ["2", "mirror"]);
        var layer = Layer(2)!;
        _hand.Overlay(Weapon, ["2", "LeftShot"]);

        // Assert: the same layer, still where it was put
        Assert.That(Layer(2), Is.SameAs(layer));
        Assert.That(layer.Sprite.CurrentState!.StateName, Is.EqualTo("LeftShot"));
        Assert.That((layer.X, layer.Y, layer.Mirror), Is.EqualTo((-20.0, 3.5, true)));
        Assert.That(Weapon.CurrentState!.StateName, Is.EqualTo("Ready"), "the weapon's left alone");
    }

    [Test]
    public void Keep_Leaves_A_Layer_Thats_There_And_Puts_On_One_That_Isnt()
    {
        // Act
        _hand.Overlay(Weapon, ["2", "LeftShot", "keep"]);
        _hand.Overlay(Weapon, ["2", "LeftReady", "keep"]);

        // Assert
        Assert.That(Layer(2)!.Sprite.CurrentState!.StateName, Is.EqualTo("LeftShot"));
    }

    [Test]
    public void Layers_Are_Kept_In_Order_And_Cleared_By_Number()
    {
        // Arrange
        foreach (var number in new[] { "5", "-3", "2", "9" })
            _hand.Overlay(Weapon, [number, "LeftReady"]);
        int[] Numbers() => [.. Weapon.Layers!.All.Select(layer => layer.Number)];
        Assert.That(Numbers(), Is.EqualTo(new[] { -3, 2, 5, 9 }));

        // Act / Assert: with no state, one; a range; then all
        _hand.Overlay(Weapon, ["9"]);
        Assert.That(Numbers(), Is.EqualTo(new[] { -3, 2, 5 }));
        _hand.ClearOverlays(Weapon, ["-3", "2"]);
        Assert.That(Numbers(), Is.EqualTo(new[] { 5 }));
        _hand.ClearOverlays(Weapon, []);
        Assert.That(Numbers(), Is.Empty);
        Assert.That(Weapon.IsRemoved, Is.False);
    }

    [Test]
    public void Layer_1_Is_The_Weapon_Itself()
    {
        // Act
        _hand.OverlayOffset(Weapon, ["1", "20"]);
        _hand.OverlayOffset(Weapon, ["1", "1", "2", "add"]);
        _hand.OverlayFlags(Weapon, ["1", "nobob"]);
        _hand.Overlay(Weapon, ["1"]);           // it can't be taken off
        _hand.Overlay(Weapon, ["1", "Fire"]);

        // Assert
        var main = Weapon.Layers!.Main;
        Assert.That((main.X, main.Y, main.NoBob), Is.EqualTo((21.0, 2.0, true)));
        Assert.That(Weapon.Layers.All, Is.Empty);
        Assert.That(Weapon.CurrentState!.StateName, Is.EqualTo("Fire"));

        _hand.OverlayFlags(Weapon, ["1", "nobob", "off"]);
        Assert.That(main.NoBob, Is.False);
    }

    [Test]
    public void A_State_Or_Number_That_Isnt_There_Does_Nothing()
    {
        // Act
        _hand.Overlay(Weapon, ["2", "NoSuch"]);
        _hand.Overlay(Weapon, ["left", "LeftReady"]);
        _hand.Overlay(Weapon, []);
        _hand.OverlayOffset(Weapon, ["7", "10"]);
        _hand.OverlayFlags(Weapon, ["7", "mirror"]);

        // Assert
        Assert.That(Weapon.Layers?.All ?? [], Is.Empty);
    }

    [TestCase(1)]
    [TestCase(2)]
    [TestCase(3)]
    [TestCase(4)]
    [TestCase(5)]
    public void Two_Guns_Fire_In_Turn_However_Many_Tics_Go_By_At_Once(int atATime)
    {
        // Arrange
        WeaponInHand.JumpWeaponState(Weapon, "Fire");

        // Act
        Tick(60, atATime);

        // Assert: a shot every 6 tics, a side at a time, each in the frame its tic falls in
        int Seen(int tic) => (tic + atATime - 1) / atATime * atATime;
        var expected = Enumerable.Range(1, 10).Select(n => (Seen(n * 6), n % 2 == 0)).Where(shot => shot.Item1 <= 60);
        Assert.That(_shots, Is.EqualTo(expected));
    }

    [Test]
    public void A_Layer_Can_Take_Itself_Off()
    {
        // Arrange
        _hand.Overlay(Weapon, ["2", "LeftGone"]);

        // Act: its frame ends the tic after it was put on
        Tick(2);

        // Assert
        Assert.That(Layer(2), Is.Null);
    }

    [Test]
    public void Another_Weapon_Starts_With_No_Layers()
    {
        // Arrange
        _hand.Overlay(Weapon, ["2", "LeftReady"]);
        var layer = Layer(2)!.Sprite;

        // Act
        PickUp("Pistol");

        // Assert: and the old one's can't put any on it
        _hand.Overlay(layer, ["3", "Fire"]);
        Assert.That(Weapon.Name, Is.EqualTo("Pistol"));
        Assert.That(Weapon.Layers, Is.Null);
    }

    [Test]
    public void The_Weapons_Own_Actions_Do_Nothing_On_A_Layer()
    {
        // Arrange
        _hand.Overlay(Weapon, ["2", "LeftReady"]);
        var layer = Layer(2)!.Sprite;
        _session.PlayerInput.SetPressed(ButtonType.Attack, true);

        // Act
        _hand.WeaponReady(layer);
        _hand.Lower(layer, []);
        _hand.Raise(layer, []);

        // Assert: still where it was, and the press is there for the weapon
        Assert.That(layer.CurrentState!.StateName, Is.EqualTo("LeftReady"));
        Assert.That(_session.PlayerState.WeaponLowered, Is.Zero);
        Assert.That(_session.PlayerInput.IsFreshPress(ButtonType.Attack), Is.True);
    }

    [Test]
    public void ReFire_Sends_A_Layer_To_Its_Own_State_While_Fire_Is_Held()
    {
        // Arrange
        _hand.Overlay(Weapon, ["2", "LeftReady"]);
        var layer = Layer(2)!.Sprite;

        // Act / Assert
        _hand.ReFire(layer, ["LeftShot"]);
        Assert.That(layer.CurrentState!.StateName, Is.EqualTo("LeftReady"), "fire's up");
        _session.PlayerInput.SetPressed(ButtonType.Attack, true);
        _hand.ReFire(layer, ["LeftShot"]);
        Assert.That(layer.CurrentState!.StateName, Is.EqualTo("LeftShot"));
        Assert.That(Weapon.CurrentState!.StateName, Is.EqualTo("Ready"));
    }

    [Test]
    public void A_Layer_Holds_Its_Fire_While_Firings_Off_Or_The_Weapons_Changing()
    {
        // Arrange
        _hand.Overlay(Weapon, ["2", "LeftReady"]);
        var layer = Layer(2)!.Sprite;
        Assert.That(WeaponInHand.LayerHoldsFire(layer, _session), Is.False);

        // Act / Assert
        _session.NoShots = true;
        Assert.That(WeaponInHand.LayerHoldsFire(layer, _session), Is.True);
        Assert.That(WeaponInHand.LayerHoldsFire(Weapon, _session), Is.False, "the weapon has its own checks");
        _session.NoShots = false;
        _session.PlayerState.Weapon = "Pistol";
        Assert.That(WeaponInHand.LayerHoldsFire(layer, _session), Is.True);
    }

    [Test]
    public void A_Save_Keeps_The_Layers_Where_They_Were()
    {
        // Arrange: the left gun two tics into its shot, a layer behind, and the weapon off to the right
        _hand.Overlay(Weapon, ["-1", "LeftReady"]);
        _hand.Overlay(Weapon, ["2", "LeftShot"]);
        _hand.OverlayOffset(Weapon, ["1", "20"]);
        _hand.OverlayOffset(Weapon, ["2", "-20", "1"]);
        _hand.OverlayFlags(Weapon, ["2", "mirror"]);
        _hand.OverlayFlags(Weapon, ["2", "nolower"]);
        Tick(3);
        int left = Layer(2)!.Sprite.TicCount;

        // Act
        using var stream = new MemoryStream();
        SavedWeaponLayers.Write(new BinaryWriter(stream), Weapon);
        stream.Position = 0;
        var saved = SavedWeaponLayers.Read(new BinaryReader(stream));
        var weapon = _inventory.CreateActor("Twins")!;
        saved!.ApplyTo(weapon, _inventory.CreateActor);

        // Assert
        Assert.That(stream.Position, Is.EqualTo(stream.Length));
        Assert.That(weapon.Layers!.Main.X, Is.EqualTo(20));
        Assert.That(weapon.Layers.All.Select(layer => layer.Number), Is.EqualTo(new[] { -1, 2 }));
        var read = weapon.Layers.Find(2)!;
        Assert.That((read.X, read.Y, read.Mirror, read.NoBob, read.NoLower), Is.EqualTo((-20.0, 1.0, true, false, true)));
        Assert.That((read.Sprite.CurrentState!.StateName, (int)read.Sprite.TicCount), Is.EqualTo(("LeftShot", left)));
        Assert.That(left, Is.InRange(1, 5));
    }

    [Test]
    public void A_Weapon_With_No_Layers_Saves_None_And_A_Bad_Count_Is_Refused()
    {
        // Arrange
        using var none = new MemoryStream();
        SavedWeaponLayers.Write(new BinaryWriter(none), Weapon);
        none.Position = 0;
        using var bad = new MemoryStream();
        var writer = new BinaryWriter(bad);
        writer.Write(true);
        new LayerPlacement().Write(writer);
        writer.Write(-1);
        bad.Position = 0;

        // Assert
        Assert.That(SavedWeaponLayers.Read(new BinaryReader(none)), Is.Null);
        Assert.Throws<InvalidDataException>(() => SavedWeaponLayers.Read(new BinaryReader(bad)));
    }

    [TestCase(20, 64, 20)]
    [TestCase(-20, 160, -50)]
    [TestCase(1, 32, 0)]        // half a pixel, to the even one
    [TestCase(1e300, 64, 4096)]
    public void A_Layers_Distance_Is_In_The_Weapons_Texels(double texels, int height, int pixels) =>
        Assert.That(SpriteDrawing.LayerPixels(texels, height), Is.EqualTo(pixels));
}
