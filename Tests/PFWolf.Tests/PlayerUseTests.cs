using System.Reflection;
using PFWolf.Assets;
using PFWolf.Constants;
using PFWolf.Entities.Actors;
using PFWolf.Enums;

namespace PFWolf.Tests;

public class PlayerUseTests
{
    private const int Tile = 1 << MapConstants.TileShift;

    // A prisoner who can be used, and two items used by keys: one by an empty weapon slot, one
    // by holding use (their actions are registered by the tests)
    private const string Yaml = """
        Inventory:
          properties:
            "inventory.amount": 1
            "inventory.maxamount": 1
        Detonator:
          parent: Inventory
          properties:
            "inventory.useslot": 6
            "inventory.useholdtics": 60
            "inventory.use": A_TestUseDetonator
        RedKey:
          parent: Inventory
        BlueKey:
          parent: Inventory
        Medkit:
          parent: Inventory
          properties:
            "inventory.useslot": 9
            "inventory.use": A_TestUseMedkit
            "inventory.usenone": "You do not have any medkits."
        Weapon:
          parent: Inventory
        Rifle:
          parent: Weapon
          properties:
            "weapon.slot": 7
            "weapon.notheld": "You don't have this weapon"
        Monster: {}
        Prisoner:
          parent: Monster
          states:
            Spawn:
              - sprite: PRIS
                frames: [A]
                tics-per-frame: -1
            Use:
              - sprite: PRIS
                frames: [B]
                tics-per-frame: -1
        Radio:
          properties:
            usehint: take
            usehint.except: Collected
          states:
            Spawn:
              - sprite: RADI
                frames: [A]
                tics-per-frame: -1
            Use:
              - sprite: RADI
                frames: [B]
                tics-per-frame: -1
            Collected:
              - sprite: RADI
                frames: [B]
                tics-per-frame: -1
        BeatenCommander:
          properties:
            usemessage: Press Use to apprehend
            usemessage.style: EndLevel
          states:
            Spawn:
              - sprite: CMMG
                frames: [H]
                tics-per-frame: -1
            Use:
              - sprite: CMMG
                frames: [H]
                tics-per-frame: -1
        LogBook:
          properties:
            usehint: take
          states:
            Spawn:
              - sprite: LOGB
                frames: [A]
                tics-per-frame: -1
            Use:
              - sprite: LOGB
                frames: [B]
                tics-per-frame: -1
        """;

    // The item's action is left unregistered (the registry is shared, and other tests check every
    // name in it), so each use shows as the registry saying it has no handler for it
    private StringWriter _console = null!;
    private TextWriter _realConsole = null!;

    private int Detonations => _console.ToString().Split('\n').Count(line => line.Contains("'A_TestUseDetonator'"));

    [TearDown]
    public void PutConsoleBack() => Console.SetOut(_realConsole);

    private MapManager _map = null!;
    private GameSession _session = null!;
    private InventoryManager _inventory = null!;
    private PlayerUse _use = null!;

    [SetUp]
    public void MakeLevel()
    {
        _sounds.Clear();            // one fixture for every test
        _realConsole = Console.Out;
        _console = new StringWriter();
        Console.SetOut(_console);
        _session = new GameSession();
        _map = new MapManager(new Lazy<AssetManager>(() => throw new InvalidOperationException("no assets in this test")), null!, _session, null)
        {
            TileMap = new ushort[MapConstants.ClassicMapSize, MapConstants.ClassicMapSize],
            ActorAt = new Actor?[MapConstants.ClassicMapSize, MapConstants.ClassicMapSize],
        };
        var pawn = new PlayerPawn { State = _session.PlayerState, X = 10 * Tile + Tile / 2, Y = 10 * Tile + Tile / 2, TileX = 10, TileY = 10, Angle = 0 };
        _session.PlayerState.Pawn = pawn;
        _inventory = new InventoryManager(ActorDefs.Metadata(Yaml));
        _inventory.SetHolder(_session.PlayerState.Items);
        _use = new PlayerUse(_map, null!, _inventory, null!, new LevelAI(_map, null!, null!, _session), new TimedSwitches(_map, _session), _session, new PlayerUseHooks(_ => { }, () => false));
    }

