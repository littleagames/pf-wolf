using PFWolf.Constants;
using PFWolf.Entities.Actors;

namespace PFWolf.Tests;

public class MissilesTests
{
    private const int Tile = 1 << MapConstants.TileShift;

    private const string Yaml = """
        Inventory:
          properties:
            "inventory.amount": 1
            "inventory.maxamount": 1
        Player:
          properties:
            "player.maxhealth": 100
        """;

    private MapManager _map = null!;
    private Doors _doors = null!;
    private GameSession _session = null!;
    private Missiles _missiles = null!;
    private List<(string Sound, Entities.Actors.Actor At)> _sounds = null!;
    private bool _died { get => _session.PlayState == PlayState.Died; set => _session.PlayState = value ? PlayState.Died : PlayState.StillPlaying; }

    [SetUp]
    public void MakeLevel()
    {
        _session = new GameSession();
        _map = new MapManager(new Lazy<AssetManager>(() => throw new InvalidOperationException("no assets in this test")), null!, _session, null)
        {
            TileMap = new ushort[MapConstants.ClassicMapSize, MapConstants.ClassicMapSize],
            ActorAt = new Actor?[MapConstants.ClassicMapSize, MapConstants.ClassicMapSize],
        };
        _doors = new Doors(null!, null!, _map, null!, null!, _session, null!);
        _sounds = [];
        _died = false;

        // Acting as a second player: no damage flash, which only the local player has
        var inventory = new InventoryManager(ActorDefs.Metadata(Yaml));
        _session.Players.Add(new Entities.PlayerState());
        _session.ActingChanged = p => inventory.SetHolder(p.Items);
        _session.SetActing(_session.Players[1]);
        _session.PlayerState.PlayerClass = "Player";
        _session.PlayerState.Health = 100;
        _session.PlayerState.Pawn = new PlayerPawn { State = _session.PlayerState, X = 10 * Tile + Tile / 2, Y = 10 * Tile + Tile / 2 };

        var bar = new StatusBarDrawing(null!, null, null!, null!, inventory, null!, null!, null!, _session,
            new Configuration.GameSettings(), new StatusBarHooks(map => map, (text, _, _) => [text]));
        var classes = new PlayerClassRules(null!, inventory, _session);
        var weapons = new PlayerWeapons(inventory, null!, bar, _session, new PlayerWeaponsHooks(_ => { }));
        var stats = new PlayerStats(null!, null!, null!, inventory, bar, classes, weapons, _session,
            new Configuration.GameSettings(), new PlayerStatsHooks(() => 1, () => { }, _ => { }));
        _missiles = new Missiles(_map, null!, _doors, weapons, null!, stats, _session,
            new MissileHooks(ob => _clear(ob), (sound, at) => _sounds.Add((sound, at)), (_, damage, _) => _playerHurts.Add(damage),
                SkillBlastDamageTaken: () => _skillBlastShare,
                BlastPlayerDamage: () => _blastPlayerDamage,
                BlastsThroughMovingDoors: () => _throughMovingDoors));
        _playerHurts = [];
        _skillBlastShare = 1;
        _blastPlayerDamage = 0;
        _throughMovingDoors = false;
        _clear = _ => true;
    }

    private List<int> _playerHurts = null!;

    // game-info blast-player-damage and blasts-through-moving-doors
    private int _blastPlayerDamage;
    private bool _throughMovingDoors;

    // The skill's blast-damage-taken
    private double _skillBlastShare;

    // The move check (ProjectileTryMove): whether a missile's box where it is now is clear
    private Func<Entities.Actors.Actor, bool> _clear = null!;

    private static Monster Thing(params (string Key, object Value)[] properties)
    {
        var thing = new Monster { Name = "Thing" };
        foreach (var (key, value) in properties)
            thing.Properties[key] = value;
        return thing;
    }

