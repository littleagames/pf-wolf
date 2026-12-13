using YamlDotNet.Core;
using YamlDotNet.Core.Events;
using YamlDotNet.Serialization;
using PFWolf.Assets;
using PFWolf.Entities.Actors;

namespace PFWolf.Loaders;

/// <summary>
/// Resolves the abstract <see cref="StateData"/> type when deserializing an actor's
/// `states:` lists. An entry is a frame entry (sprite/frames/etc., with an optional inline
/// `next-state:` field), a frame line on its own (`TNT1 A -1`, <see cref="FrameLine"/>) or as the
/// `frame:` of an entry with more fields, the `stop` / `loop` / `goto State` scalar markers, or a
/// `{ goto: <state> }` mapping.
/// </summary>
public class StateDataNodeDeserializer : INodeDeserializer
{
    public bool Deserialize(IParser reader, Type expectedType, Func<IParser, Type, object?> nestedObjectDeserializer, out object? value, ObjectDeserializer rootDeserializer)
    {
        if (expectedType != typeof(StateData))
        {
            value = null;
            return false;
        }

        // A scalar in the list: a stop / loop / goto State marker, or a frame line (TNT1 A -1)
        if (reader.Accept<Scalar>(out var scalar))
        {
            reader.MoveNext();
            value = ParseScalar(scalar);
            return true;
        }

        // Everything else is a mapping: either { goto: <state> } or a real frame entry.
        var start = reader.Current?.Start ?? Mark.Empty;
        var raw = (Dictionary<object, object>)nestedObjectDeserializer(reader, typeof(Dictionary<object, object>))!;
        var end = reader.Current?.Start ?? start;
        var normalized = raw.ToDictionary(kv => Normalize(kv.Key.ToString() ?? ""), kv => kv.Value);

        if (normalized.Count == 1 && normalized.TryGetValue("goto", out var target))
        {
            value = new GoToStateData(target?.ToString() ?? "");
            return true;
        }

        // `- GARD A 10: ...` reads as a mapping keyed by the line; say so rather than load a blank frame
        if (raw.Keys.Select(key => key.ToString() ?? "").FirstOrDefault(key => FrameLine.TryParse(key, out _, out _)) is { } lineKey)
            throw new YamlException(start, end,
                $"'{lineKey}:' is a frame line followed by ':', which makes it a mapping. Write it on its own (- {lineKey}), or with more fields as frame: {lineKey}");

        value = BuildActorStatesData(normalized, start, end);
        return true;
    }

    /// <summary>A scalar state entry: stop, loop, goto State, or a frame line</summary>
    private static StateData ParseScalar(Scalar scalar)
    {
        var text = scalar.Value.Trim();
        if (text.Equals("stop", StringComparison.OrdinalIgnoreCase))
            return new StopStateData();
        if (text.Equals("loop", StringComparison.OrdinalIgnoreCase))
            return new LoopStateData();
        if (FrameLine.TryParseGoto(text, out var state, out var gotoError))
            return new GoToStateData(state);
        if (gotoError.Length > 0)
            throw new YamlException(scalar.Start, scalar.End, $"Actor state entry '{text}': {gotoError}.");
        if (!FrameLine.IsLine(text))
            throw new YamlException(scalar.Start, scalar.End,
                $"Unrecognized actor state marker '{text}'. Expected stop, loop, goto <state>, a frame line ({FrameLine.Form}), or a frame entry.");
        if (!FrameLine.TryParse(text, out var line, out var error))
            throw new YamlException(scalar.Start, scalar.End, $"Actor state entry '{text}': {error}.");

        return new ActorStatesData
        {
            Sprite = line.Sprite,
            Frames = line.FrameLetters,
            TicsPerFrame = line.TicsPerFrame,
            Modifiers = [.. line.Modifiers],
        };
    }

