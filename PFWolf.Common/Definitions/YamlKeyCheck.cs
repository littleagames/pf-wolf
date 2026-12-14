using PFWolf.Assets;
using PFWolf.Loaders;
using YamlDotNet.RepresentationModel;

namespace PFWolf.Definitions;

/// <summary>
/// Checks a YAML file's keys against what the game reads it as (<see cref="DefinitionFileSchemas"/>).
/// The loader skips a key it doesn't know without a word, so a misspelt one (deathcam for
/// death-cam) just does nothing: this finds them, for the tests (every file in the repository)
/// and for the game (a mod's files, as they load).
/// </summary>
public static class YamlKeyCheck
{
    /// <summary>
    /// Each key of <paramref name="node"/> checked against <paramref name="schema"/>, on down
    /// through records, dictionaries and lists, with actor properties, flags and frame lines
    /// checked as the game reads them. A node of another shape than the schema expects is left
    /// alone: the loader reads some values by hand (an actor state's stop, an animation frame's
    /// { name, tics }). Each problem is "file:line: what".
    /// </summary>
    /// <param name="isKnownAction">
    /// Whether an action name is one the engine (or a script) runs for that use: the actions
    /// actor states and switches name are checked only when it's given, as a script can add
    /// actor actions only the caller knows of
    /// </param>
    public static void Check(YamlNode node, FieldSchema schema, string file, List<string> problems,
        Func<string, ActionUse, bool>? isKnownAction = null)
        => Check(node, schema, "", file, problems, isKnownAction);

    private static void Check(YamlNode node, FieldSchema schema, string path, string file, List<string> problems,
        Func<string, ActionUse, bool>? isKnownAction)
    {
        // !remove takes a key out of what it's laid over: there's nothing below it to read
        if (node.Tag is { IsEmpty: false, IsNonSpecific: false } tag && tag.Value == YamlTree.RemoveTag)
            return;

        switch (schema.Type)
        {
            case FieldType.Record when schema.ClrType == typeof(StateData) && node is YamlMappingNode frame:
                CheckFrame(frame, path, file, problems, isKnownAction);
                break;

            case FieldType.Record when schema.ClrType == typeof(StateData) && node is YamlScalarNode { Value: { } entry }:
                CheckFrameLine(entry, node, path, file, problems);
                break;

            case FieldType.Record when node is YamlMappingNode mapping:
                foreach (var (keyNode, value) in mapping.Children)
                {
                    if (keyNode is not YamlScalarNode { Value: { } key })
                        continue;
                    var keyPath = path.Length == 0 ? key : $"{path}.{key}";
                    if (isKnownAction != null && IsSwitchActionField(schema.ClrType, key))
                        CheckSwitchActions(value, keyPath, file, problems, isKnownAction);
                    if (schema.ClrType == typeof(ActorData) && key.Equals("properties", StringComparison.OrdinalIgnoreCase) && value is YamlMappingNode properties)
                        CheckActorProperties(properties, keyPath, file, problems, isKnownAction);
                    else if (schema.ClrType == typeof(ActorData) && key.Equals("flags", StringComparison.OrdinalIgnoreCase) && value is YamlSequenceNode flags)
                        CheckActorFlags(flags, keyPath, file, problems);
                    else if (schema.Field(key) is { } field)
                        Check(value, field, keyPath, file, problems, isKnownAction);
                    else
                        problems.Add($"{file}:{keyNode.Start.Line}: {keyPath} isn't read ({Owner(schema)} has no {key})");
                }
                break;

            case FieldType.Dictionary when node is YamlMappingNode entries && schema.Item is { } item:
                foreach (var (keyNode, value) in entries.Children)
                    Check(value, item, path.Length == 0 ? $"{keyNode}" : $"{path}.{keyNode}", file, problems, isKnownAction);
                break;

            case FieldType.List when node is YamlSequenceNode items && schema.Item is { } listItem:
                for (int i = 0; i < items.Children.Count; i++)
                    Check(items.Children[i], listItem, $"{path}[{i}]", file, problems, isKnownAction);
                break;
        }
    }

    // An actor class's properties: each one the engine reads (Definitions/ActorProperties.cs)
    private static void CheckActorProperties(YamlMappingNode properties, string path, string file, List<string> problems,
        Func<string, ActionUse, bool>? isKnownAction)
    {
        foreach (var keyNode in properties.Children.Keys)
        {
            if (keyNode is YamlScalarNode { Value: { } key } && ActorProperties.Find(key) == null)
                problems.Add($"{file}:{keyNode.Start.Line}: {path}.{key} isn't read (no actor property {key}: Definitions/ActorProperties.cs)");
            else if (isKnownAction != null && keyNode is YamlScalarNode { Value: { } use } && use.Equals("inventory.use", StringComparison.OrdinalIgnoreCase))
                CheckSwitchActions(properties.Children[keyNode], $"{path}.{use}", file, problems, isKnownAction);
        }
    }