    // A prisoner dx, dy (in 1/65536 tiles) from the player, east being +x and south +y
    private Monster Prisoner(int dx, int dy)
    {
        var prisoner = (Monster)_inventory.CreateActor("Prisoner")!;
        (prisoner.X, prisoner.Y) = (_session.Player.X + dx, _session.Player.Y + dy);
        prisoner.RuntimeFlags |= ObjFlags.Shootable;
        prisoner.SetState(prisoner.ResolvedStates["Spawn"]);
        _map.GetActors().AddLast(prisoner);
        return prisoner;
    }

    [Test]
    public void Use_Facing_An_Actor_With_A_Use_State_Sends_It_There()
    {
        // Arrange: a tile ahead (the player faces east)
        var prisoner = Prisoner(Tile, 0);

        // Act
        bool used = _use.TryUseActor();

        // Assert
        Assert.That(used, Is.True);
        Assert.That(prisoner.CurrentState!.StateName, Is.EqualTo("Use"));
        Assert.That(_session.PlayerInput.IsHeld(ButtonType.Use), Is.True);
    }

    [Test]
    public void The_Nearest_Of_Those_Ahead_Is_Used()
    {
        // Arrange
        var far = Prisoner(Tile * 5 / 4, 0);
        var near = Prisoner(Tile, Tile / 4);

        // Act
        _use.TryUseActor();

        // Assert
        Assert.That(near.CurrentState!.StateName, Is.EqualTo("Use"));
        Assert.That(far.CurrentState!.StateName, Is.EqualTo("Spawn"));
    }

    [TestCase(-1, 0)]       // behind
    [TestCase(0, 1)]        // off to the side, more than half a right angle
    [TestCase(2, 0)]        // more than a tile and a half away
    public void One_Behind_Aside_Or_Too_Far_Isnt(int tilesX, int tilesY)
    {
        // Arrange
        var prisoner = Prisoner(tilesX * Tile, tilesY * Tile);

        // Act / Assert
        Assert.That(_use.TryUseActor(), Is.False);
        Assert.That(prisoner.CurrentState!.StateName, Is.EqualTo("Spawn"));
    }

    [Test]
    public void One_Going_After_Someone_Or_Use_Held_Down_Isnt()
    {
        // Arrange
        var prisoner = Prisoner(Tile, 0);
        prisoner.RuntimeFlags |= ObjFlags.AttackMode;

        // Act / Assert
        Assert.That(_use.TryUseActor(), Is.False);
        prisoner.RuntimeFlags &= ~ObjFlags.AttackMode;
        _session.PlayerInput.SetHeld(ButtonType.Use, true);
        Assert.That(_use.TryUseActor(), Is.False);
    }

    // Scenery with a Use state (a log book): never shootable, and not a Monster
    private Entities.Actors.Actor LogBook(int dx, int dy)
    {
        var book = _inventory.CreateActor("LogBook")!;
        (book.X, book.Y) = (_session.Player.X + dx, _session.Player.Y + dy);
        (book.TileX, book.TileY) = ((byte)(book.X >> MapConstants.TileShift), (byte)(book.Y >> MapConstants.TileShift));
        book.SetState(book.ResolvedStates["Spawn"]);
        _map.GetActors().AddLast(book);
        return book;
    }

    [Test]
    public void Scenery_With_A_Use_State_Is_Used_Too()
    {
        // Arrange: a tile ahead
        var book = LogBook(Tile, 0);

        // Act / Assert
        Assert.That(_use.TryUseActor(), Is.True);
        Assert.That(book.CurrentState!.StateName, Is.EqualTo("Use"));
    }

    [Test]
    public void Scenery_On_The_Players_Own_Tile_Is_Used_Whichever_Way_They_Face()
    {
        // Arrange: just behind the player, on their tile
        var book = LogBook(-Tile / 4, 0);

        // Act / Assert
        Assert.That(_use.TryUseActor(), Is.True);
        Assert.That(book.CurrentState!.StateName, Is.EqualTo("Use"));
    }

    [Test]
    public void An_Empty_Slots_Key_Uses_The_Item_Held_For_It()
    {
        // Arrange
        _inventory.Give("Detonator", 1);

        // Act
        _use.UseSlotItem(5);
        _use.UseSlotItem(6);

        // Assert: once, for slot 6
        Assert.That(Detonations, Is.EqualTo(1));
        Assert.That(_use.HeldUsableItem(_ => true), Is.EqualTo("A_TestUseDetonator"));
    }

