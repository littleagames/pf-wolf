using PFWolf.Assets;
using PFWolf.Definitions;
using PFWolf.DocGen;
using PFWolf.Editor.Definitions;
using PFWolf.Loaders;
using YamlDotNet.RepresentationModel;

namespace PFWolf.Tests;

/// <summary>
/// Every key in the repository's YAML (pfwolf-pk3, multiplayer-pk3, the example mods) is one the
/// game reads. The loader skips a key it doesn't know without a word (IgnoreUnmatchedProperties),
/// so a misspelt one (deathcam for death-cam) just does nothing.
/// </summary>
[Category("Content")]
public class YamlKeyTests
{
    [Test]
    public void Every_Key_Is_One_The_Game_Reads()
    {
        // Arrange
        var root = TestPaths.RepoRoot();
        var problems = new List<string>();
        int checkedFiles = 0;

        // Act
        foreach (var (folder, isMod) in Sources(root))
        {
            foreach (var file in Directory.EnumerateFiles(folder, "*.y*ml", SearchOption.AllDirectories))
            {
                var entry = Path.GetRelativePath(folder, file).Replace('\\', '/');
                if (SchemaFor(entry, isMod) is not { } schema)
                    continue;

                var stream = new YamlStream();
                stream.Load(new StringReader(File.ReadAllText(file)));
                foreach (var document in stream.Documents)
                    Check(document.RootNode, schema, "", Path.GetRelativePath(root, file).Replace('\\', '/'), problems);
                checkedFiles++;
            }
        }

        // Assert (each listed in the output too, which a long failure message cuts short)
        foreach (var problem in problems)
            TestContext.Out.WriteLine(problem);
        Assert.That(checkedFiles, Is.GreaterThan(50), "the files weren't found");
        Assert.That(problems, Is.Empty);
    }

    [Test]
    public void Frame_Lines_Are_Checked_As_The_Game_Reads_Them()
    {
        // Arrange: lines 5, 6 and 8 are wrong
        var stream = new YamlStream();
        stream.Load(new StringReader("""
            Thing:
              states:
                Spawn:
                  - TNT1 A -1
                  - GARD A ten
                  - goto
                  - frame: GARD B 10
                    tics-per-frame: 5
                  - goto Spawn
                  - { frame: A, sprite: GARD, tics-per-frame: 3 }
                  - stop
            """));
        var problems = new List<string>();

        // Act
        Check(stream.Documents[0].RootNode, FieldSchema.For(typeof(Dictionary<string, ActorData>)), "", "test.yaml", problems);

        // Assert
        Assert.That(problems, Has.Count.EqualTo(3), string.Join("\n", problems));
        Assert.That(problems[0], Does.StartWith("test.yaml:5:").And.Contain("aren't a number"));
        Assert.That(problems[1], Does.StartWith("test.yaml:6:").And.Contain("goto"));
        Assert.That(problems[2], Does.StartWith("test.yaml:8:").And.Contain("frame line too"));
    }

    // pfwolf-pk3, multiplayer-pk3 and each example mod: (folder, laid out as a mod)
    private static IEnumerable<(string Folder, bool IsMod)> Sources(string root)
    {
        yield return (Path.Combine(root, "pfwolf-pk3"), false);
        yield return (Path.Combine(root, "multiplayer-pk3"), true);
        foreach (var mod in Directory.EnumerateDirectories(Path.Combine(root, "examples", "mods")))
            yield return (mod, true);
    }

    // The schema of what the game reads a file as, by its path as pfwolf.pk3 has it; null for a
    // file this can't check
    private static FieldSchema? SchemaFor(string entry, bool isMod)
    {
        if (isMod && !entry.Contains('/'))
        {
            if (entry.Equals("modinfo.yaml", StringComparison.OrdinalIgnoreCase))
                return Schema("modinfo");
            if (entry.Equals("gamepack-info.yaml", StringComparison.OrdinalIgnoreCase))
                return Schema("gamepack-info");
        }

        var path = YamlFileTypes.LoadedPath(entry, isMod);
        var parts = path.Split('/');
        var name = Path.GetFileNameWithoutExtension(parts[^1]).ToLowerInvariant();
        return parts[0].ToLowerInvariant() switch
        {
            // ActorData itself, as the loader reads it: the docs' ActorSchema is written by hand
            "actordefs" => FieldSchema.For(typeof(Dictionary<string, ActorData>)),
            "mapdefs" => Schema("mapdefs"),
            "animdefs" => Schema("animdefs"),
            "graphicdefs" => Schema("graphicdefs"),
            "spritedefs" => Schema("spritedefs"),
            "menudefs" => Schema("menudefs"),
            "language" => Schema("language"),
            "sounds" when name.Contains("sound-seq") => Schema("sound-seq"),
            "gamepacks" when parts.Length == 2 && name == "gamepack-info" => Schema("gamepack-info"),
            "gamepacks" when parts.Length == 4 && parts[2].Equals("language", StringComparison.OrdinalIgnoreCase) => Schema("language"),
            "gamepacks" when parts.Length == 3 => Schema(name == "statusbar-fullscreen" ? "statusbar" : name),
            _ => null,
        };
    }

    private static FieldSchema? Schema(string id) => DefinitionFiles.All.FirstOrDefault(file => file.Id == id)?.Schema();

