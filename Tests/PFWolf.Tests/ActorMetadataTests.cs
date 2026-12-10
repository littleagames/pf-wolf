using PFWolf.Assets;
using PFWolf.Entities.Actors;

namespace PFWolf.Tests;

public class ActorMetadataTests
{
    private const string Yaml = """
        Inventory:
          radius: 32
          flags: [PICKUP]
          properties:
            "inventory.maxamount": 1
            "inventory.interhubamount": 1
          states:
            Hide:
              - sprite: TNT1
                frames: [A]
                tics-per-frame: -1
        Key:
          parent: Inventory
          properties:
            "inventory.interhubamount": 0
        GoldKey:
          parent: Key
          flags: [COUNTITEM]
          states:
            Spawn:
              - sprite: GKEY
                frames: [A]
                tics-per-frame: -1
        Monster: {}
        Guard:
          parent: Monster
          properties:
            "monster.hitpoints": 25
          states:
            Spawn:
              - sprite: GARD
                frames: [A]
                tics-per-frame: 5
        """;

    [Test]
    public void A_Class_Made_Straight_From_Inventory_Is_An_Item()
    {
        // Arrange: a mod's documents, parent Inventory (abstract in C#)
        var metadata = ActorDefs.Metadata(Yaml, """
            Documents:
              parent: Inventory
              states:
                Spawn:
                  - sprite: DOCS
                    frames: [A]
                    tics-per-frame: -1
            """);

        // Act
        var documents = metadata.CreateActor("Documents", metadata.Actors["Documents"]);

        // Assert: built as a CustomInventory, which the player picks up
        Assert.That(documents, Is.InstanceOf<CustomInventory>());
        Assert.That(documents.Name, Is.EqualTo("Documents"));
    }

    [Test]
    public void CreateActor_Inherits_Properties_Nearest_First()
    {
        // Arrange
        var metadata = ActorDefs.Metadata(Yaml);

        // Act
        var key = metadata.CreateActor("GoldKey", metadata.Actors["GoldKey"]);

        // Assert: Key's interhubamount beats Inventory's
        Assert.That(key.Properties["inventory.interhubamount"].ToString(), Is.EqualTo("0"));
        Assert.That(key.Properties["inventory.maxamount"].ToString(), Is.EqualTo("1"));
    }

    [TestCase("Drum", 32)]
    [TestCase("LyingDrum", 32)]       // none of its own: its parent's
    [TestCase("SmallDrum", 16)]       // its own, over its parent's
    [TestCase("Lamp", 20)]            // its own, over a root's none
    [TestCase("TallLamp", 20)]        // its parent's, the nearest that gives one
    public void CreateActor_Takes_The_Nearest_Radius(string className, int radius)
    {
        // Arrange
        var metadata = ActorDefs.Metadata("""
            Decoration: {}
            Drum:
              radius: 32
            LyingDrum:
              parent: Drum
            SmallDrum:
              parent: Drum
              radius: 16
            Lamp:
              parent: Decoration
              radius: 20
            TallLamp:
              parent: Lamp
            """);

        // Act
        var actor = metadata.CreateActor(className, metadata.Actors[className]);

        // Assert
        Assert.That(actor.Radius, Is.EqualTo(radius));
    }

    [TestCase(false, "B", 5)]          // a jump (A_Jump, A_ReFire, self:jump) lands on the state's first frame
    [TestCase(true, "C", 5 + 7)]       // SetState, as id's NewState from an action: on from its second, with the first's tics
    public void A_State_Changed_From_An_Action_Lands_As_The_Change_Says(bool setState, string frame, int tics)
    {
        // Arrange: Spawn's action sends the actor to Away as its frame ends
        var action = setState ? "Test_SetStateAway" : "Test_JumpAway";
        ActorActionRegistry.Register(action, actor =>
        {
            if (setState)
                actor.SetState("Away");
            else
                actor.JumpTo(actor.ResolvedStates["Away"]);
        });
        var metadata = ActorDefs.Metadata($$"""
            Thing:
              states:
                Spawn:
                  - { sprite: THNG, frames: [A], tics-per-frame: 1, action: {{action}} }
                Away:
                  - { sprite: THNG, frames: [B], tics-per-frame: 5 }
                  - { sprite: THNG, frames: [C], tics-per-frame: 7 }
            """);
        var thing = metadata.CreateActor("Thing", metadata.Actors["Thing"]);

        // Act
        thing.TicCount = 0;
        thing.AdvanceFrames();

        // Assert
        Assert.That((thing.CurrentState!.FrameLetter, (int)thing.TicCount), Is.EqualTo((frame, tics)));
    }