    [Test]
    public void Missiles_Step_Each_Tic_Is_Off_Unless_Set()
    {
        Assert.That(new PFWolf.Assets.GameInfoAsset().Rules.MissilesStepEachTic, Is.False);
        var info = PFWolf.Loaders.YamlDataEntryLoader.Deserialize<PFWolf.Assets.GameInfoAsset>("missiles-step-each-tic: true\n");
        Assert.That(info.Rules.MissilesStepEachTic, Is.True);
    }

    [Test]
    public void A_Modulo_Damage_Roll_Is_Min_Plus_The_Random_Numbers_Low_Bits()
    {
        // Arrange: the same random numbers, drawn again
        var again = new GameSession();
        var expected = Enumerable.Range(0, 300).Select(_ => 40 + (again.Random.RndT() & 0x7f)).ToList();

        // Act: bstone's grenade hit, 40 + (US_RndT() & 0x7F)
        var rolls = Enumerable.Range(0, 300).Select(_ => _missiles.DamageRoll(40, 167, modulo: true)).ToList();

        // Assert
        Assert.That(rolls, Is.EqualTo(expected));
    }

    [Test]
    public void A_Scaled_Damage_Roll_Spreads_The_Random_Number_Across_The_Range()
    {
        var again = new GameSession();
        var expected = Enumerable.Range(0, 300).Select(_ => 40 + again.Random.RndT() * 128 / 256).ToList();

        var rolls = Enumerable.Range(0, 300).Select(_ => _missiles.DamageRoll(40, 167, modulo: false)).ToList();

        Assert.That(rolls, Is.EqualTo(expected));
        Assert.That(_missiles.DamageRoll(20, 20, modulo: true), Is.EqualTo(20));
    }

    [Test]
    public void A_Missile_Without_A_Speed_Flies_At_The_Default()
    {
        Assert.That(_missiles.ReadMissileSpeed(Thing()), Is.EqualTo(0x1c00));
    }

    [Test]
    public void A_Missiles_Speed_Is_Its_Own_Plus_Up_To_Its_Random_Part()
    {
        // Arrange
        var rocket = Thing(("speed", "8192"), ("speed.random", "256"));

        // Act
        var speeds = Enumerable.Range(0, 50).Select(_ => _missiles.ReadMissileSpeed(rocket)).ToList();

        // Assert: random 0-255 of 256
        Assert.That(speeds, Has.All.InRange(8192, 8192 + 255));
        Assert.That(speeds.Distinct().Count(), Is.GreaterThan(1));
    }

    [Test]
    public void Open_Floor_And_Open_Doors_Let_A_Blast_Through_And_Walls_And_Shut_Doors_Dont()
    {
        // Arrange
        _map.ActorAt[1, 1] = new Wall(1);
        _map.TileMap[2, 1] = 5;                                  // a wall with nothing on ActorAt (a moving pushwall's)
        _map.ActorAt[3, 1] = new Door(0);
        _map.TileMap[3, 1] = (ushort)(GameConstants.BitDoor | 0);
        _doors.DoorObjList[0] = new DoorObject { Action = DoorAction.Closed };
        _map.ActorAt[4, 1] = new Door(1);
        _map.TileMap[4, 1] = (ushort)(GameConstants.BitDoor | 1);
        _doors.DoorObjList[1] = new DoorObject { Action = DoorAction.Open };

        // Act / Assert
        Assert.That(_missiles.IsSolidForBlast(0, 1), Is.False);
        Assert.That(_missiles.IsSolidForBlast(1, 1), Is.True);
        Assert.That(_missiles.IsSolidForBlast(2, 1), Is.True);
        Assert.That(_missiles.IsSolidForBlast(3, 1), Is.True);
        Assert.That(_missiles.IsSolidForBlast(4, 1), Is.False);
    }

