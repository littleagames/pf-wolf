using PFWolf.Constants;
using PFWolf.Managers;

namespace PFWolf.Gameplay;

/// <summary>What falling needs from the game</summary>
/// <param name="FallDamage">game-info fall-damage: hit points for each story fallen past the first (0: falls don't hurt)</param>
/// <param name="HurtPlayer">Hurts a player who's landed</param>
/// <param name="HurtMonster">Hurts an enemy that's landed</param>
/// <param name="Landed">Something's landed (a thud), having fallen so many stories</param>
internal sealed record FallHooks(
    Func<int>? FallDamage = null,
    Action<Entities.Actors.PlayerPawn, int>? HurtPlayer = null,
    Action<Entities.Actors.Monster, int>? HurtMonster = null,
    Action<Entities.Actors.Actor, int>? Landed = null);

/*
=============================================================================

                                    FALLING

A player or an enemy with no floor under it on its story (walked off a roof or the bridge, or a
lift gone from under it) falls to the floor under it (MapManager.FloorStoryUnder: the top of the
highest block under it, a ramp, or the ground), faster each tic. On the way it's drawn and sees
from how far it's dropped (FallZ, in MapManager.FloorRise, as a lift's ride is); its story goes
down a story when it's half way through one, so it's never more than half a story off its
story's floor. Landing, it takes game-info fall-damage for each story fallen past the first.
On story 1 there's nothing to fall to: a level on the ground plays as it always has.

=============================================================================
*/

internal sealed class Falling(MapManager map)
{
    internal const double Gravity = 0.5;        // texels a tic, each tic
    internal const double Terminal = 16;        // texels a tic at most

    /// <summary>What falling needs from the game: set once it's made (MapManager makes it)</summary>
    internal FallHooks Hooks { get; set; } = new();

    /// <summary>A tic of a player's or an enemy's fall, if it has nothing under it (after its think)</summary>
    internal void Tick(Entities.Actors.Actor ob, uint tics)
    {
        int story = map.StoryOf(ob);
        if (story <= 1 && !ob.Falling)
            return;                     // the ground: nothing to fall to (most levels, every tic)
        if (ob.IsRemoved || map.Lifts.Moving.Count > 0 && map.Lifts.Riding(ob) != null)
            return;                     // a lift carries it

        int floor = map.FloorStoryUnder(ob.TileX, ob.TileY, story);
        if (!ob.Falling)
        {
            if (floor >= story)
                return;                 // standing on something
            ob.FallFrom = story;        // off it goes
        }

        ob.FallSpeed = Math.Min(ob.FallSpeed + Gravity * tics, Terminal);
        ob.FallZ -= ob.FallSpeed * tics;
        while (ob.FallZ < -GameConstants.TextureSize / 2 && story > floor)
        {
            story--;                    // half way down a story: on the one under it
            ob.FallZ += GameConstants.TextureSize;
        }
        ob.Story = map.OwnStory(story);

        if (story <= floor && ob.FallZ <= 0)
            Land(ob, floor);
    }

    // Down on the floor: stopped, and hurt by the fall past its first story
    void Land(Entities.Actors.Actor ob, int floor)
    {
        int fallen = Math.Max(ob.FallFrom - floor, 0);
        (ob.FallZ, ob.FallSpeed, ob.FallFrom) = (0, 0, 0);
        Hooks.Landed?.Invoke(ob, fallen);
        int damage = (fallen - 1) * (Hooks.FallDamage?.Invoke() ?? 0);
        if (damage <= 0)
            return;
        if (ob is Entities.Actors.PlayerPawn pawn)
            Hooks.HurtPlayer?.Invoke(pawn, damage);
        else if (ob is Entities.Actors.Monster monster && monster.Hitpoints > 0)
            Hooks.HurtMonster?.Invoke(monster, damage);
    }
}
