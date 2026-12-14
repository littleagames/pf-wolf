using YamlDotNet.RepresentationModel;

namespace PFWolf.Loaders;

/// <summary>
/// game-info.yaml as written before 0.9.5, read as it's written now: settings that were keys of
/// their own at the root (death-fade-style: fizzle) are grouped by what they're about
/// (fades: { death: { style: fizzle } }). A file can mix the two; a setting given both ways in
/// one file is the grouped way's. Each file is written this way before files are laid over each
/// other, so a mod's death-fade-style changes the game's fades: death: style.
/// </summary>
public static class GameInfoFormerKeys
{
    /// <summary>Each former root key, and where it is now</summary>
    public static readonly IReadOnlyDictionary<string, string[]> Moves = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
    {
        ["screen-fade-style"] = ["fades", "screen", "style"],
        ["screen-fade-tics"] = ["fades", "screen", "tics"],
        ["menu-fade-style"] = ["fades", "menu", "style"],
        ["menu-fade-tics"] = ["fades", "menu", "tics"],
        ["menu-fade-color"] = ["fades", "menu", "color"],
        ["level-fade-style"] = ["fades", "level", "style"],
        ["level-fade-tics"] = ["fades", "level", "tics"],
        ["death-fade-style"] = ["fades", "death", "style"],
        ["death-fade-tics"] = ["fades", "death", "tics"],
        ["death-fade-color"] = ["fades", "death", "color"],
        ["death-turn-speed"] = ["death", "turn-speed"],
        ["death-drop-height"] = ["death", "drop-height"],
        ["death-drop-speed"] = ["death", "drop-speed"],
        ["death-hold-tics"] = ["death", "hold-tics"],
        ["death-keeps"] = ["death", "keeps"],
        ["death-restores-level-start"] = ["death", "restores-level-start"],
        ["quick-load-after-death"] = ["death", "quick-load"],
        ["menu-cursor"] = ["menu", "cursor"],
        ["menu-backdrop"] = ["menu", "backdrop"],
        ["menu-stripe"] = ["menu", "stripe"],
        ["menu-easter-eggs"] = ["menu", "easter-eggs"],
        ["menu-message"] = ["menu", "message"],
        ["intro-music"] = ["music", "intro"],
        ["menu-music"] = ["music", "menu"],
        ["high-scores-music"] = ["music", "high-scores"],
        ["level-start-message"] = ["level-start", "message"],
        ["level-start-message-after-death"] = ["level-start", "message-after-death"],
        ["level-start-text"] = ["level-start", "text"],
        ["level-start-tics"] = ["level-start", "tics"],
        ["pushwall-distance"] = ["pushwalls", "distance"],
        ["pushwall-speed"] = ["pushwalls", "speed"],
        ["pushwall-joins-areas"] = ["pushwalls", "joins-areas"],
        ["demo-skill"] = ["demos", "skill"],
        ["demo-format"] = ["demos", "format"],
        ["blast-player-damage"] = ["blasts", "player-damage"],
        ["blasts-through-moving-doors"] = ["blasts", "through-moving-doors"],
        ["blast-flash"] = ["blasts", "flash"],
        ["areas-follow-player"] = ["rules", "areas-follow-player"],
        ["areas-mark-player"] = ["rules", "areas-mark-player"],
        ["noise-carries-over"] = ["rules", "noise-carries-over"],
        ["weapon-frame-per-tic"] = ["rules", "weapon-frame-per-tic"],
        ["actors-during-turns"] = ["rules", "actors-during-turns"],
        ["close-door-on-leave"] = ["rules", "close-door-on-leave"],
        ["missiles-step-each-tic"] = ["rules", "missiles-step-each-tic"],
        ["teleport-to-floor-start"] = ["rules", "teleport-to-floor-start"],
        ["use-wall-sound"] = ["rules", "use-wall-sound"],
    };

    /// <summary>
    /// Writes a game-info tree as it's written now; true when anything changed. A former key's
    /// value goes in its place in the group, tags and all (death-fade-style: !remove), unless the
    /// file gives that place itself; a group key tagged (fades: !replace) takes the former keys'
    /// values into it too.
    /// </summary>
    public static bool Rename(YamlMappingNode root)
    {
        var former = root.Children.Where(entry => entry.Key is YamlScalarNode { Value: { } key } && Moves.ContainsKey(key)).ToList();
        if (former.Count == 0)
            return false;

        foreach (var (key, value) in former)
        {
            root.Children.Remove(key);
            var path = Moves[((YamlScalarNode)key).Value!];
            var parent = root;
            for (int i = 0; i < path.Length - 1 && parent != null; i++)
            {
                var step = new YamlScalarNode(path[i]);
                if (!parent.Children.TryGetValue(step, out var next))
                    parent.Children.Add(step, next = new YamlMappingNode());
                else if (next is YamlScalarNode { Value: null or "" or "~" } blank && blank.Tag.IsEmpty)
                    parent.Children[step] = next = new YamlMappingNode();   // a group key with nothing under it yet
                parent = next as YamlMappingNode;   // a group given as something else (fades: !remove) wins
            }
            var leaf = new YamlScalarNode(path[^1]);
            if (parent != null && !parent.Children.ContainsKey(leaf))
                parent.Children.Add(leaf, value);
        }
        return true;
    }

    /// <summary>The former root key a setting had (fades death style -> death-fade-style), or null</summary>
    public static string? FormerKeyOf(IReadOnlyList<string> path)
        => Moves.FirstOrDefault(move => move.Value.SequenceEqual(path, StringComparer.OrdinalIgnoreCase)).Key;
}
