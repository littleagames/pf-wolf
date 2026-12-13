using PFWolf.Loaders;
using YamlDotNet.Core.Events;
using YamlDotNet.RepresentationModel;

namespace PFWolf.Editor.Editing;

/// <summary>What a state does after its last frame</summary>
public enum StateEnd
{
    /// <summary>Back to its own first frame (what a state with no ending does)</summary>
    Loop,
    /// <summary>Its last frame again, for good (stop)</summary>
    Stop,
    /// <summary>On to another state (next-state, goto)</summary>
    Next,
}

/// <summary>
/// One frame of a state as the actor window edits it: a sprite frame for a number of tics, with
/// what it runs. Light and particles are kept as written (YAML); LoopSound is its loop-sound, as written;
/// RandomTics its random-tics and SmartAnim its smart-anim, as written, kept though the window doesn't edit them.
/// </summary>
public sealed record FrameSpec(string Sprite, string Letter, string Tics, string? Think = null, string? Action = null,
    IReadOnlyList<string>? Modifiers = null, YamlNode? Light = null, YamlNode? Particles = null, string? LoopSound = null,
    string? RandomTics = null, string? SmartAnim = null)
{
    public IReadOnlyList<string> ModifierList => Modifiers ?? [];

    /// <summary>Everything but the letter the same: written as one entry with both letters</summary>
    public bool GroupsWith(FrameSpec other)
        => Sprite == other.Sprite && Tics == other.Tics && Think == other.Think && Action == other.Action
           && ModifierList.SequenceEqual(other.ModifierList) && SameNode(Light, other.Light) && SameNode(Particles, other.Particles)
           && LoopSound == other.LoopSound && RandomTics == other.RandomTics && SmartAnim == other.SmartAnim;

    private static bool SameNode(YamlNode? a, YamlNode? b)
        => a == null ? b == null : b != null && Definitions.YamlNodes.Equal(a, b);
}

/// <summary>A state as the actor window edits it: its frames, one a letter, and how it ends</summary>
public sealed class StateSpec
{
    public List<FrameSpec> Frames { get; init; } = [];
    public StateEnd End { get; set; }

    /// <summary>The state it goes on to, when it ends so</summary>
    public string? Next { get; set; }

    /// <summary>
    /// Written with frame lines (GARD A 10, frame: GARD B 10, goto Chase) rather than sprite/frames/
    /// tics-per-frame entries: so if it was read with any (docs/dev/short-frames-plan.md)
    /// </summary>
    public bool Short { get; set; }

    public StateSpec Clone() => new() { Frames = [.. Frames], End = End, Next = Next, Short = Short };
}

