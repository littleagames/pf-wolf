using PFWolf.Configuration;
using PFWolf.Constants;

namespace PFWolf.Tests;

/// <summary>The view dipping with a walking vehicle's steps (Gameplay/ViewBob.cs, vehicle.eyebob)</summary>
public class ViewBobTests
{
    // The Vehicles Demo mech's steps: its feet land 14 and 38 tics into its 48
    private const string Yaml = """
        Mech:
          properties:
            vehicle.eyebob: 4
          states:
            Spawn: [ MECH A -1 ]
            Ride: [ MECH A -1 ]
            RideSee:
              - frame: MECH A 14
                action: A_ActiveSound
              - frame: MECH A 0
                action: A_Quake(7, 7, "own")
              - MECH B 10
              - frame: MECH C 14
                action: A_ActiveSound
              - frame: MECH D 10
                next-state: RideSee
            RideSeeMissile:
              - frame: MECH E 14
                action: A_ActiveSound
              - frame: MECH F 10
                next-state: RideSeeMissile
        Silent:
          properties:
            vehicle.eyebob: 4
          states:
            Spawn: [ MECH A -1 ]
            RideSee:
              - frame: MECH AB 10
                next-state: RideSee
        Jeep:
          states:
            Spawn: [ JEEP A -1 ]
            RideSee:
              - frame: JEEP AB 10
                next-state: RideSee
        """;

    private GameSession _session = null!;
    private ViewBob _bob = null!;
    private bool _enabled;

    [SetUp]
    public void Make()
    {
        _session = new GameSession { Tics = 1 };
        _session.PlayerState.Health = 100;
        _session.PlayerState.Pawn = new Entities.Actors.PlayerPawn { State = _session.PlayerState };
        _enabled = true;
    }

    private void Ride(string vehicle)
    {
        var inventory = new InventoryManager(ActorDefs.Metadata(Yaml));
        _session.PlayerState.Vehicle = vehicle;
        _session.PlayerState.Body = inventory.CreateActor(vehicle);
        _bob = new ViewBob(inventory, _session, () => _enabled);
    }

    // The dip with the body so many tics into its steps, reached a tic at a time from the last landing or so
    private int DipAt(params (string Frame, int Into)[] ticks)
    {
        var body = _session.PlayerState.Body!;
        foreach (var (letter, into) in ticks)
        {
            var frame = body.ResolvedStates["RideSee"];
            while (frame.FrameLetter != letter || frame.TicTime == 0)
                frame = frame.Next!;
            body.ArmState(frame);
            body.TicCount = (short)(frame.TicTime - into);
            for (int i = 0; i < 10; i++)        // long enough to catch up
                _bob.Tick(1);
        }
        return _bob.Dip;
    }

    [TestCase("A", 13, 4)]
    [TestCase("B", 0, 4)]           // the first foot lands (14)
    [TestCase("C", 2, 0)]           // half way to the next (26)
    [TestCase("D", 0, 4)]           // the other lands (38)
    [TestCase("A", 2, 0)]           // and half way on again, over the end of the state (50)
    [TestCase("B", 6, 2)]           // a quarter of the way (20)
    public void The_View_Is_Lowest_As_Each_Foot_Lands(string frame, int into, int dip)
    {
        Ride("Mech");
        Assert.That(DipAt((frame, into)), Is.EqualTo(dip));
    }

    [Test]
    public void Steps_With_No_Actions_Dip_Once_Each_Time_Round()
    {
        Ride("Silent");
        Assert.That((DipAt(("A", 0)), DipAt(("B", 0))), Is.EqualTo((4, 0)));
    }

    [Test]
    public void The_View_Dips_With_Its_Steps_While_It_Fires_Too()
    {
        // Arrange: a foot landing as it fires on the move
        Ride("Mech");
        var body = _session.PlayerState.Body!;
        body.SetState(PlayerBodies.RideFiring);
        body.ArmState(body.CurrentState!.Next!);

        // Act
        for (int i = 0; i < 10; i++)
            _bob.Tick(1);

        // Assert
        Assert.That(_bob.Dip, Is.EqualTo(4));
    }

    [Test]
    public void It_Settles_Level_Once_Stopped()
    {
        // Arrange: at the bottom of a step
        Ride("Mech");
        DipAt(("B", 0));

        // Act: standing
        _session.PlayerState.Body!.SetState("Ride");
        _bob.Tick(3);
        int soon = _bob.Dip;
        _bob.Tick(9);

        // Assert
        Assert.That((soon, _bob.Dip), Is.EqualTo((3, 0)));
    }

    [Test]
    public void Nothing_Dips_Switched_Off_Or_In_A_Vehicle_With_No_Eyebob()
    {
        Ride("Jeep");
        Assert.That(DipAt(("A", 0)), Is.Zero);
        Ride("Mech");
        _enabled = false;
        Assert.That(DipAt(("B", 0)), Is.Zero);
    }

    [Test]
    public void Only_The_Players_Own_View_Dips_And_Not_Their_Eyes()
    {
        // Arrange
        _session.PlayerState.EyeZ = 54;
        _session.Camera.StepDip = () => 4;

        // Act / Assert
        Assert.That((_session.Camera.EyeZ, _session.PlayerState.EyeZ), Is.EqualTo((50, 54)));
        _session.Camera.WantsChase = () => true;
        Assert.That(_session.Camera.EyeZ, Is.EqualTo(GameConstants.MaxEye), "from behind, it's steady");
        _session.Camera.WantsChase = null;
        _session.Camera.Follow(new Entities.Actors.Monster { Name = "Guard" });
        Assert.That(_session.Camera.EyeZ, Is.EqualTo(GameConstants.EyeDefault));
    }

    [Test]
    public void The_Option_Is_On_Until_Switched_Off()
    {
        var options = new GameOptions();
        Assert.That(options.VehicleViewBob, Is.True);
        options.Toggle(GameOption.VehicleViewBob);
        Assert.That(options.VehicleViewBob, Is.False);
    }
}
