using PFWolf.Assets;

namespace PFWolf.Entities.Actors;

/// <summary>
/// How an actordefs class gets what its parents have: their flags, and their properties, states
/// and radius where it hasn't its own, the nearest parent's first. Shared by the game, which builds
/// actors this way (ActorMetadata.CreateActor), and the editor, which shows the classes as the game
/// has them.
/// </summary>
public static class ActorInheritance
{
    /// <summary>
    /// The class's parents, nearest first, as far as they go: a parent that isn't a class ends the
    /// line there, except the class's own, which is an error, as is a class that is its own ancestor
    /// </summary>
    /// <exception cref="Exception">Its parent isn't a class, or the line comes back round to a class in it</exception>
    public static List<(string Name, ActorData Data)> Ancestors(string name, ActorData actor, IReadOnlyDictionary<string, ActorData> actors)
    {
        var ancestors = new List<(string, ActorData)>();
        if (string.IsNullOrWhiteSpace(actor.Parent))
            return ancestors;
        if (!actors.TryGetValue(actor.Parent, out var parent))
            throw new Exception($"Parent actor {actor.Parent} not found");

        var visited = new HashSet<string> { name };
        for (var (currentName, current) = (actor.Parent, (ActorData?)parent); current != null;)
        {
            if (!visited.Add(currentName ?? ""))
                throw new Exception("Circular reference detected");
            ancestors.Add((currentName ?? "", current));

            if (string.IsNullOrWhiteSpace(current.Parent) || !actors.TryGetValue(current.Parent, out var next))
                (currentName, current) = ("", null);
            else
                (currentName, current) = (current.Parent, next);
        }
        return ancestors;
    }

    /// <summary>
    /// A copy of the class with what its parents give it, as the game builds it, leaving the
    /// class's own data as it is (the editor's, which it shows as written)
    /// </summary>
    /// <exception cref="Exception">As <see cref="Ancestors"/></exception>
    public static ActorData Merged(string name, ActorData actor, IReadOnlyDictionary<string, ActorData> actors)
    {
        var copy = new ActorData
        {
            States = new(actor.States),
            Radius = actor.Radius,
            Flags = [.. actor.Flags],
            Parent = actor.Parent,
            Properties = new(actor.Properties),
            Extend = actor.Extend,
        };
        Inherit(copy, [.. Ancestors(name, actor, actors).Select(ancestor => ancestor.Data)]);
        return copy;
    }

    /// <summary>
    /// Gives <paramref name="actor"/> what its <paramref name="ancestors"/> (nearest first) have: each
    /// property, state and the radius it hasn't got, from the nearest that has it (Key's
    /// "inventory.interhubamount" beats Inventory's), and every flag. Changes the class's data, as
    /// the game always has.
    /// </summary>
    public static void Inherit(ActorData actor, IReadOnlyList<ActorData> ancestors)
    {
        foreach (var ancestor in ancestors)
        {
            if (actor.Radius == 0)
                actor.Radius = ancestor.Radius;      // the nearest that gives one

            foreach (var (key, value) in ancestor.Properties)
                actor.Properties.TryAdd(key, value);

            foreach (var (state, frames) in ancestor.States)
                actor.States.TryAdd(state, frames);
        }

        // Flags from the root down, then the class's own, where a ~FLAG takes away the one an
        // ancestor gave. The ~FLAG stays in the set (HasFlag never matches it), so a class built
        // from this one, once it's been inherited into, still loses the flag.
        var own = actor.Flags.ToList();
        actor.Flags.Clear();
        for (int i = ancestors.Count - 1; i >= 0; i--)
            ApplyFlags(actor.Flags, ancestors[i].Flags);
        ApplyFlags(actor.Flags, own);
    }

    // Adds each flag to the set, or, written ~FLAG, takes the flag out (and a nearer class's
    // FLAG puts back one an ancestor took away)
    private static void ApplyFlags(HashSet<string> flags, IEnumerable<string> incoming)
    {
        foreach (var flag in incoming.ToList())
        {
            if (flag.StartsWith('~'))
            {
                var name = flag[1..];
                flags.RemoveWhere(f => f.Equals(name, StringComparison.OrdinalIgnoreCase));
                flags.Add(flag);
            }
            else
            {
                flags.RemoveWhere(f => f.Equals("~" + flag, StringComparison.OrdinalIgnoreCase));
                flags.Add(flag);
            }
        }
    }
}
