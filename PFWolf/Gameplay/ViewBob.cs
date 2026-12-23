using PFWolf.Entities.Actors;

namespace PFWolf.Gameplay;

/*
====================
=
= ViewBob
=
= The view dipping with each step of a vehicle that walks (a mech): its class's
= `vehicle.eyebob`, in texels, as deep as it goes. It keeps time with the RideSee state (or
= RideSeeMissile, firing) its body plays (Gameplay/PlayerBodies.cs): lowest as a frame with an action ends, which is where
= a footfall's sound is, and level half way between one and the next. A RideSee with no actions
= dips once each time round. Standing still, or out of the vehicle, the view settles level.
=
= Only the player's own view, and only as it's drawn (Camera.EyeZ): nothing in the game reads
= it, so it isn't saved, sent or in demos. Game Options' Vehicle View Bob switches it off.
=
====================
*/

internal sealed class ViewBob(InventoryManager inventory, GameSession session, Func<bool> enabled)
{
    const int SettleTics = 12;      // from the bottom of a step to level, once stopped

    double dip;
    double depth;                   // the last vehicle's vehicle.eyebob, to settle from

    /// <summary>How far the view is down for the step now, in texels</summary>
    internal int Dip => (int)Math.Round(dip);

    /// <summary>After the bodies have moved on by these tics</summary>
    internal void Tick(uint tics)
    {
        var player = session.LocalPlayer;
        int bob = enabled() && player is { Vehicle: { } vehicle, Health: > 0 }
            ? Math.Clamp(inventory.GetIntProperty(vehicle, "vehicle.eyebob", 0), 0, GameConstants.MaxEye) : 0;
        if (bob > 0 && player.Body is { CurrentState.StateName: { } state } body
            && (state.Equals("RideSee", StringComparison.OrdinalIgnoreCase) || state.Equals(PlayerBodies.RideFiring, StringComparison.OrdinalIgnoreCase))
            && StepDepth(body, state) is { } share)
        {
            // Quick to catch up, so setting off part way down a step isn't a jolt
            depth = bob;
            dip += Math.Clamp(bob * share - dip, -bob / 2.0 * tics, bob / 2.0 * tics);
            return;
        }
        dip = Math.Max(dip - depth / SettleTics * tics, 0);
    }

    // The steps of a RideSee (or RideSeeMissile) state, by its first frame: when each frame starts, when the feet
    // land, and how long once round is; null for one that never comes round
    sealed record Steps(Dictionary<ActorStateFrame, int> Starts, List<int> Landings, int Length);
    readonly Dictionary<ActorStateFrame, Steps?> stepsOf = new(ReferenceEqualityComparer.Instance);

    // How far down its step a body is, 0 (level) to 1 (the foot landing); null when it has no steps
    double? StepDepth(Entities.Actors.Actor body, string state)
    {
        if (!body.ResolvedStates.TryGetValue(state, out var first))
            return null;
        if (!stepsOf.TryGetValue(first, out var steps))
            stepsOf[first] = steps = FindSteps(first);
        if (steps == null || !steps.Starts.TryGetValue(body.CurrentState!, out int start))
            return null;

        int now = start + Math.Clamp(body.CurrentState!.TicTime - body.TicCount, 0, body.CurrentState.TicTime);
        int before = int.MinValue, after = int.MaxValue;
        foreach (int landing in steps.Landings)
            foreach (int at in new[] { landing - steps.Length, landing, landing + steps.Length })     // last time round, and next
            {
                if (at <= now)
                    before = Math.Max(before, at);
                else
                    after = Math.Min(after, at);
            }
        return (1 + Math.Cos((now - before) * 2 * Math.PI / (after - before))) / 2;
    }

    static Steps? FindSteps(ActorStateFrame first)
    {
        var starts = new Dictionary<ActorStateFrame, int>(ReferenceEqualityComparer.Instance);
        var landings = new SortedSet<int>();
        int time = 0;
        var frame = first;
        while (frame != null && !starts.ContainsKey(frame))
        {
            if (frame.HoldsForever)
                return null;
            starts[frame] = time;
            time += frame.TicTime;
            if (!string.IsNullOrWhiteSpace(frame.Action))
                landings.Add(time);
            frame = frame.Next;
        }
        if (!ReferenceEquals(frame, first) || time == 0)
            return null;
        if (landings.Count == 0)
            landings.Add(time);
        return new Steps(starts, [.. landings], time);
    }
}
