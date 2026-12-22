using PFWolf.Managers;

namespace PFWolf.Gameplay;

/*
=============================================================================

                                  CROUCHING

A player class with a `player.crouchheight` (how high its eyes are crouched, in texels) crouches
while the crouch button is held. The view eases down to it, and back up once it's let go; they
walk at `player.crouchspeed` of their usual speed (PlayerMovement.ControlMovement).

Crouched, a player can come up behind an enemy. Wolf3D's enemies notice anyone within a tile and a
half whichever way they face; one crouching they only see in front of them (Monster.CanSee), as
Midnight Assault's CheckSight did with everyone. In front of it, or making a noise, they're
noticed as ever. A weapon with `weapon.backstabcrouched` only back-stabs from a crouch
(PlayerAttacks.BackstabTarget).

Manning a mounted gun or riding a vehicle, they can't. A vehicle with a `vehicle.eyeheight` (a
mech's cockpit, up off the floor) has the view ease to that height as they get in, and back as
they get out, the same way.

=============================================================================
*/

internal sealed class Crouching(PlayerClassRules classes, GameSession session)
{
    /// <summary>How far the view goes down, or up, a tic (texels)</summary>
    internal const int DropPerTic = 2;

    /// <summary>The acting player's think: whether they're crouching now, and the view on its way down or up, crouching or in a vehicle</summary>
    internal void Tick()
    {
        var playerstate = session.PlayerState;
        int? height = classes.CrouchedEyeZ(playerstate);
        playerstate.Crouching = height != null && playerstate.Health > 0 && playerstate.Mount == null && playerstate.Vehicle == null
            && session.PlayerInput.IsPressed(ButtonType.Crouch);

        int standing = playerstate.EyeZ + playerstate.CrouchDrop - playerstate.VehicleRise;
        int target = playerstate.Crouching ? Math.Max(standing - height!.Value, 0) : 0;
        int step = DropPerTic * (int)session.Tics;
        playerstate.CrouchDrop += Math.Clamp(target - playerstate.CrouchDrop, -step, step);
        int rise = playerstate.Health > 0 && classes.VehicleEyeZ(playerstate) is { } seat ? seat - standing : 0;
        playerstate.VehicleRise += Math.Clamp(rise - playerstate.VehicleRise, -step, step);
        playerstate.EyeZ = standing - playerstate.CrouchDrop + playerstate.VehicleRise;
    }
}
