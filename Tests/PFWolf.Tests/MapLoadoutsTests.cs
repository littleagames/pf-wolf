using PFWolf.Assets;
using PFWolf.Fonts;
using PFWolf.Managers;

namespace PFWolf.Tests;

public class MapLoadoutsTests
{
    // A knife, a pistol with its magazine and ammo, a shotgun's shells, grenades, and a medkit
    private const string Yaml = """
        Inventory:
          properties:
            "inventory.amount": 1
            "inventory.maxamount": 99
        Ammo:
          parent: Inventory
        Weapon:
          parent: Inventory
        Ammo45:
          parent: Ammo
        AmmoShells:
          parent: Ammo
        PistolMag:
          parent: Ammo
        Knife:
          parent: Weapon
          properties:
            "weapon.slot": 1
            "weapon.selectionorder": 3700
        Pistol:
          parent: Weapon
          properties:
            "weapon.slot": 2
            "weapon.selectionorder": 1900
            "weapon.ammotype1": Ammo45
            "weapon.ammouse1": 1
            "weapon.magazine": PistolMag
        Shotgun:
          parent: Weapon
          properties:
            "weapon.slot": 4
            "weapon.selectionorder": 1200
            "weapon.ammotype1": AmmoShells
            "weapon.ammouse1": 1
        Medkit:                 # carried, an Ammo as Midnight Assault's is, but no weapon fires it
          parent: Ammo
        """;

    private GameSession _session = null!;
    private InventoryManager _inventory = null!;
    private MapLoadouts _loadouts = null!;
    private StatusBarDrawing _bar = null!;
    private RecordingFont _numbers = null!;

    // Keeps what's drawn in it instead of drawing it
    private sealed class RecordingFont : Font
    {
        public List<string> Drawn { get; } = [];
        public override int Height => 8;
        public override int Advance(char ch) => 8;
        protected override void DrawText(ITextCanvas video, int x, int y, string text, string color, bool silhouette, byte[]? rowColors) => Drawn.Add(text);
    }

    [SetUp]
    public void Make()
    {
        _session = new GameSession();
        _inventory = new InventoryManager(ActorDefs.Metadata(Yaml));
        _session.ActingChanged = p => _inventory.SetHolder(p.Items);
        _session.SetActing(_session.Players[0]);
        foreach (var (item, amount) in new[] { ("Knife", 1), ("Pistol", 1), ("Shotgun", 1), ("Ammo45", 40), ("AmmoShells", 12), ("PistolMag", 6), ("Medkit", 2) })
            _inventory.Give(item, amount);
        _session.PlayerState.Weapon = _session.PlayerState.ChosenWeapon = "Shotgun";
        _session.PlayerState.Health = 80;

        // A bar with no layout, so nothing's drawn, until a test gives it one
        var noAssets = new Lazy<AssetManager>(() => throw new InvalidOperationException("no assets in this test"));
        var video = new VideoManager(noAssets);
        var fonts = new FontManager(noAssets, video);
        fonts.Register("Numbers", _numbers = new RecordingFont());
        var graphics = new GraphicManager(video, noAssets, fonts);
        _bar = new StatusBarDrawing(null!, null, video, graphics, _inventory, null!, null!, new UiText(graphics, fonts), _session,
            new Configuration.GameSettings(), new StatusBarHooks(map => map, (text, _, _) => [text]));
        var weapons = new PlayerWeapons(_inventory, null!, _bar, _session, new PlayerWeaponsHooks(_ => { }));
        _loadouts = new MapLoadouts(_inventory, weapons, _bar, _session);
    }

    private static MapLoadout Loadout(string yaml) => PFWolf.Loaders.YamlDataEntryLoader.Deserialize<MapLoadout>(yaml);