/// <summary>
/// An actordefs state read into single frames and written back, as the game reads it
/// (StateDataNodeDeserializer, ActorStateResolver): entries of frames, each letter one frame; how
/// it ends is the last entry's next-state, else the first marker after it (stop, loop, goto), else
/// a loop. Frames next to each other alike but for the letter are written as one entry, as the
/// files write them. A next-state or marker that's never reached (on an entry before the last)
/// does nothing in the game, and is left out. Entries can be frame lines too (GARD A 10, frame:
/// GARD B 10, goto Chase): a state read with any is written back with them (<see cref="StateSpec.Short"/>).
/// </summary>
public static class StateFrames
{
    public static StateSpec Read(YamlNode? node)
    {
        var spec = new StateSpec();
        if (node is not YamlSequenceNode entries)
            return spec;

        // How it ends: settled by the last frame entry's next-state, or the first marker after it
        (StateEnd End, string? Next)? ending = null;
        foreach (var entry in entries.Children)
        {
            if (entry is YamlScalarNode { Value: var scalar })
            {
                var text = scalar?.Trim() ?? "";
                if (FrameLine.TryParseGoto(text, out var gotoState, out _))
                {
                    spec.Short = true;
                    if (spec.Frames.Count > 0)
                        ending ??= (StateEnd.Next, gotoState);
                    continue;
                }
                if (FrameLine.TryParse(text, out var frameLine, out _))
                {
                    // a frame line on its own: what came after an earlier entry doesn't count
                    spec.Short = true;
                    ending = null;
                    foreach (var letter in frameLine.FrameLetters)
                        spec.Frames.Add(new FrameSpec(frameLine.Sprite, letter, frameLine.Tics, Modifiers: frameLine.Modifiers.Count > 0 ? [.. frameLine.Modifiers] : null));
                    continue;
                }
                if (spec.Frames.Count > 0)
                    ending ??= text.ToLowerInvariant() == "stop" ? (StateEnd.Stop, null) : (StateEnd.Loop, null);
                continue;
            }
            if (entry is not YamlMappingNode mapping)
                continue;
            var fields = mapping.Children
                .Where(pair => pair.Key is YamlScalarNode)
                .ToDictionary(pair => Normalize(((YamlScalarNode)pair.Key).Value ?? ""), pair => pair.Value);

            if (fields.Count == 1 && fields.TryGetValue("goto", out var target))
            {
                if (spec.Frames.Count > 0)
                    ending ??= (StateEnd.Next, Text(target));
                continue;
            }

            // A frame entry: what came after an earlier one doesn't count, a later one goes on from it
            ending = null;

            // frame: GARD B 10 says the sprite, letters, tics and modifiers in one line, the rest beside it;
            // one word (or a list) is the old typo for frames
            var frameText = Text(fields.GetValueOrDefault("frame"));
            var isLine = frameText != null && FrameLine.IsLine(frameText);
            FrameLine? line = isLine && FrameLine.TryParse(frameText!, out var parsed, out _) ? parsed : null;
            if (isLine)
                spec.Short = true;

            var letters = line?.FrameLetters
                ?? (fields.TryGetValue("frames", out var frames) || !isLine && fields.TryGetValue("frame", out frames) ? Strings(frames) : []);
            List<string>? modifierList = null;
            if (line is { Modifiers.Count: > 0 })
                modifierList = [.. line.Modifiers];
            if (fields.TryGetValue("modifiers", out var modifiers))
                modifierList = [.. modifierList ?? [], .. Strings(modifiers)];
            var frame = new FrameSpec(
                line?.Sprite ?? Text(fields.GetValueOrDefault("sprite")) ?? "",
                "",
                line?.Tics ?? Text(fields.GetValueOrDefault("ticsperframe")) ?? "0",
                NullIfEmpty(Text(fields.GetValueOrDefault("think"))),
                NullIfEmpty(Text(fields.GetValueOrDefault("action"))),
                modifierList,
                fields.TryGetValue("light", out var light) ? Definitions.YamlNodes.Clone(light) : null,
                fields.TryGetValue("particles", out var particles) ? Definitions.YamlNodes.Clone(particles) : null,
                NullIfEmpty(Text(fields.GetValueOrDefault("loopsound"))),
                NullIfEmpty(Text(fields.GetValueOrDefault("randomtics"))),
                NullIfEmpty(Text(fields.GetValueOrDefault("smartanim"))));
            foreach (var letter in letters)
                spec.Frames.Add(frame with { Letter = letter });
            if (letters.Count > 0 && NullIfEmpty(Text(fields.GetValueOrDefault("nextstate"))) is { } next)
                ending = (StateEnd.Next, next);
        }

        (spec.End, spec.Next) = ending ?? (StateEnd.Loop, null);
        return spec;
    }

    public static YamlSequenceNode Write(StateSpec spec)
    {
        var list = new YamlSequenceNode();
        bool goesOn = spec.End == StateEnd.Next && !string.IsNullOrEmpty(spec.Next);
        if (spec.Frames.Count == 0)
        {
            if (goesOn)
                list.Add(GotoNode(spec));
            else if (spec.End == StateEnd.Stop)
                list.Add(new YamlScalarNode("stop"));
            return list;
        }

        var groups = new List<List<FrameSpec>>();
        foreach (var frame in spec.Frames)
        {
            if (groups.Count > 0 && groups[^1][0].GroupsWith(frame))
                groups[^1].Add(frame);
            else
                groups.Add([frame]);
        }

        for (int i = 0; i < groups.Count; i++)
        {
            var first = groups[i][0];
            bool last = i == groups.Count - 1;
            var line = spec.Short ? LineFor(groups[i]) : null;
            if (line is { } shortLine)
            {
                // the line alone, else frame: with the rest beside it
                var entry = new YamlMappingNode { { "frame", shortLine.Text } };
                AddRest(entry, first, modifiers: !shortLine.ModifiersOnLine);
                list.Add(entry.Children.Count == 1 ? new YamlScalarNode(shortLine.Text) : entry);
            }
            else
            {
                var entry = new YamlMappingNode
                {
                    { "sprite", first.Sprite },
                    { "frames", new YamlSequenceNode(groups[i].Select(frame => new YamlScalarNode(frame.Letter))) { Style = SequenceStyle.Flow } },
                    { "tics-per-frame", first.Tics },
                };
                AddRest(entry, first, modifiers: true);
                if (last && goesOn && !spec.Short)
                    entry.Add("next-state", spec.Next!);
                list.Add(entry);
            }

            // a short state goes on with a goto line after its last entry
            if (last && goesOn && spec.Short)
                list.Add(GotoNode(spec));
        }
        if (spec.End == StateEnd.Stop)
            list.Add(new YamlScalarNode("stop"));
        return list;
    }