    private static ActorStatesData BuildActorStatesData(Dictionary<string, object> fields, Mark start, Mark end)
    {
        var data = new ActorStatesData();

        // `frame: GARD B 10`: the sprite, letters, tics and modifiers in one line, the rest beside it.
        // A single word (or a list) is the old typo for "frames" instead.
        var frameText = fields.GetValueOrDefault("frame") as string;
        var fromLine = frameText != null && FrameLine.IsLine(frameText);
        if (fromLine)
        {
            if (!FrameLine.TryParse(frameText!, out var line, out var error))
                throw new YamlException(start, end, $"Actor state entry frame: {frameText.Trim()}: {error}.");
            if (new[] { "sprite", "frames", "ticsperframe" }.FirstOrDefault(fields.ContainsKey) is { } both)
                throw new YamlException(start, end,
                    $"Actor state entry frame: {frameText.Trim()} also has {(both == "ticsperframe" ? "tics-per-frame" : both)}: the frame line says it already, so leave one out.");

            data.Sprite = line.Sprite;
            data.Frames = line.FrameLetters;
            data.TicsPerFrame = line.TicsPerFrame;
            data.Modifiers = [.. line.Modifiers];
        }

        if (fields.TryGetValue("sprite", out var sprite))
            data.Sprite = sprite?.ToString() ?? "";

        // "frames" is correct; "frame" shows up as a typo in some existing content and is
        // accepted the same way rather than silently dropping the frame list.
        if (fields.TryGetValue("frames", out var frames) || (!fromLine && fields.TryGetValue("frame", out frames)))
            data.Frames = ToStringList(frames);

        if (fields.TryGetValue("ticsperframe", out var tics))
            data.TicsPerFrame = Convert.ToSingle(tics);

        if (fields.TryGetValue("randomtics", out var randomTics))
            data.RandomTics = Math.Max(Convert.ToInt32(randomTics), 0);

        if (fields.TryGetValue("smartanim", out var smartAnim))
            data.SmartAnim = smartAnim is bool b ? b : bool.TryParse(smartAnim?.ToString(), out var parsed) && parsed;

        // added to a frame line's own
        if (fields.TryGetValue("modifiers", out var modifiers))
            data.Modifiers = [.. data.Modifiers, .. ToStringList(modifiers)];

        if (fields.TryGetValue("light", out var light))
            data.Light = StateLight.Parse(light);

        if (fields.TryGetValue("particles", out var particles))
            data.Particles = EmitterNames(particles);

        if (fields.TryGetValue("loopsound", out var loopSound))
            data.LoopSound = LoopSoundName(loopSound);

        if (fields.TryGetValue("action", out var action))
            data.Action = action?.ToString() ?? "";

        if (fields.TryGetValue("think", out var think))
            data.Think = think?.ToString() ?? "";

        if (fields.TryGetValue("nextstate", out var nextState))
            data.NextState = nextState?.ToString();

        return data;
    }

    private static List<string> ToStringList(object value)
    {
        if (value is List<object> list)
            return list.Select(v => v?.ToString() ?? "").ToList();

        return [value?.ToString() ?? ""];
    }

    /// <summary>
    /// particles.yaml emitter names as actordefs writes them: one, a list, or several with commas
    /// between ("Sparks, Smoke"); none (or off) for none. Also an actor class's `particles` property.
    /// </summary>
    public static List<string> EmitterNames(object? value)
    {
        var names = (value is List<object> list ? list.Select(v => v?.ToString() ?? "") : (value?.ToString() ?? "").Split(','))
            .Select(name => name.Trim())
            .Where(name => name.Length > 0)
            .ToList();
        return names is [var only] && (only.Equals("none", StringComparison.OrdinalIgnoreCase) || only.Equals("off", StringComparison.OrdinalIgnoreCase))
            ? []
            : names;
    }

    /// <summary>
    /// A looping sound as actordefs writes it, a frame's `loop-sound:` or a class's `loopsound`
    /// property: its name, or "" for none (none, off or nothing)
    /// </summary>
    public static string LoopSoundName(object? value)
    {
        var name = value?.ToString()?.Trim() ?? "";
        return name.Equals("none", StringComparison.OrdinalIgnoreCase) || name.Equals("off", StringComparison.OrdinalIgnoreCase)
            ? ""
            : name;
    }

    private static string Normalize(string key) => key.Replace("-", "").ToLowerInvariant();
}