    [Test]
    public void Hidden_Tunnels_Leaves_The_Knife_And_Pistol_And_Caps_Health()
    {
        // Act
        _loadouts.Apply(Loadout("take-weapons: true\ngive: { Knife: 1, Pistol: 1 }\nhealth-cap: 50\n"));

        // Assert: the magazine's rounds stay, the rest of the ammo goes, the medkits stay
        Assert.That(_inventory.Items.Where(i => i.Value > 0).ToDictionary(i => i.Key, i => i.Value),
            Is.EquivalentTo(new Dictionary<string, int> { ["Knife"] = 1, ["Pistol"] = 1, ["PistolMag"] = 6, ["Medkit"] = 2 }));
        Assert.That(_session.PlayerState.Health, Is.EqualTo(50));
        Assert.That(_session.PlayerState.Weapon, Is.EqualTo("Pistol"));
    }

    [Test]
    public void A_Health_Cap_Doesnt_Raise_It()
    {
        _session.PlayerState.Health = 30;
        _loadouts.Apply(Loadout("health-cap: 50\n"));
        Assert.That(_session.PlayerState.Health, Is.EqualTo(30));
        Assert.That(_inventory.Has("Shotgun"), Is.True);
    }

    [Test]
    public void POW_Takes_Everything_And_Sets_Health_To_One()
    {
        _loadouts.Apply(Loadout("take-weapons: true\nhealth: 1\n"));
        Assert.That(_session.PlayerState.Health, Is.EqualTo(1));
        Assert.That(_inventory.Items.Where(i => i.Value > 0).Select(i => i.Key), Is.EquivalentTo(new[] { "PistolMag", "Medkit" }));
        Assert.That(_session.PlayerState.Weapon, Is.Null);
    }

    [TestCase("health: 50\n", " 50")]
    [TestCase("health-cap: 30\n", " 30")]
    public void The_Status_Bar_Shows_The_Health_It_Sets(string loadout, string shown)
    {
        // Arrange: the bar drawn before the level was set up, as GameLoop's is
        _bar.StatusBar = new StatusBarAsset(new() { ["health"] = new StatusBarElement { Digits = 3, Font = "Numbers" } });
        _bar.DrawHealth();
        Assert.That(_numbers.Drawn, Is.Not.Empty.And.All.EqualTo(" 80"));

        // Act
        _loadouts.Apply(Loadout(loadout));

        // Assert
        Assert.That(_numbers.Drawn[^1], Is.EqualTo(shown));
    }

    [Test]
    public void Knife_Only_Puts_The_Knife_In_Hand()
    {
        _loadouts.Apply(Loadout("take-weapons: true\ngive: { Knife: 1 }\n"));
        Assert.That(_session.PlayerState.Weapon, Is.EqualTo("Knife"));
        Assert.That(_session.PlayerState.WeaponSprite, Is.Null);
    }

    [Test]
    public void Every_Player_Gets_It()
    {
        // Arrange: a second player, with a shotgun
        var second = new Entities.PlayerState { Health = 100 };
        _session.Players.Add(second);
        using (_session.ActAs(second))
            _inventory.Give("Shotgun", 1);

        // Act
        _loadouts.Apply(Loadout("take-weapons: true\ngive: { Knife: 1 }\n"));

        // Assert
        Assert.That(second.Items.GetValueOrDefault("Shotgun"), Is.Zero);
        Assert.That(second.Items.GetValueOrDefault("Knife"), Is.EqualTo(1));
    }

    [Test]
    public void End_Of_Destiny_Secret_Level_Takes_The_Medkits_Too()
    {
        _loadouts.Apply(Loadout("take-weapons: true\ntake: [Medkit]\ngive: { Knife: 1 }\n"));
        Assert.That(_inventory.Items.Where(i => i.Value > 0).Select(i => i.Key), Is.EquivalentTo(new[] { "Knife", "PistolMag" }));
    }

    [Test]
    public void Taking_The_Weapon_In_Hand_Puts_Another_There()
    {
        _loadouts.Apply(Loadout("take: [Shotgun]\n"));
        Assert.That(_inventory.Has("Shotgun"), Is.False);
        Assert.That(_session.PlayerState.Weapon, Is.EqualTo("Pistol"));
        Assert.That(_inventory.Has("AmmoShells"), Is.True);
    }

    [Test]
    public void No_Loadout_Changes_Nothing()
    {
        _loadouts.Apply(null);
        Assert.That(_inventory.Has("Shotgun") && _session.PlayerState.Health == 80, Is.True);
    }
}