    [TestCase("Closed", false, true)]
    [TestCase("Opening", false, true)]      // only an open door, by default
    [TestCase("Closing", false, true)]
    [TestCase("Open", false, false)]
    [TestCase("Closed", true, true)]        // blasts-through-moving-doors: only a shut one stops it
    [TestCase("Opening", true, false)]
    [TestCase("Closing", true, false)]
    [TestCase("Open", true, false)]
    public void A_Door_Stops_A_Blast_By_How_Far_Open_It_Is(string action, bool throughMoving, bool solid)
    {
        // Arrange
        _throughMovingDoors = throughMoving;
        _map.ActorAt[3, 1] = new Door(0);
        _map.TileMap[3, 1] = (ushort)(GameConstants.BitDoor | 0);
        _doors.DoorObjList[0] = new DoorObject { Action = Enum.Parse<DoorAction>(action) };

        // Act / Assert
        Assert.That(_missiles.IsSolidForBlast(3, 1), Is.EqualTo(solid));
    }

    [TestCase(0, 1.0, "", 35)]                  // the blast's own
    [TestCase(20, 1.0, "", 20)]                 // blast-player-damage in its place (Blake Stone's 20)
    [TestCase(20, 0.0, "", 0)]                  // the skill's share still applies (Novice)
    [TestCase(20, 1.0, "playermax:10", 10)]     // and a blast's playermax caps it
    public void A_Player_Takes_The_Set_Blast_Damage_Whatever_The_Blast_Deals(int setDamage, double share, string option, int hurt)
    {
        // Arrange: on the blast's tile
        _blastPlayerDamage = setDamage;
        _skillBlastShare = share;
        var pawn = _session.PlayerState.Pawn!;
        (pawn.TileX, pawn.TileY) = (10, 10);
        var blast = new Monster { Name = "Generator", X = 10 * Tile + Tile / 2, Y = 10 * Tile + Tile / 2, TileX = 10, TileY = 10 };
        string[] args = option.Length > 0 ? ["35", "35", "2", "hurtplayer", option] : ["35", "35", "2", "hurtplayer"];

        // Act
        _missiles.Explode(blast, args);

        // Assert
        Assert.That(_playerHurts, Is.EqualTo(hurt > 0 ? new[] { hurt } : Array.Empty<int>()));
    }

    [Test]
    public void A_Blast_Flash_Shows_On_What_It_Hurts_But_Not_A_Cloaked_One_Or_One_Without_Flashes()
    {
        Assert.That(Missiles.ShowsBlastFlash(Thing()), Is.True);
        Assert.That(Missiles.ShowsBlastFlash(new Monster { Name = "Cyborg", Cloaked = true }), Is.False);   // Planet Strike's cloaked
        Assert.That(Missiles.ShowsBlastFlash(Thing(("blast.noflash", true))), Is.False);                    // a floating bomb
    }

    [TestCase(false, false)]
    [TestCase(true, true)]
    public void A_Noisy_Blast_Alerts_Enemies_Even_Hurting_Nothing(bool noisy, bool heard)
    {
        // Arrange: a blast on open floor with nothing in it
        var blast = new Monster { Name = "Crate", X = 10 * Tile + Tile / 2, Y = 10 * Tile + Tile / 2, TileX = 10, TileY = 10 };
        string[] args = noisy ? ["20", "20", "2", "noise"] : ["20", "20", "2"];

        // Act
        _missiles.Explode(blast, args);

        // Assert
        Assert.That(_session.MadeNoise, Is.EqualTo(heard));
    }

    [Test]
    public void A_Noisy_Blast_In_A_Wall_Is_Still_Heard()
    {
        // Arrange: bstone's explosion calls MakeAlertNoise even when ExplodeRadius gives up in a wall
        _map.ActorAt[10, 10] = new Wall(1);
        var blast = new Monster { Name = "Crate", X = 10 * Tile + Tile / 2, Y = 10 * Tile + Tile / 2, TileX = 10, TileY = 10 };

        // Act
        _missiles.Explode(blast, ["20", "20", "2", "noise"]);

        // Assert
        Assert.That(_session.MadeNoise, Is.True);
    }

