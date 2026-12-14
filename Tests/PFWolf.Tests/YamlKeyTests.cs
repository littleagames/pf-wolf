using PFWolf.Assets;
using PFWolf.Definitions;
using PFWolf.DocGen;
using PFWolf.Editor.Definitions;
using YamlDotNet.RepresentationModel;

namespace PFWolf.Tests;

/// <summary>
/// Every key in the repository's YAML (pfwolf-pk3, multiplayer-pk3, the example mods) is one the
/// game reads. The loader skips a key it doesn't know without a word (IgnoreUnmatchedProperties),
/// so a misspelt one (deathcam for death-cam) just does nothing. The check is the game's own
/// (Definitions/YamlKeyCheck.cs, which warns of a mod's), with the actions each file names
/// checked too, against the engine's and the scripts' here.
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
                var name = Path.GetRelativePath(root, file).Replace('\\', '/');
                foreach (var document in stream.Documents)
                    YamlKeyCheck.Check(document.RootNode, schema, name, problems, (action, use) => IsKnownAction(action, use, name));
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
        YamlKeyCheck.Check(stream.Documents[0].RootNode, FieldSchema.For(typeof(Dictionary<string, ActorData>)), "test.yaml", problems);

        // Assert
        Assert.That(problems, Has.Count.EqualTo(3), string.Join("\n", problems));
        Assert.That(problems[0], Does.StartWith("test.yaml:5:").And.Contain("aren't a number"));
        Assert.That(problems[1], Does.StartWith("test.yaml:6:").And.Contain("goto"));
        Assert.That(problems[2], Does.StartWith("test.yaml:8:").And.Contain("frame line too"));
    }

    [Test]
    public void The_Docs_Read_Each_File_As_The_Game_Checks_It()
    {
        // Arrange: each YAML file's page, by the path pfwolf.pk3 keeps it at (actordefs' pages are
        // the docs' own: the game checks actor classes against ActorData)
        var files = DefinitionFiles.All.Where(file => file.BasePath != null && file.BasePath.EndsWith(".yaml") && !file.BasePath.StartsWith("actordefs/"));

        // Act / Assert: the game's check goes by the schema the docs show
        foreach (var file in files)
        {
            var path = file.BasePath!.Replace("{pack}", "wolf3d").Replace("*", "x");
            Assert.That(DefinitionFileSchemas.ForLoadedPath(path)?.ClrType, Is.EqualTo(file.Schema().ClrType), file.Id);
        }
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
                return DefinitionFileSchemas.Get("modinfo");
            if (entry.Equals("gamepack-info.yaml", StringComparison.OrdinalIgnoreCase))
                return DefinitionFileSchemas.Get("gamepack-info");
        }

        return DefinitionFileSchemas.ForLoadedPath(YamlFileTypes.LoadedPath(entry, isMod));
    }

    // An actor state action the engine runs, or one a script defines (a global function
    // A_Freed(self)) in the file's own mod or in pfwolf-pk3, which is always loaded: another mod's
    // needn't be. A switch action only the engine's: a script can't add one.
    private static bool IsKnownAction(string name, ActionUse use, string file)
    {
        if (GameActions.Find(name)?.Use.HasFlag(use) == true)
            return true;
        if (use != ActionUse.Actor)
            return false;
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
}