    // At the map's east edge, facing out of it: no tile ahead to give a hint, so the actors' show alone
    private void FaceOffTheMap()
    {
        var pawn = _session.Player;
        (pawn.TileX, pawn.TileY) = (MapConstants.ClassicMapSize - 1, 10);
        (pawn.X, pawn.Y) = ((MapConstants.ClassicMapSize - 1) * Tile + Tile / 2, 10 * Tile + Tile / 2);
        pawn.Angle = 0;
        _session.PlayerState.Health = 100;
    }

    [Test]
    public void An_Actor_There_To_Be_Used_Gives_Its_Use_Hint()
    {
        // Arrange: a log book underfoot (usehint: take), and a prisoner with none
        FaceOffTheMap();
        var book = _inventory.CreateActor("LogBook")!;
        (book.X, book.Y) = (_session.Player.X, _session.Player.Y);
        book.SetState(book.ResolvedStates["Spawn"]);
        _map.GetActors().AddLast(book);

        // Act / Assert
        Assert.That(_use.UseHint(null), Is.EqualTo("take"));
        _map.GetActors().Remove(book);
        Assert.That(_use.UseHint(null), Is.Null);
    }

    [Test]
    public void No_Use_Hint_On_A_State_Its_Usehint_Except_Names()
    {
        // Arrange: a radio underfoot (usehint: take, except once Collected)
        FaceOffTheMap();
        var radio = _inventory.CreateActor("Radio")!;
        (radio.X, radio.Y) = (_session.Player.X, _session.Player.Y);
        radio.SetState(radio.ResolvedStates["Spawn"]);
        _map.GetActors().AddLast(radio);

        // Act / Assert
        Assert.That(_use.UseHint(null), Is.EqualTo("take"));
        radio.SetState(radio.ResolvedStates["Collected"]);
        Assert.That(_use.UseHint(null), Is.Null);
    }

    [Test]
    public void An_Actor_There_To_Be_Used_Gives_Its_Use_Message()
    {
        // Arrange: the beaten Commander underfoot (usemessage, in the end-level style)
        FaceOffTheMap();
        var commander = _inventory.CreateActor("BeatenCommander")!;
        (commander.X, commander.Y) = (_session.Player.X, _session.Player.Y);
        commander.SetState(commander.ResolvedStates["Spawn"]);
        _map.GetActors().AddLast(commander);

        // Act / Assert
        Assert.That(_use.FacingMessage(_session.Player), Is.EqualTo(((string?)"Press Use to apprehend", (string?)"EndLevel")));
        _map.GetActors().Remove(commander);
        Assert.That(_use.FacingMessage(_session.Player), Is.EqualTo(((string?)null, (string?)null)));
    }

    [Test]
    public void The_Gun_Being_Manned_Gives_No_Use_Message()
    {
        // Arrange: the beaten Commander underfoot stands in for a mounted gun the player's on
        FaceOffTheMap();
        var gun = _inventory.CreateActor("BeatenCommander")!;
        (gun.X, gun.Y) = (_session.Player.X, _session.Player.Y);
        gun.SetState(gun.ResolvedStates["Spawn"]);
        _map.GetActors().AddLast(gun);
        _session.PlayerState.Mount = gun;

        try
        {
            // Act / Assert
            Assert.That(_use.UsableActor(), Is.Null);
            Assert.That(_use.FacingMessage(_session.Player), Is.EqualTo(((string?)null, (string?)null)));
        }
        finally
        {
            _session.PlayerState.Mount = null;
        }
    }

    [Test]
    public void No_Use_Hint_For_The_Dead()
    {
        FaceOffTheMap();
        _session.PlayerState.Health = 0;
        Assert.That(_use.UseHint(null), Is.Null);
    }

    [TestCase(0, 0, true)]          // facing the same way: its back is to the player
    [TestCase(20, 0, true)]
    [TestCase(345, 10, true)]       // across east: 25 apart
    [TestCase(340, 10, false)]      // 30 apart is too far round
    [TestCase(45, 0, false)]
    [TestCase(180, 0, false)]       // facing them
    public void An_Enemy_Facing_Within_30_Degrees_Of_The_Player_Has_Its_Back_To_Them(int enemy, int player, bool back)
    {
        Assert.That(PlayerAttacks.BackTurned(enemy, player), Is.EqualTo(back));
    }