    [Test]
    public void A_Modifier_That_Does_Nothing_Is_Warned_Of_Once_For_All_Its_Classes()
    {
        // Arrange: two lamps share their parent's Spawn, with its fast
        var metadata = ActorDefs.Metadata("""
            Lamp:
              states:
                Spawn:
                  - { sprite: LAMP, frames: [A, B], tics-per-frame: 5, modifiers: [bright, fast] }
            RedLamp:
              parent: Lamp
            BlueLamp:
              parent: Lamp
            """);
        var warnings = new List<string>();
        var sink = PFWolf.WarningLog.Sink;
        PFWolf.WarningLog.Sink = warnings.Add;

        // Act
        try
        {
            foreach (var name in new[] { "RedLamp", "BlueLamp", "Lamp" })
                metadata.CreateActor(name, metadata.Actors[name]);
        }
        finally
        {
            PFWolf.WarningLog.Sink = sink;
        }

        // Assert
        Assert.That(warnings, Is.EqualTo(new[] { "Actor RedLamp: in its Spawn state, the modifier fast does nothing (bright and lighten(level) are the only ones)" }));
    }

    [Test]
    public void A_BlakeMonster_Setting_On_Another_Enemy_Is_Warned_Of_Once_Where_Its_Written()
    {
        // Arrange: a Wolf3D-style guard given a BlakeMonster's range and flag (and a ~flag, which
        // takes one away and is fine), its child, and a BlakeMonster with the same, which reads them
        var metadata = ActorDefs.Metadata("""
            Monster: {}
            BlakeMonster:
              parent: Monster
            Guard:
              parent: Monster
              flags: [SMART, ~STEPBACK]
              properties:
                "monster.attackrange": 3
                health: 25
            Officer:
              parent: Guard
            Alien:
              parent: BlakeMonster
              flags: [SMART]
              properties:
                "monster.attackrange": 3
            """);
        var warnings = new List<string>();
        var sink = PFWolf.WarningLog.Sink;
        PFWolf.WarningLog.Sink = warnings.Add;

        // Act: each made twice, as two spawns would
        try
        {
            foreach (var name in new[] { "Officer", "Guard", "Alien", "Guard", "Officer", "Alien" })
                metadata.CreateActor(name, metadata.Actors[name]);
        }
        finally
        {
            PFWolf.WarningLog.Sink = sink;
        }

        // Assert
        Assert.That(warnings, Is.EquivalentTo(new[]
        {
            "Actor Guard: monster.attackrange is only for a BlakeMonster (parent: BlakeMonster), so it does nothing here",
            "Actor Guard: SMART is only for a BlakeMonster (parent: BlakeMonster), so it does nothing here",
        }));
    }

    [Test]
    public void CreateActor_Inherits_Flags_And_States()
    {
        // Arrange
        var metadata = ActorDefs.Metadata(Yaml);

        // Act
        var key = metadata.CreateActor("GoldKey", metadata.Actors["GoldKey"]);

        // Assert
        Assert.That(key.Flags, Is.SupersetOf(new[] { "COUNTITEM", "PICKUP" }));
        Assert.That(key.ResolvedStates.Keys, Is.SupersetOf(new[] { "Spawn", "Hide" }));
        Assert.That(key.Name, Is.EqualTo("GoldKey"));
    }

    [Test]
    public void CreateActor_Starts_On_Spawn()
    {
        // Arrange
        var metadata = ActorDefs.Metadata(Yaml);

        // Act
        var guard = metadata.CreateActor("Guard", metadata.Actors["Guard"]);

        // Assert
        Assert.That(guard.CurrentState, Is.SameAs(guard.ResolvedStates["Spawn"]));
        Assert.That(guard.TicCount, Is.EqualTo(5));
    }

    [Test]
    public void CreateActor_Makes_The_Nearest_Csharp_Class()
    {
        // Arrange
        var metadata = ActorDefs.Metadata(Yaml);

        // Act
        var guard = metadata.CreateActor("Guard", metadata.Actors["Guard"]);
        var key = metadata.CreateActor("Key", metadata.Actors["Key"]);

        // Assert
        Assert.That(guard, Is.InstanceOf<Monster>());
        Assert.That(key, Is.InstanceOf<Key>());
    }

    [Test]
    public void CreateActor_Refuses_A_Missing_Parent()
    {
        // Arrange
        var metadata = ActorDefs.Metadata("Orphan:\n  parent: Nobody\n");

        // Act / Assert
        Assert.Throws<Exception>(() => metadata.CreateActor("Orphan", metadata.Actors["Orphan"]));
    }

    [Test]
    public void CreateActor_Refuses_A_Parent_Cycle()
    {
        // Arrange
        var metadata = ActorDefs.Metadata("A:\n  parent: B\nB:\n  parent: A\n");

        // Act / Assert
        Assert.Throws<Exception>(() => metadata.CreateActor("A", metadata.Actors["A"]));
    }

    [Test]
    public void A_Later_Class_Replaces_One_Of_The_Same_Name()
    {
        // Arrange
        var metadata = ActorDefs.Metadata(Yaml, """
            Guard:
              parent: Monster
              properties:
                "monster.speed": 3
            """);

        // Act / Assert
        Assert.That(metadata.TryGetProperty("Guard", "monster.hitpoints", out _), Is.False);
        Assert.That(metadata.GetIntProperty("Guard", "monster.speed", 0), Is.EqualTo(3));
    }