    [Test]
    public void The_Set_Blast_Damage_Only_Reaches_Players_In_The_Blast()
    {
        // Arrange: three tiles off a 2-tile blast
        _blastPlayerDamage = 20;
        var pawn = _session.PlayerState.Pawn!;
        (pawn.TileX, pawn.TileY) = (13, 10);
        var blast = new Monster { Name = "Generator", X = 10 * Tile + Tile / 2, Y = 10 * Tile + Tile / 2, TileX = 10, TileY = 10 };

        // Act
        _missiles.Explode(blast, ["35", "35", "2", "hurtplayer"]);

        // Assert
        Assert.That(_playerHurts, Is.Empty);
    }

    [Test]
    public void A_Barrier_Blocks_Its_Tile_And_Frees_It_Again()
    {
        // Arrange
        var barrier = new Monster { Name = "Barrier", TileX = 5, TileY = 6 };

        // Act / Assert
        _missiles.BlockTile(barrier);
        Assert.That(_map.ActorAt[5, 6], Is.TypeOf<TileBlocker>());     // blocks as a solid thing, not a static (a missile's box)
        _missiles.UnblockTile(barrier);
        Assert.That(_map.ActorAt[5, 6], Is.Null);
    }

    [Test]
    public void Freeing_A_Tile_Leaves_A_Wall_There_Alone()
    {
        // Arrange
        var barrier = new Monster { Name = "Barrier", TileX = 5, TileY = 6 };
        var wall = new Wall(1);
        _map.ActorAt[5, 6] = wall;

        // Act
        _missiles.BlockTile(barrier);
        _missiles.UnblockTile(barrier);

        // Assert
        Assert.That(_map.ActorAt[5, 6], Is.SameAs(wall));
    }

    [Test]
    public void A_Missile_With_No_Death_State_Just_Goes()
    {
        var missile = Thing();
        _missiles.Detonate(missile);
        Assert.That(missile.IsRemoved, Is.True);
    }

    [Test]
    public void Out_Of_Deathmatch_Missiles_Fly_Through_Players()
    {
        Assert.That(_missiles.RivalHitBy(Thing()), Is.Null);
    }

    // A thing dx tiles east of a blast at the middle of tile (10, 10)
    private static (Monster Blast, Monster Thing) BlastAndThing(double dx)
    {
        var blast = new Monster { Name = "Rocket", X = 10 * Tile + Tile / 2, Y = 10 * Tile + Tile / 2 };
        var thing = new Monster { Name = "Thing", X = blast.X + (int)(dx * Tile), Y = blast.Y };
        return (blast, thing);
    }

    [TestCase(0.0, 600)]
    [TestCase(1.0, 600)]        // all of it within a tile
    [TestCase(2.0, 150)]        // a quarter at two
    [TestCase(2.5, 96)]
    [TestCase(3.0, 0)]          // nothing at the radius
    public void A_Falloff_Blast_Weakens_With_The_Square_Of_The_Distance(double tiles, int damage)
    {
        var (blast, thing) = BlastAndThing(tiles);
        Assert.That(Missiles.BlastFalloff(600, 3, blast, thing), Is.EqualTo(damage));
    }

    [Test]
    public void A_Falloff_Blast_Reaches_Straight_Out_Not_Round_Corners_Of_Its_Square()
    {
        // Arrange: 2.5 tiles each way, inside the 3-tile square but 3.5 tiles off
        var (blast, thing) = BlastAndThing(2.5);
        thing.Y += (int)(2.5 * Tile);

        // Act / Assert
        Assert.That(Missiles.BlastFalloff(600, 3, blast, thing), Is.Zero);
    }

    [TestCase(10, 150)]         // on the blast: capped at playermax
    [TestCase(12, 150)]         // two tiles off: a quarter, 150
    [TestCase(13, 0)]           // out of reach
    public void A_Players_Share_Of_A_Falloff_Blast_Is_Capped(int tileX, int hurt)
    {
        // Arrange
        var pawn = _session.PlayerState.Pawn!;
        (pawn.X, pawn.TileX, pawn.TileY) = (tileX * Tile + Tile / 2, (byte)tileX, 10);
        var blast = new Monster { Name = "Rocket", X = 10 * Tile + Tile / 2, Y = 10 * Tile + Tile / 2, TileX = 10, TileY = 10 };

        // Act
        _missiles.Explode(blast, ["600", "600", "3", "hurtplayer", "falloff", "playermax:150"]);

        // Assert
        Assert.That(_playerHurts, Is.EqualTo(hurt > 0 ? new[] { hurt } : Array.Empty<int>()));
    }

