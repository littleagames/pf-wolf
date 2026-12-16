namespace PFWolf.Tests;

public class PowerupsTests
{
    private const string Yaml = """
        Inventory: {}
        Weapon:
          parent: Inventory
        Knife:
          parent: Weapon
        Powerup:
          parent: Inventory
          properties:
            "inventory.maxamount": 1000000
            "powerup.duration": 2100
        GodArtifact:
          parent: Powerup
          properties:
            "powerup.invulnerable": true
            "powerup.face": [GODMODEFACE1, GODMODEFACE2, GODMODEFACE3]
        KnifeFury:
          parent: Powerup
          properties:
            "powerup.weapon": Knife
            "powerup.weaponkills": true
            "powerup.face": GOTGATLINGPIC
        Morphine:
          parent: Powerup
          properties:
            "powerup.damagefactor": 0.5
        Painkiller:
          parent: Powerup
          properties:
            "powerup.damagefactor": "0.5"
        NightEyes:
          parent: Powerup
          properties:
            "powerup.nightvision": true
        Focus:
          parent: Powerup
          properties:
            "powerup.timescale": 0.5
        DeepFocus:
          parent: Powerup
          properties:
            "powerup.timescale": 0.25
        """;

    private InventoryManager _inventory = null!;

    [SetUp]
    public void Make() => _inventory = new InventoryManager(ActorDefs.Metadata(Yaml));

    [Test]
    public void Nothing_Runs_Until_One_Is_Held()
    {
        Assert.That(Powerups.Running(_inventory), Is.Empty);
        Assert.That(Powerups.Invulnerable(_inventory), Is.False);
        Assert.That(Powerups.Face(_inventory, 0), Is.Null);
        Assert.That(Powerups.HoldsAWeapon(_inventory), Is.False);
    }

    [Test]
    public void God_Mode_Makes_The_Player_Unhurt_With_Its_Own_Face()
    {
        // Act: picked up twice, the time adds up
        _inventory.Give("GodArtifact", 2100);
        _inventory.Give("GodArtifact", 2100);

        // Assert
        Assert.That(_inventory.GetCount("GodArtifact"), Is.EqualTo(4200));
        Assert.That(Powerups.Invulnerable(_inventory), Is.True);
        Assert.That(Powerups.Face(_inventory, 1), Is.EqualTo("GODMODEFACE2"));
    }

    [Test]
    public void Knife_Fury_Holds_The_Knife()
    {
        _inventory.Give("KnifeFury", 2100);

        Assert.That(Powerups.HoldsAWeapon(_inventory), Is.True);
        Assert.That(Powerups.ForWeapon(_inventory, "Knife"), Is.EqualTo("KnifeFury"));
        Assert.That(Powerups.ForWeapon(_inventory, "Pistol"), Is.Null);
        Assert.That(Powerups.Flag(_inventory, "KnifeFury", "powerup.weaponkills"), Is.True);
        Assert.That(Powerups.Invulnerable(_inventory), Is.False);
        Assert.That(Powerups.Face(_inventory, 2), Is.EqualTo("GOTGATLINGPIC"));
    }

    [Test]
    public void Morphine_Halves_The_Hurt_And_Two_Multiply()
    {
        Assert.That(Powerups.DamageFactor(_inventory), Is.EqualTo(1.0));

        _inventory.Give("Morphine", 1400);
        Assert.That(Powerups.DamageFactor(_inventory), Is.EqualTo(0.5));

        _inventory.Give("Painkiller", 1400);        // a quoted number reads the same
        Assert.That(Powerups.DamageFactor(_inventory), Is.EqualTo(0.25));
    }

    [Test]
    public void Night_Eyes_Is_Night_Vision()
    {
        Assert.That(Powerups.NightVision(_inventory), Is.Null);

        _inventory.Give("NightEyes", 3150);

        Assert.That(Powerups.NightVision(_inventory), Is.EqualTo("NightEyes"));
    }

    [Test]
    public void Night_Vision_Maps_Every_Color_To_A_Brighter_Shade_Of_The_Tint()
    {
        // Arrange: a grey ramp, and nearest-color that only says which color it was asked for
        var palette = Enumerable.Range(0, 256).Select(i => ((byte)i, (byte)i, (byte)i)).ToArray();
        var asked = new List<(byte R, byte G, byte B)>();
        byte Closest(byte r, byte g, byte b) { asked.Add((r, g, b)); return (byte)(asked.Count - 1); }

        // Act
        var remap = Powerups.NightVisionRemap(Closest, palette, (0, 255, 0));

        // Assert: black still shows, dimly green; white is the tint; nothing's red or blue
        Assert.That(remap, Has.Length.EqualTo(256));
        Assert.That(asked[0], Is.EqualTo(((byte)0, (byte)48, (byte)0)));
        Assert.That(asked[255], Is.EqualTo(((byte)0, (byte)255, (byte)0)));
        Assert.That(asked.All(c => c.R == 0 && c.B == 0), Is.True);
        Assert.That(asked.Zip(asked.Skip(1)).All(p => p.Second.G >= p.First.G), Is.True);
    }

    [Test]
    public void Focus_Slows_The_World_And_The_Slowest_Counts()
    {
        Assert.That(Powerups.TimeScale256(_inventory), Is.EqualTo(256));

        _inventory.Give("Focus", 560);
        Assert.That(Powerups.TimeScale256(_inventory), Is.EqualTo(128));

        _inventory.Give("DeepFocus", 560);
        Assert.That(Powerups.TimeScale256(_inventory), Is.EqualTo(64));
    }

    [Test]
    public void The_World_Gets_Whole_Tics_With_The_Rest_Carried()
    {
        // Half speed, a tic a frame: the world thinks every other frame
        int carry = 0;
        var ticks = Enumerable.Range(0, 6).Select(_ => Powerups.WorldTics(1, 128, ref carry)).ToArray();
        Assert.That(ticks, Is.EqualTo(new uint[] { 0, 1, 0, 1, 0, 1 }));

        // A quarter speed over 3-tic frames: 12 tics are 3, however they're split up
        carry = 0;
        uint total = 0;
        for (int i = 0; i < 4; i++)
            total += Powerups.WorldTics(3, 64, ref carry);
        Assert.That(total, Is.EqualTo(3u));
        Assert.That(carry, Is.EqualTo(0));
    }

    [Test]
    public void At_Full_Speed_The_World_Keeps_Time_And_Nothing_Is_Carried()
    {
        int carry = 200;
        Assert.That(Powerups.WorldTics(5, 256, ref carry), Is.EqualTo(5u));
        Assert.That(carry, Is.EqualTo(0));
    }

    [TestCase(2100, "0:30")]
    [TestCase(2099, "0:29")]
    [TestCase(69, "0:00")]
    [TestCase(4270, "1:01")]
    public void The_Timer_Shows_Minutes_And_Seconds(int tics, string shown) =>
        Assert.That(Powerups.TimerText(tics), Is.EqualTo(shown));
}