    // The mapdefs fields that hold switch actions, run through MapTriggerRegistry: a trigger's
    // action, a wall's or patch's switch actions and reset-actions, and the floor codes' triggers
    // (an item's inventory.use is run the same way: CheckActorProperties)
    private static bool IsSwitchActionField(Type record, string key)
    {
        var normalized = key.Replace("-", "").ToLowerInvariant();
        return (record == typeof(MapTriggerTranslation) && normalized == "action")
            || (record == typeof(MapSwitchTranslation) && normalized is "actions" or "resetactions")
            || (record == typeof(MapFloorsTranslation) && normalized == "triggers");
    }

    // Each action call (one, a list of them, or a mapping's values) is one the engine runs from
    // switches and triggers (Definitions/GameActions.cs); unlike an actor's, a script can't add one
    private static void CheckSwitchActions(YamlNode node, string path, string file, List<string> problems,
        Func<string, ActionUse, bool> isKnownAction)
    {
        IEnumerable<YamlNode> calls = node switch
        {
            YamlSequenceNode list => list.Children,
            YamlMappingNode mapping => mapping.Children.Values,
            _ => [node],
        };
        foreach (var call in calls)
        {
            if (call is YamlScalarNode { Value: { Length: > 0 } text } && !isKnownAction(ActionName(text), ActionUse.Switch))
                problems.Add($"{file}:{call.Start.Line}: {path} {ActionName(text)} isn't run (no switch action {ActionName(text)}: Definitions/GameActions.cs)");
        }
    }

    // An actor class's flags: each one the engine checks (Definitions/ActorFlags.cs); ~FLAG takes one away
    private static void CheckActorFlags(YamlSequenceNode flags, string path, string file, List<string> problems)
    {
        foreach (var item in flags.Children)
        {
            if (item is YamlScalarNode { Value: { } flag } && ActorFlags.Find(flag) == null)
                problems.Add($"{file}:{item.Start.Line}: {path} {flag} isn't checked (no actor flag {flag}: Definitions/ActorFlags.cs)");
        }
    }

    // The keys StateDataNodeDeserializer reads from an actor state's frame, hyphens left out
    // ("frame" too, for "frames"). A frame of { goto: State } has nothing else.
    private static readonly HashSet<string> FrameKeys =
        ["sprite", "frames", "frame", "ticsperframe", "randomtics", "smartanim", "modifiers", "light", "particles", "loopsound", "action", "think", "nextstate"];

    private static void CheckFrame(YamlMappingNode frame, string path, string file, List<string> problems,
        Func<string, ActionUse, bool>? isKnownAction)
    {
        foreach (var keyNode in frame.Children.Keys)
        {
            if (keyNode is not YamlScalarNode { Value: { } key })
                continue;
            var normalized = key.Replace("-", "").ToLowerInvariant();
            if (normalized == "goto" && frame.Children.Count > 1)
                problems.Add($"{file}:{keyNode.Start.Line}: {path}.{key} isn't read (a goto is read only on a frame of its own)");
            else if (normalized != "goto" && !FrameKeys.Contains(normalized))
                problems.Add($"{file}:{keyNode.Start.Line}: {path}.{key} isn't read (a state's frame has no {key})");
            else if (isKnownAction != null && normalized is "action" or "think" && frame.Children[keyNode] is YamlScalarNode { Value: { Length: > 0 } call }
                && !isKnownAction(ActionName(call), ActionUse.Actor))
                problems.Add($"{file}:{keyNode.Start.Line}: {path}.{key} {ActionName(call)} isn't run (no actor state action {ActionName(call)}: Definitions/GameActions.cs, or its mod's or pfwolf-pk3's script's)");
            else if (normalized == "frame" && frame.Children[keyNode] is YamlScalarNode { Value: { } line } && FrameLine.IsLine(line))
            {
                CheckFrameLine(line, keyNode, $"{path}.{key}", file, problems);
                foreach (var other in frame.Children.Keys.OfType<YamlScalarNode>()
                    .Where(other => other.Value?.Replace("-", "").ToLowerInvariant() is "sprite" or "frames" or "ticsperframe"))
                    problems.Add($"{file}:{other.Start.Line}: {path}.{other.Value} is said by its frame line too (the game refuses both)");
            }
        }
    }

    // A state entry written as a line: stop, loop, goto State, or a frame line (SPRITE LETTERS TICS ...)
    private static void CheckFrameLine(string text, YamlNode node, string path, string file, List<string> problems)
    {
        var trimmed = text.Trim();
        if (trimmed.Equals("stop", StringComparison.OrdinalIgnoreCase) || trimmed.Equals("loop", StringComparison.OrdinalIgnoreCase)
            || FrameLine.TryParseGoto(trimmed, out _, out _))
            return;
        if (!FrameLine.TryParse(trimmed, out _, out var error))
            problems.Add($"{file}:{node.Start.Line}: {path} {trimmed} isn't read ({error})");
    }

    /// <summary>An action call's name: A_Explode for A_Explode(64)</summary>
    public static string ActionName(string call) => call.Split('(')[0].Trim();

    private static string Owner(FieldSchema schema) => schema.ClrType == typeof(object) ? schema.Label : schema.ClrType.Name;
}