    [Test]
    public void Without_Falloff_A_Blast_Hurts_The_Same_All_Through()
    {
        // Arrange: two tiles off
        var pawn = _session.PlayerState.Pawn!;
        (pawn.X, pawn.TileX, pawn.TileY) = (12 * Tile + Tile / 2, 12, 10);
        var blast = new Monster { Name = "Rocket", X = 10 * Tile + Tile / 2, Y = 10 * Tile + Tile / 2, TileX = 10, TileY = 10 };

        // Act
        _missiles.Explode(blast, ["100", "100", "2", "hurtplayer"]);

        // Assert
        Assert.That(_playerHurts, Is.EqualTo(new[] { 100 }));
    }

    [TestCase(1.0, false, 20)]
    [TestCase(0.5, false, 10)]
    [TestCase(0.0, false, 0)]       // Blake Stone's Novice: blasts don't hurt
    [TestCase(0.0, true, 20)]       // ...except an attack's (the floating bomb's)
    public void A_Player_Takes_The_Skills_Share_Of_A_Blast_Unless_It_Is_An_Attack(double share, bool attack, int hurt)
    {
        // Arrange: on the blast's tile
        _skillBlastShare = share;
        var pawn = _session.PlayerState.Pawn!;
        (pawn.TileX, pawn.TileY) = (10, 10);
        var blast = new Monster { Name = "Bomb", X = 10 * Tile + Tile / 2, Y = 10 * Tile + Tile / 2, TileX = 10, TileY = 10 };
        string[] args = attack ? ["20", "20", "2", "hurtplayer", "attack"] : ["20", "20", "2", "hurtplayer"];

        // Act
        _missiles.Explode(blast, args);

        // Assert
        Assert.That(_playerHurts, Is.EqualTo(hurt > 0 ? new[] { hurt } : Array.Empty<int>()));
    }

    [TestCase(30, false, true, 150)]     // a wall across x: x turned back
    [TestCase(30, true, false, 330)]     // a wall across y: y turned back
    [TestCase(30, false, false, 210)]    // a corner: straight back
    [TestCase(300, false, true, 240)]
    public void A_Bounce_Turns_Off_The_Wall_It_Met(int angle, bool xClear, bool yClear, int turned)
    {
        Assert.That(Missiles.BounceAngle(angle, xClear, yClear), Is.EqualTo(turned));
    }

    [Test]
    public void A_Bouncing_Missile_Goes_Back_Slows_To_Half_And_Sounds()
    {
        // Arrange: moved 0.25 tile east (as A_Missile does) into what the test's move check calls clear both ways
        var grenade = Thing(("bouncesound", "grenade/bounce"));
        (grenade.X, grenade.Y, grenade.Angle, grenade.Speed) = (5 * Tile + Tile / 4, 5 * Tile, 0, 12288);

        // Act
        _missiles.Bounce(grenade, Tile / 4, 0);

        // Assert
        Assert.That(grenade.X, Is.EqualTo(5 * Tile));
        Assert.That(grenade.Angle, Is.EqualTo(180));
        Assert.That(grenade.Speed, Is.EqualTo(6144));
        Assert.That(_sounds, Is.EqualTo(new[] { ("grenade/bounce", (Entities.Actors.Actor)grenade) }));
    }