    [Test]
    public void Extend_Changes_The_Class_Loaded_Before_It()
    {
        // Arrange
        var metadata = ActorDefs.Metadata(Yaml, """
            Guard:
              extend: true
              flags: [AMBUSH]
              properties:
                "monster.speed": 3
                "monster.hitpoints": 50
            """);

        // Act
        var guard = metadata.Actors["Guard"];

        // Assert
        Assert.That(guard.Parent, Is.EqualTo("Monster"));
        Assert.That(guard.States.Keys, Does.Contain("Spawn"));
        Assert.That(guard.Flags, Does.Contain("AMBUSH"));
        Assert.That(metadata.GetIntProperty("Guard", "monster.hitpoints", 0), Is.EqualTo(50));
        Assert.That(metadata.GetIntProperty("Guard", "monster.speed", 0), Is.EqualTo(3));
    }

    [Test]
    public void Extend_Of_A_New_Class_Just_Adds_It()
    {
        // Arrange
        var metadata = ActorDefs.Metadata("New:\n  extend: true\n  radius: 10\n");

        // Act / Assert
        Assert.That(metadata.Actors["New"].Radius, Is.EqualTo(10));
    }

    [Test]
    public void A_Smart_Anim_Frame_Loses_The_Frames_Tics_Every_Tic_And_Ends_The_Tic_After()
    {
        // Arrange: Aliens of Gold's dying floating bomb, 30 a frame (DOS AnimateOfsObj, once a tic)
        var metadata = ActorDefs.Metadata("""
            Thing:
              states:
                Spawn:
                  - { sprite: THNG, frames: [A, B], tics-per-frame: 30, smart-anim: true }
                  - { sprite: THNG, frames: [C], tics-per-frame: -1 }
            """);
        var thing = metadata.CreateActor("Thing", metadata.Actors["Thing"]);
        thing.SetState("Spawn");

        // Act: three frames of 5 tics
        var seen = new List<(string, int)>();
        for (int frame = 0; frame < 3; frame++)
        {
            thing.SmartTicks(5);
            seen.Add((thing.CurrentState!.FrameLetter, thing.SmartCount));
        }

        // Assert: 30 down to 5; then 0, on to B, and down to 15; then down to 0 and on to C
        Assert.That(seen.Take(2), Is.EqualTo(new[] { ("A", 5), ("B", 15) }));
        Assert.That(seen[2].Item1, Is.EqualTo("C"));
    }

    private const string SmartBlast = """
        Thing:
          states:
            Spawn:
              - { sprite: THNG, frames: [A], tics-per-frame: -1 }
            Death:
              - { sprite: THNG, frames: [B, C, D], tics-per-frame: 4, smart-anim: true }
              - { sprite: THNG, frames: [E], tics-per-frame: -1 }
        """;

    [Test]
    public void An_Anim_Delay_Takes_The_Place_Of_Each_Smart_Anim_Frames_Own_Tics()
    {
        // Arrange: a grenade's blast rolled 9 (bstone's InitSmartSpeedAnim 3 + (rnd & 7))
        var metadata = ActorDefs.Metadata(SmartBlast);
        var thing = metadata.CreateActor("Thing", metadata.Actors["Thing"]);
        thing.AnimDelay = 9;

        // Act
        thing.SetState("Death");
        var first = thing.SmartCount;
        for (int tic = 0; tic < 10; tic++)
            thing.SmartTicks(1);

        // Assert: 9, not the frame's 4; ten tics later (9 counted down, then the tic after) on to C, 9 again
        Assert.That(first, Is.EqualTo(9));
        Assert.That((thing.CurrentState!.FrameLetter, thing.SmartCount), Is.EqualTo(("C", 9)));
    }

    [Test]
    public void Without_An_Anim_Delay_A_Smart_Anim_Frame_Keeps_Its_Own_Tics()
    {
        var metadata = ActorDefs.Metadata(SmartBlast);
        var thing = metadata.CreateActor("Thing", metadata.Actors["Thing"]);

        thing.SetState("Death");

        Assert.That(thing.AnimDelay, Is.EqualTo(-1));
        Assert.That(thing.SmartCount, Is.EqualTo(4));
    }

    [TestCase((short)-1)]
    [TestCase((short)0)]
    [TestCase((short)10)]
    public void A_Saved_Smart_Anim_Frame_Keeps_Its_Countdown_And_Its_Anim_Delay(short delay)
    {
        // Arrange: part way through a frame
        var metadata = ActorDefs.Metadata(SmartBlast);
        var thing = metadata.CreateActor("Thing", metadata.Actors["Thing"]);
        thing.AnimDelay = delay;
        thing.SetState("Death");
        thing.SmartTicks(1);
        var copy = metadata.CreateActor("Thing", metadata.Actors["Thing"]);

        // Act
        ActorSnapshot.Capture(thing).ApplyTo(copy);

        // Assert
        Assert.That((copy.CurrentState!.FrameLetter, copy.SmartCount, copy.AnimDelay),
            Is.EqualTo((thing.CurrentState!.FrameLetter, thing.SmartCount, delay)));
    }
}