    // Each key of a record checked against its fields, and on down through dictionaries and lists.
    // A node of another shape than the schema expects is left alone: the loader reads some values
    // by hand (an actor state's stop, an animation frame's { name, tics }).
    private static void Check(YamlNode node, FieldSchema schema, string path, string file, List<string> problems)
    {
        // !remove takes a key out of what it's laid over: there's nothing below it to read
        if (node.Tag is { IsEmpty: false, IsNonSpecific: false } tag && tag.Value == "!remove")
            return;

        switch (schema.Type)
        {
            case FieldType.Record when schema.ClrType == typeof(StateData) && node is YamlMappingNode frame:
                CheckFrame(frame, path, file, problems);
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
                    if (IsSwitchActionField(schema.ClrType, key))
                        CheckSwitchActions(value, keyPath, file, problems);
                    if (schema.ClrType == typeof(ActorData) && key.Equals("properties", StringComparison.OrdinalIgnoreCase) && value is YamlMappingNode properties)
                        CheckActorProperties(properties, keyPath, file, problems);
                    else if (schema.ClrType == typeof(ActorData) && key.Equals("flags", StringComparison.OrdinalIgnoreCase) && value is YamlSequenceNode flags)
                        CheckActorFlags(flags, keyPath, file, problems);
                    else if (schema.Field(key) is { } field)
                        Check(value, field, keyPath, file, problems);
                    else
                        problems.Add($"{file}:{keyNode.Start.Line}: {keyPath} isn't read ({Owner(schema)} has no {key})");
                }
                break;

            case FieldType.Dictionary when node is YamlMappingNode entries && schema.Item is { } item:
                foreach (var (keyNode, value) in entries.Children)
                    Check(value, item, path.Length == 0 ? $"{keyNode}" : $"{path}.{keyNode}", file, problems);
                break;

            case FieldType.List when node is YamlSequenceNode items && schema.Item is { } listItem:
                for (int i = 0; i < items.Children.Count; i++)
                    Check(items.Children[i], listItem, $"{path}[{i}]", file, problems);
                break;
        }
    }

    // An actor class's properties: each one the engine reads (Definitions/ActorProperties.cs)
    private static void CheckActorProperties(YamlMappingNode properties, string path, string file, List<string> problems)
    {
        foreach (var keyNode in properties.Children.Keys)
        {
            if (keyNode is YamlScalarNode { Value: { } key } && ActorProperties.Find(key) == null)
                problems.Add($"{file}:{keyNode.Start.Line}: {path}.{key} isn't read (no actor property {key}: Definitions/ActorProperties.cs)");
            else if (keyNode is YamlScalarNode { Value: { } use } && use.Equals("inventory.use", StringComparison.OrdinalIgnoreCase))
                CheckSwitchActions(properties.Children[keyNode], $"{path}.{use}", file, problems);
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
    private static void CheckSwitchActions(YamlNode node, string path, string file, List<string> problems)
    {
        IEnumerable<YamlNode> calls = node switch
        {
            YamlSequenceNode list => list.Children,
            YamlMappingNode mapping => mapping.Children.Values,
            _ => [node],
        };
        foreach (var call in calls)
        {
            if (call is YamlScalarNode { Value: { Length: > 0 } text }
                && GameActions.Find(ActionName(text))?.Use.HasFlag(ActionUse.Switch) != true)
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

    private static void CheckFrame(YamlMappingNode frame, string path, string file, List<string> problems)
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
            else if (normalized is "action" or "think" && frame.Children[keyNode] is YamlScalarNode { Value: { Length: > 0 } call }
                && !IsActorAction(ActionName(call), file))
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

    private static string ActionName(string call) => call.Split('(')[0].Trim();

    // An action the engine runs on actor states, or one a script defines (a global function
    // A_Freed(self)) in the file's own mod or in pfwolf-pk3, which is always loaded: another
    // mod's needn't be
    private static bool IsActorAction(string name, string file)
    {
        if (GameActions.Find(name)?.Use.HasFlag(ActionUse.Actor) == true)
            return true;
        var own = ScriptActions.Value.Keys.Where(source => file.StartsWith(source + "/", StringComparison.OrdinalIgnoreCase));
        return own.Append("pfwolf-pk3").Any(source => ScriptActions.Value.TryGetValue(source, out var actions) && actions.Contains(name));
    }

    // Each source's script actions, by its folder from the repository root (pfwolf-pk3, examples/mods/fireball-demo)
    private static readonly Lazy<Dictionary<string, HashSet<string>>> ScriptActions = new(() =>
    {
        var root = TestPaths.RepoRoot();
        return Sources(root).ToDictionary(
            source => Path.GetRelativePath(root, source.Folder).Replace('\\', '/'),
            source => Directory.EnumerateFiles(source.Folder, "*.lua", SearchOption.AllDirectories)
                .SelectMany(file => System.Text.RegularExpressions.Regex.Matches(File.ReadAllText(file), @"^\s*function\s+(?<name>[AT]_\w+)\s*\(", System.Text.RegularExpressions.RegexOptions.Multiline))
                .Select(m => m.Groups["name"].Value)
                .ToHashSet());
    });

    private static string Owner(FieldSchema schema) => schema.ClrType == typeof(object) ? schema.Label : schema.ClrType.Name;
}