    [Test]
    public void A_Missile_Faster_Than_Its_Box_Bursts_In_Front_Of_The_Wall_Not_In_It()
    {
        // Arrange: a flame (3/16 tile a tic, more than its box's 1/8) flying west, its middle a
        // little over a tile from the map's west edge, column 0 a wall (a Hell's Highways crash:
        // its burst drawn in column 0 had the sprites read column -1)
        TrigTables.BuildTables();      // the sines it flies by
        _clear = ob => (ob.X - GameConstants.ProjSize) >> MapConstants.TileShift >= 1;
        _session.Tics = 1;
        var flame = Thing();
        int startX = Tile + 0x2600;
        (flame.X, flame.Y, flame.TileX, flame.TileY, flame.Angle, flame.Speed) = (startX, 5 * Tile + Tile / 2, 1, 5, 180, 12288);

        // Act
        _missiles.Missile(flame, ["6", "14"]);

        // Assert: blocked, and back where it was, in column 1
        Assert.That(flame.IsRemoved, Is.True);
        Assert.That((flame.X, flame.TileX), Is.EqualTo((startX, (byte)1)));
    }

    [Test]
    public void A_Thrown_Missile_Rises_Slows_And_Falls_To_Its_Floor()
    {
        // Act / Assert: 2 texels a tic up, slowing by 0.5 a tic
        var (z, speed) = Missiles.Fall(32, 2, 0.5, -32, 1);
        Assert.That((z, speed), Is.EqualTo((33.5, 1.5)));
        for (int tic = 0; tic < 30; tic++)
            (z, speed) = Missiles.Fall(z, speed, 0.5, -32, 1);
        Assert.That((z, speed), Is.EqualTo((-32.0, 0.0)));       // on its floor, and stays
    }

    [Test]
    public void Without_Gravity_A_Missile_Keeps_Its_Height()
    {
        Assert.That(Missiles.Fall(10, 0, 0, 0, 5), Is.EqualTo((10.0, 0.0)));
    }

    [TestCase(0, 0)]        // as its art puts it
    [TestCase(32, -64)]     // half a story up, at 64 pixels to half a story: 64 pixels higher
    [TestCase(-16, 32)]
    public void A_Raised_Sprite_Is_Drawn_That_Much_Higher(double z, int moved)
    {
        // a sprite whose origin is its bottom row (64 texels down), 64 pixels to 32 texels
        Assert.That(Rendering.SpriteScaler.RaisedTop(200, 64, z, 64) - Rendering.SpriteScaler.RaisedTop(200, 64, 0, 64), Is.EqualTo(moved));
    }

    [TestCase(0, 25)]       // not cooked: a quarter
    [TestCase(10, 25)]
    [TestCase(60, 60)]
    [TestCase(100, 100)]
    public void A_Cooked_Throw_Goes_As_Hard_As_It_Was_Cooked_A_Quarter_At_Least(int power, int percent)
    {
        Assert.That(Missiles.ThrowSpeed(10000, power), Is.EqualTo(100 * percent));
    }

    [Test]
    public void A_Shock_Hurts_The_Player_Close_By_With_Its_Sound()
    {
        // Arrange: a tile away, a sure chance
        var fence = new Monster { Name = "Fence", X = _session.Player.X + Tile, Y = _session.Player.Y };

        // Act
        _missiles.ShockNearby(fence, ["5", "1.5", "256", "zap"]);

        // Assert
        Assert.That(_session.PlayerState.Health, Is.EqualTo(95));
        Assert.That(_sounds, Is.EqualTo(new[] { ("zap", (Entities.Actors.Actor)fence) }));
    }

    [Test]
    public void A_Shock_Doesnt_Reach_Further_Than_Its_Distance_Or_A_Dead_Player()
    {
        // Arrange
        var fence = new Monster { Name = "Fence", X = _session.Player.X + 2 * Tile, Y = _session.Player.Y };

        // Act / Assert
        _missiles.ShockNearby(fence, ["5", "1.5", "256"]);
        Assert.That(_session.PlayerState.Health, Is.EqualTo(100));

        fence.X = _session.Player.X;
        _died = true;
        _missiles.ShockNearby(fence, ["5", "1.5", "256"]);
        Assert.That(_session.PlayerState.Health, Is.EqualTo(100));
    }
}
