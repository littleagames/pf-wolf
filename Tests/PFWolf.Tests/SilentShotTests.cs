using PFWolf.Constants;
using PFWolf.Entities;
using PFWolf.Entities.Actors;
using PFWolf.Enums;

namespace PFWolf.Tests;

/// <summary>Whether a shot and its hit are heard: A_FireBullet's "silent" and weapon.silent (PlayerAttacks.FireBullet, Monster.Damage)</summary>
public class SilentShotTests
{
    private const string Yaml = """
        Inventory:
          properties:
            "inventory.amount": 1
            "inventory.maxamount": 1
        Weapon:
          parent: Inventory
        Rifle:
          parent: Weapon
        SilencedRifle:
          parent: Weapon
          properties:
            "weapon.silent": true
        Monster: {}
        Guard:
          parent: Monster
          states:
            Spawn:
              - sprite: GARD
                frames: [A]
                tics-per-frame: -1
            Chase:
              - sprite: GARD
                frames: [B]
                tics-per-frame: -1
        """;

    // A guard that takes the blow as Monster does, only without dying or flinching from it
    private sealed record ToughGuard : Monster
    {
        [System.Diagnostics.CodeAnalysis.SetsRequiredMembers]
        public ToughGuard(Monster guard) : base(guard) { }
        protected override bool OnHurt(int oldHitpoints) => true;
    }

    private GameSession _session = null!;
    private Monster _guard = null!;
    private PlayerAttacks _attacks = null!;

    // The player with that weapon, facing a guard two tiles east with nothing between
    private void Aim(string weapon)
    {
        _session = new GameSession { Tics = 1 };
        var map = new MapManager(new Lazy<AssetManager>(() => new AssetManager()), null!, _session, null)
        {
            MapWidth = MapConstants.ClassicMapSize, MapHeight = MapConstants.ClassicMapSize,
            TileMap = new ushort[MapConstants.ClassicMapSize, MapConstants.ClassicMapSize],
            ActorAt = new Actor?[MapConstants.ClassicMapSize, MapConstants.ClassicMapSize],
        };
        typeof(MapManager).GetField("mapsegs", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
            .SetValue(map, Enumerable.Range(0, MapManager.LevelPlanes).Select(_ => new ushort[MapConstants.ClassicMapArea]).ToArray());
        var inventory = new InventoryManager(ActorDefs.Metadata(Yaml));
        var factions = new FactionManager(new Lazy<AssetManager>(() => new AssetManager()), new Lazy<InventoryManager>(() => inventory));
        var sight = new LineOfSight(map, null!, _session, (_, _, _, _) => false);
        var player = new PlayerPawn { State = _session.PlayerState };
        _session.PlayerState.Pawn = player;
        _session.PlayerState.Health = 100;
        _session.PlayerState.Weapon = weapon;
        player.SetPosition(8, 10);
        _attacks = new PlayerAttacks(map, inventory, factions, sight, _session,
            new PlayerAttackHooks(() => (player.X, player.Y, 0, 0x10000), () => 160, () => 10, (_, _, _) => { }, _ => { }, () => 1));

        var guard = (Monster)inventory.CreateActor("Guard")!;
        guard.SetState("Spawn");
        _guard = new ToughGuard(guard)
        {
            World = new ActorWorld(null!, null!, null!, inventory, null!, map, factions, sight, null!, null!, null!, null!,
                null!, _attacks, null!, null!, null!, null!, null!, null, null, _session),
            Hitpoints = 1000, ViewX = 160, TransX = 0x20000,
        };
        _guard.SetPosition(10, 10);
        _guard.RuntimeFlags |= ObjFlags.Shootable | ObjFlags.Visible;
        map.GetActors().AddLast(_guard);
    }

    [TestCase("Rifle", false, true)]
    [TestCase("Rifle", true, false)]            // the scoped rifle: the shot is silent, and so is its hit
    [TestCase("SilencedRifle", false, false)]
    public void A_Silent_Shot_That_Hits_Makes_No_Noise(string weapon, bool silent, bool heard)
    {
        // Arrange
        Aim(weapon);

        // Act
        _attacks.FireBullet(20, 20, silent);

        // Assert: it hit (twice as hard, unaware), and was heard or not
        Assert.That(_guard.Hitpoints, Is.EqualTo(960));
        Assert.That(_session.MadeNoise, Is.EqualTo(heard));
    }

    [Test]
    public void The_Next_Shot_With_The_Same_Weapon_Is_Heard()
    {
        // Arrange: only the one blow was silent
        Aim("Rifle");
        _attacks.FireBullet(20, 20, silent: true);

        // Act
        _guard.Damage(20, _session.Player);

        // Assert
        Assert.That(_guard.SilentBlow, Is.False);
        Assert.That(_session.MadeNoise, Is.True);
    }
}