    /// <summary>
    /// A class's states (its `states:` mapping) each written with frame lines in place, as the
    /// actor window's Write states short does; how many changed. A state that isn't a plain list
    /// (`!remove`, `!replace`, anything tagged) is left as it is.
    /// </summary>
    public static int WriteShort(YamlMappingNode states)
    {
        int changed = 0;
        foreach (var key in states.Children.Keys.ToList())
        {
            if (states.Children[key] is not YamlSequenceNode list || !list.Tag.IsEmpty)
                continue;
            var spec = Read(list);
            spec.Short = true;
            var written = Write(spec);
            if (Definitions.YamlNodes.Equal(written, list))
                continue;
            states.Children[key] = written;
            changed++;
        }
        return changed;
    }

    // { goto: State }, or goto State in a short state
    private static YamlNode GotoNode(StateSpec spec) =>
        spec.Short ? new YamlScalarNode($"goto {spec.Next}") : new YamlMappingNode { { "goto", spec.Next! } };

    /// <summary>
    /// The frames written as a frame line (GARD ABC 10, with the modifiers on it when they fit), or
    /// null when they can't be: a letter not one character, or a sprite, letter or tics the line
    /// wouldn't read back the same
    /// </summary>
    private static (string Text, bool ModifiersOnLine)? LineFor(List<FrameSpec> group)
    {
        var first = group[0];
        if (group.Any(frame => frame.Letter.Length != 1) || first.Sprite.Equals("goto", StringComparison.OrdinalIgnoreCase))
            return null;
        var letters = string.Concat(group.Select(frame => frame.Letter));
        var text = $"{first.Sprite} {letters} {first.Tics}";
        if (letters.StartsWith('#') || !FrameLine.TryParse(text, out var line, out _)
            || line.Sprite != first.Sprite || line.Letters != letters || line.Tics != first.Tics || line.Modifiers.Count > 0)
            return null;

        var modifiers = first.ModifierList;
        bool fit = modifiers.All(modifier => modifier.Length > 0 && !modifier.StartsWith('#') && FrameLine.Words(modifier) is [var word] && word == modifier);
        return fit && modifiers.Count > 0 ? ($"{text} {string.Join(' ', modifiers)}", true) : (text, fit);
    }

    // The fields after sprite, frames and tics-per-frame, as written
    private static void AddRest(YamlMappingNode entry, FrameSpec first, bool modifiers)
    {
        if (first.RandomTics != null)
            entry.Add("random-tics", first.RandomTics);
        if (first.SmartAnim != null)
            entry.Add("smart-anim", first.SmartAnim);
        if (first.Think != null)
            entry.Add("think", first.Think);
        if (first.Action != null)
            entry.Add("action", first.Action);
        if (modifiers && first.Modifiers is { Count: > 0 } list)
            entry.Add("modifiers", new YamlSequenceNode(list.Select(modifier => new YamlScalarNode(modifier))) { Style = SequenceStyle.Flow });
        if (first.Light != null)
            entry.Add("light", Definitions.YamlNodes.Clone(first.Light));
        if (first.Particles != null)
            entry.Add("particles", Definitions.YamlNodes.Clone(first.Particles));
        if (first.LoopSound != null)
            entry.Add("loop-sound", first.LoopSound);
    }

    private static string Normalize(string key) => key.Replace("-", "").ToLowerInvariant();

    private static string? Text(YamlNode? node) => (node as YamlScalarNode)?.Value;

    private static string? NullIfEmpty(string? text) => string.IsNullOrEmpty(text) ? null : text;

    private static List<string> Strings(YamlNode? node) => node switch
    {
        YamlSequenceNode sequence => [.. sequence.Children.Select(item => (item as YamlScalarNode)?.Value ?? "")],
        YamlScalarNode scalar => [scalar.Value ?? ""],
        _ => [],
    };
}