    [TestCase(180, 0, true)]
    [TestCase(150, 0, true)]
    [TestCase(130, 0, false)]
    [TestCase(0, 0, false)]
    public void An_Enemy_Facing_Within_40_Degrees_Of_The_Player_Faces_Them(int enemy, int player, bool faces)
    {
        Assert.That(PlayerAttacks.FacesPlayer(enemy, player), Is.EqualTo(faces));
    }

    // The use key with a weapon to swap for at the player's feet (game-info weapon-limit)
    private PlayerUse UseOverAWeapon(Func<bool> swap)
    {
        _map.MapWidth = _map.MapHeight = MapConstants.ClassicMapSize;
        typeof(MapManager).GetField("mapsegs", BindingFlags.NonPublic | BindingFlags.Instance)!
            .SetValue(_map, Enumerable.Range(0, MapManager.LevelPlanes).Select(_ => new ushort[MapConstants.ClassicMapArea]).ToArray());
        typeof(MapManager).GetField("_levelMapData", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(_map, new MapObjectTranslationAsset());
        return new(_map, null!, _inventory, null!, new LevelAI(_map, null!, null!, _session), new TimedSwitches(_map, _session), _session,
            new PlayerUseHooks(_ => { }, () => false, SwapWeapon: swap, SwapMessage: () => ("Press Use to swap", "Center")));
    }

    [Test]
    public void Use_Swaps_For_The_Weapon_On_The_Floor_Once_A_Press()
    {
        // Arrange: a tile of open floor ahead
        int swaps = 0;
        var use = UseOverAWeapon(() => ++swaps > 0);

        // Act: pressed, and still held the next tic
        use.PressUse();
        use.PressUse();

        // Assert
        Assert.That(swaps, Is.EqualTo(1));
    }

    [Test]
    public void An_Actor_To_Use_Ahead_Comes_Before_A_Swap()
    {
        // Arrange
        int swaps = 0;
        var prisoner = Prisoner(Tile, 0);
        var use = UseOverAWeapon(() => ++swaps > 0);

        // Act
        var message = use.FacingMessage(_session.Player);
        use.PressUse();

        // Assert
        Assert.That(prisoner.CurrentState!.StateName, Is.EqualTo("Use"));
        Assert.That(swaps, Is.Zero);
        Assert.That(message.Text, Is.Null);
    }

    [Test]
    public void The_Swap_Message_Shows_Over_Open_Floor_But_Not_Facing_A_Door()
    {
        // Arrange
        var use = UseOverAWeapon(() => true);

        // Act / Assert: use would open the door instead
        Assert.That(use.FacingMessage(_session.Player), Is.EqualTo(("Press Use to swap", "Center")));
        _map.TileMap[11, 10] = GameConstants.BitDoor;
        Assert.That(use.FacingMessage(_session.Player).Text, Is.Null);
    }

    [Test]
    public void Nothing_Is_Used_Without_The_Item()
    {
        _use.UseSlotItem(6);
        _use.UseHeldItem();
        Assert.That(Detonations, Is.Zero);
    }

    [Test]
    public void A_Slots_Key_With_None_Held_Says_So_If_The_Item_Has_A_Message()
    {
        // Arrange
        var messages = new List<string>();
        var use = new PlayerUse(_map, null!, _inventory, null!, new LevelAI(_map, null!, null!, _session), new TimedSwitches(_map, _session), _session,
            new PlayerUseHooks(_ => { }, () => false, Message: messages.Add));

        // Act: the medkit's slot, then the detonator's (no message)
        use.UseSlotItem(9);
        use.UseSlotItem(6);

        // Assert
        Assert.That(messages, Is.EqualTo(new[] { "You do not have any medkits." }));
    }

    [Test]
    public void A_Weapon_Slots_Key_Says_So_Without_The_Weapon()
    {
        // Arrange
        var messages = new List<string>();
        var use = new PlayerUse(_map, null!, _inventory, null!, new LevelAI(_map, null!, null!, _session), new TimedSwitches(_map, _session), _session,
            new PlayerUseHooks(_ => { }, () => false, Message: messages.Add));

        // Act: the rifle's slot without it, then with it (out of ammo, say: nothing to say)
        use.UseSlotItem(7);
        _inventory.Give("Rifle", 1);
        use.UseSlotItem(7);

        // Assert
        Assert.That(messages, Is.EqualTo(new[] { "You don't have this weapon" }));
    }

    [Test]
    public void Holding_Use_Uses_The_Item_Every_So_Many_Tics()
    {
        // Arrange
        _inventory.Give("Detonator", 1);
        _session.Tics = 20;

        // Act / Assert
        _use.UseHeldItem();
        _use.UseHeldItem();
        Assert.That(Detonations, Is.Zero);
        _use.UseHeldItem();         // 60 tics
        Assert.That(Detonations, Is.EqualTo(1));
        _use.UseHeldItem();
        _use.ResetUseHeld();        // let go
        _use.UseHeldItem();
        _use.UseHeldItem();
        Assert.That(Detonations, Is.EqualTo(1));
    }

    [Test]
    public void An_Exit_Waits_While_A_Level_Objective_Blocks_It()
    {
        // Arrange: the objectives say no
        var use = new PlayerUse(_map, null!, _inventory, null!, new LevelAI(_map, null!, null!, _session), new TimedSwitches(_map, _session), _session,
            new PlayerUseHooks(_ => { }, () => false, ExitAllowed: () => false));

        // Act / Assert: refused, the level goes on
        Assert.That(use.ExitAction(secret: false), Is.False);
        Assert.That(_session.PlayState, Is.EqualTo(PlayState.StillPlaying));
    }

    [Test]
    public void A_Switch_Without_A_Lock_Or_With_Its_Item_Held_Isnt_Refused()
    {
        // Arrange
        _inventory.Give("RedKey", 1);

        // Act / Assert
        Assert.That(_use.SwitchKeys(new MapSwitchTranslation()), Is.Empty);
        Assert.That(_use.SwitchKeys(new MapSwitchTranslation { Lock = "RedKey" }), Is.EqualTo(new[] { "RedKey" }));
    }

    [Test]
    public void A_Switch_Locked_By_Two_Keys_Is_Used_With_Both()
    {
        // Arrange
        _inventory.Give("RedKey", 1);
        _inventory.Give("BlueKey", 1);

        // Act / Assert
        Assert.That(_use.SwitchKeys(new MapSwitchTranslation { Locks = ["RedKey", "BlueKey"] }), Is.EqualTo(new[] { "RedKey", "BlueKey" }));
    }

    [Test]
    public void A_Switch_Needing_Any_One_Of_Its_Locks_Is_Used_With_The_One_Held()
    {
        // Arrange
        _inventory.Give("BlueKey", 1);

        // Act / Assert
        Assert.That(_use.SwitchKeys(new MapSwitchTranslation { Locks = ["RedKey", "BlueKey"], LocksNeeded = 1 }), Is.EqualTo(new[] { "BlueKey" }));
    }

    // A wall ahead of the player (east) with a use trigger on it, and the trigger actions it runs
    // counted: A_PushWall stood in for (put back after), A_TestUse left unregistered
    private readonly List<Entities.TriggerActivation> _pushes = [];
    private Entities.MapTriggerRegistry.TriggerAction? _realPushWall;
    private bool _stoodIn;

    private static Dictionary<string, Entities.MapTriggerRegistry.TriggerAction> TriggerActions =>
        (Dictionary<string, Entities.MapTriggerRegistry.TriggerAction>)typeof(Entities.MapTriggerRegistry)
            .GetField("_actions", BindingFlags.NonPublic | BindingFlags.Static)!.GetValue(null)!;

    private void TriggerAhead(string action, bool repeat = false)
    {
        _map.MapWidth = _map.MapHeight = MapConstants.ClassicMapSize;
        typeof(MapManager).GetField("mapsegs", BindingFlags.NonPublic | BindingFlags.Instance)!
            .SetValue(_map, Enumerable.Range(0, MapManager.LevelPlanes).Select(_ => new ushort[MapConstants.ClassicMapArea]).ToArray());
        var data = new MapObjectTranslationAsset();
        data.Triggers[98] = new MapTriggerTranslation { Action = action, Repeat = repeat };
        typeof(MapManager).GetField("_levelMapData", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(_map, data);
        _map.TileMap[11, 10] = 1;
        _map.SetMapSpot(11, 10, 1, 98);

        TriggerActions.TryGetValue("A_PushWall", out _realPushWall);
        _stoodIn = true;
        Entities.MapTriggerRegistry.Register("A_PushWall", (activation, _) => { _pushes.Add(activation); return false; });
    }

    [TearDown]
    public void PutPushWallBack()
    {
        _pushes.Clear();            // one fixture for every test
        if (_exitStoodIn)
        {
            _exitStoodIn = false;
            if (_realExit != null)
                TriggerActions["A_Exit"] = _realExit;
            else
                TriggerActions.Remove("A_Exit");
        }
        if (!_stoodIn)
            return;
        _stoodIn = false;
        if (_realPushWall != null)
            TriggerActions["A_PushWall"] = _realPushWall;
        else
            TriggerActions.Remove("A_PushWall");
    }

    // An elevator switch (wall 21, thrown it's 22) at 11,10 with A_Exit stood in for (put back
    // after), ending the level as the real one does
    private Entities.MapTriggerRegistry.TriggerAction? _realExit;
    private bool _exitStoodIn;

    private MapSwitchTranslation ElevatorAhead(params string[] actions) => ElevatorAhead(exitGoes: true, actions);

    private MapSwitchTranslation ElevatorAhead(bool exitGoes, params string[] actions) => LockedElevatorAhead(exitGoes, "", actions);

    // Locked by lockItem, which it takes ("": not locked)
    private MapSwitchTranslation LockedElevatorAhead(bool exitGoes, string lockItem, params string[] actions)
    {
        var elevator = new MapSwitchTranslation { To = 22, Actions = [.. actions], Lock = lockItem, TakesKey = lockItem.Length > 0 };
        _map.MapWidth = _map.MapHeight = MapConstants.ClassicMapSize;
        typeof(MapManager).GetField("mapsegs", BindingFlags.NonPublic | BindingFlags.Instance)!
            .SetValue(_map, Enumerable.Range(0, MapManager.LevelPlanes).Select(_ => new ushort[MapConstants.ClassicMapArea]).ToArray());
        var data = new MapObjectTranslationAsset();
        data.Walls[21] = new MapTextureTranslation { North = "ELEV1", Switch = elevator };
        data.Walls[22] = new MapTextureTranslation { North = "ELEV2" };
        typeof(MapManager).GetField("_levelMapData", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(_map, data);
        _map.TileMap[11, 10] = 21;

        TriggerActions.TryGetValue("A_Exit", out _realExit);
        _exitStoodIn = true;
        Entities.MapTriggerRegistry.Register("A_Exit", (_, _) =>
        {
            if (!exitGoes)
                return false;           // refused: an objective left, say
            _session.PlayState = PlayState.Completed;
            return true;
        });
        return elevator;
    }

    [Test]
    public void An_Exit_Switch_Whose_Exit_Is_Refused_Stays_Unthrown()
    {
        // Arrange: the level's objectives keep the exit shut
        var elevator = ElevatorAhead(exitGoes: false, "A_Exit");

        // Act
        _use.UseSwitch(elevator, 11, 10, ControlDir.East);

        // Assert: still the elevator switch, to be used again once they're done
        Assert.That(_map.TileMap[11, 10], Is.EqualTo(21));
        Assert.That(_session.PlayState, Is.EqualTo(PlayState.StillPlaying));
        Assert.That(_map.ExitSwitch, Is.Empty);
    }

    [Test]
    public void A_Locked_Exit_Switch_Whose_Exit_Is_Refused_Keeps_Its_Key_With_The_Player()
    {
        // Arrange: an elevator that takes the red key, and objectives left
        _inventory.Give("RedKey", 1);
        var elevator = LockedElevatorAhead(exitGoes: false, "RedKey", "A_Exit");

        // Act
        _use.UseSwitch(elevator, 11, 10, ControlDir.East);

        // Assert: the key's still held for when they're done
        Assert.That(_inventory.Has("RedKey"), Is.True);
        Assert.That(_map.TileMap[11, 10], Is.EqualTo(21));
    }

    [Test]
    public void A_Switch_That_Ends_The_Level_Is_Remembered_As_It_Was()
    {
        // Arrange
        var elevator = ElevatorAhead("A_Exit");

        // Act
        _use.UseSwitch(elevator, 11, 10, ControlDir.East);

        // Assert: thrown, and remembered unthrown, for a kept hub level to put back
        Assert.That(_map.TileMap[11, 10], Is.EqualTo(22));
        Assert.That(_map.ExitSwitch, Is.EqualTo(new[] { (11, 10, false, 21) }));
    }

    [Test]
    public void A_Switch_That_Doesnt_End_The_Level_Isnt_Remembered()
    {
        // Arrange: a lever that only flips
        var lever = ElevatorAhead();

        // Act
        _use.UseSwitch(lever, 11, 10, ControlDir.East);

        // Assert
        Assert.That(_map.TileMap[11, 10], Is.EqualTo(22));
        Assert.That(_map.ExitSwitch, Is.Empty);
    }

    // A barrier switch (wall 21, thrown it's 22) at 11,10 that needs a link, as Aliens of Gold's,
    // with a use key whose sounds and messages are kept
    private readonly List<string> _messages = [];

    private (MapSwitchTranslation Switch, PlayerUse Use) LinkedSwitchAhead()
    {
        _messages.Clear();
        var plain = ElevatorAhead();
        var barrierSwitch = plain with { NeedsLink = true, UnlinkedMessage = "$BS_SWITCHNOTOPERATIONAL", UnlinkedSound = "bs/noway", Sound = "bs/switch" };
        _map.GetMapData().Walls[21] = new MapTextureTranslation { North = "SWITCH", Switch = barrierSwitch };
        var use = new PlayerUse(_map, null!, _inventory, null!, new LevelAI(_map, null!, null!, _session), new TimedSwitches(_map, _session), _session,
            new PlayerUseHooks(_sounds.Add, () => false, Message: _messages.Add));
        return (barrierSwitch, use);
    }

    [Test]
    public void A_Switch_That_Needs_A_Link_Is_Refused_With_Nothing_Linked()
    {
        // Arrange: untagged, no tag-link code on its tile
        var (barrierSwitch, use) = LinkedSwitchAhead();

        // Act
        use.UseSwitch(barrierSwitch, 11, 10, ControlDir.East);

        // Assert: not flipped, its refusal heard and shown, not its own sound
        Assert.That(_map.TileMap[11, 10], Is.EqualTo(21));
        Assert.That(_sounds, Is.EqualTo(new[] { "bs/noway" }));
        Assert.That(_messages, Is.EqualTo(new[] { "$BS_SWITCHNOTOPERATIONAL" }));
    }

    [Test]
    public void A_Switch_That_Needs_A_Link_Is_Thrown_When_Tagged()
    {
        // Arrange
        var (barrierSwitch, use) = LinkedSwitchAhead();
        _map.SetTag(11, 10, 0xffff);

        // Act
        use.UseSwitch(barrierSwitch, 11, 10, ControlDir.East);

        // Assert
        Assert.That(_map.TileMap[11, 10], Is.EqualTo(22));
        Assert.That(_sounds, Is.EqualTo(new[] { "bs/switch" }));
        Assert.That(_messages, Is.Empty);
    }

    [Test]
    public void A_Switch_That_Doesnt_Need_A_Link_Is_Thrown_Untagged()
    {
        // Arrange: as a barrier switch, but without needs-link (Wolf3D's and the mods')
        var (barrierSwitch, use) = LinkedSwitchAhead();
        var plain = barrierSwitch with { NeedsLink = false };

        // Act
        use.UseSwitch(plain, 11, 10, ControlDir.East);

        // Assert
        Assert.That(_map.TileMap[11, 10], Is.EqualTo(22));
        Assert.That(_messages, Is.Empty);
    }

    // Use down this frame, and the frame before too when held
    // Use's sounds heard, and a use key whose wall sound is sound (null: none) and which hears
    // a sound as still sounding while stillSounding says so
    private readonly List<string> _sounds = [];

    private PlayerUse ThuddingUse(string? sound, Func<string, bool>? stillSounding = null) =>
        new(_map, null!, _inventory, null!, new LevelAI(_map, null!, null!, _session), new TimedSwitches(_map, _session), _session,
            new PlayerUseHooks(_sounds.Add, () => false, UseWallSound: () => sound, SoundPlaying: stillSounding ?? (_ => false)));

    // A plain wall (id 5, no switch) ahead of the player, east
    private void WallAhead()
    {
        _map.MapWidth = _map.MapHeight = MapConstants.ClassicMapSize;
        typeof(MapManager).GetField("mapsegs", BindingFlags.NonPublic | BindingFlags.Instance)!
            .SetValue(_map, Enumerable.Range(0, MapManager.LevelPlanes).Select(_ => new ushort[MapConstants.ClassicMapArea]).ToArray());
        var data = new MapObjectTranslationAsset();
        data.Walls[5] = new MapTextureTranslation { North = "WALL" };
        typeof(MapManager).GetField("_levelMapData", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(_map, data);
        _map.TileMap[11, 10] = 5;
    }

    [Test]
    public void Use_At_A_Wall_Makes_The_Use_Wall_Sound()
    {
        // Arrange
        WallAhead();
        var use = ThuddingUse("world/hitwall");
        PressUse(held: false);

        // Act
        use.PressUse();

        // Assert
        Assert.That(_sounds, Is.EqualTo(new[] { "world/hitwall" }));
    }

    [Test]
    public void Use_Held_At_A_Wall_Thuds_Again_Only_Once_The_Last_Has_Stopped()
    {
        // Arrange: the first thud still sounding, then done
        WallAhead();
        bool sounding = false;
        var use = ThuddingUse("world/hitwall", _ => sounding);
        PressUse(held: false);
        use.PressUse();

        // Act
        sounding = true;
        PressUse(held: true);
        use.PressUse();
        sounding = false;
        PressUse(held: true);
        use.PressUse();

        // Assert
        Assert.That(_sounds, Is.EqualTo(new[] { "world/hitwall", "world/hitwall" }));
    }

    [Test]
    public void Use_At_A_Wall_Is_Quiet_Without_A_Use_Wall_Sound()
    {
        // Arrange: Wolf3D's way
        WallAhead();
        var use = ThuddingUse(null);
        PressUse(held: false);

        // Act
        use.PressUse();

        // Assert
        Assert.That(_sounds, Is.Empty);
    }

    [Test]
    public void A_Switch_Wall_Thuds_As_Well_As_Being_Thrown()
    {
        // Arrange: the elevator's switch (bstone thuds at every wall, whatever else use does there)
        ElevatorAhead("A_Exit");
        var use = ThuddingUse("world/hitwall");
        PressUse(held: false);

        // Act
        use.PressUse();

        // Assert
        Assert.That(_sounds, Is.EqualTo(new[] { "world/hitwall" }));
        Assert.That(_map.TileMap[11, 10], Is.EqualTo(22));
    }

    [Test]
    public void Use_At_A_Door_Or_Open_Floor_Doesnt_Thud()
    {
        // Arrange
        var use = ThuddingUse("world/hitwall");

        // Act: a door's tile, then open floor
        use.ThudAtWall(GameConstants.BitDoor | 3);
        use.ThudAtWall(0);

        // Assert
        Assert.That(_sounds, Is.Empty);
    }

    [Test]
    public void Use_Wall_Sound_Is_Unset_By_Default_And_Read_From_Game_Info()
    {
        Assert.That(new GameInfoAsset().Rules.UseWallSound, Is.Null);
        Assert.That(PFWolf.Loaders.YamlDataEntryLoader.Deserialize<GameInfoAsset>("use-wall-sound: world/hitwall\n").Rules.UseWallSound,
            Is.EqualTo("world/hitwall"));
    }

    private void PressUse(bool held)
    {
        var down = new Entities.TicCmd();
        down.SetDown(ButtonType.Use, true);
        _session.PlayerInput.Begin(held ? down : default);
        _session.PlayerInput.Begin(down);
    }

    [TestCase(false)]
    [TestCase(true)]
    public void A_Pushwall_Is_Pushed_By_A_Press_Or_By_Use_Held_Down_Coming_To_It(bool held)
    {
        // Arrange
        TriggerAhead("A_PushWall(\"world/pushwall\", \"world/noway\")");
        PressUse(held);

        // Act
        _use.PressUse();

        // Assert: held, it's told so (a refusal stays quiet)
        Assert.That(_pushes, Has.Count.EqualTo(1));
        Assert.That(_pushes[0].Held, Is.EqualTo(held));
        Assert.That((_pushes[0].TileX, _pushes[0].TileY, _pushes[0].Dir), Is.EqualTo((11, 10, ControlDir.East)));
    }

    [TestCase("A_PushWall(\"world/pushwall\")", true)]     // a pushwall that stays
    [TestCase("A_TestUse", false)]                          // anything else
    public void Other_Use_Triggers_Go_Off_Only_For_A_Fresh_Press(string action, bool repeat)
    {
        // Arrange
        TriggerAhead(action, repeat);
        PressUse(held: true);

        // Act
        _use.PressUse();

        // Assert
        Assert.That(_pushes, Is.Empty);
        Assert.That(_console.ToString(), Does.Not.Contain("'A_TestUse'"));
    }
}
