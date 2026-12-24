using PFWolf.Assets;
using PFWolf.Editor.Definitions;
using PFWolf.Editor.Editing;
using PFWolf.Entities.Actors;
using PFWolf.Loaders;
using YamlDotNet.RepresentationModel;

namespace PFWolf.Tests;

/// <summary>The actor window's states read into frames and written back, as the game reads them</summary>
public class StateFramesTests
{
    private static YamlNode States(string yaml) => YamlNodes.Get(YamlText.ParseRoot(yaml), ["Thing", "states", "Attack"])!;

    [Test]
    public void Frames_Are_One_A_Letter_And_Written_Back_Grouped()
    {
        // Arrange
        var spec = StateFrames.Read(States("""
            Thing:
              states:
                Attack:
                  - { sprite: GARD, frames: [F, G], tics-per-frame: 20 }
                  - { sprite: GARD, frames: [H], tics-per-frame: 20, action: T_Shoot, next-state: Chase }
            """));

        // Assert
        Assert.That(spec.Frames.Select(frame => frame.Letter), Is.EqualTo(new[] { "F", "G", "H" }));
        Assert.That((spec.End, spec.Next), Is.EqualTo((StateEnd.Next, "Chase")));

        // F and H alike but for H's action: G joins F
        var written = YamlText.Inline(StateFrames.Write(spec));
        Assert.That(written, Does.Contain("frames: [F, G]").And.Contain("frames: [H]").And.Contain("next-state: Chase"));
    }

    [Test]
    public void Random_Tics_Are_Kept_Written_Back()
    {
        // Arrange: Blake Stone's vent drips, 5 to 14 tics a frame
        var spec = StateFrames.Read(States("""
            Thing:
              states:
                Attack:
                  - { sprite: AVNT, frames: [F, G], tics-per-frame: 5, random-tics: 10 }
            """));

        // Assert: read, and written back on the one entry
        Assert.That(spec.Frames.Select(frame => frame.RandomTics), Is.EqualTo(new[] { "10", "10" }));
        var written = YamlText.Inline(StateFrames.Write(spec));
        Assert.That(written, Does.Contain("frames: [F, G]").And.Contain("random-tics: 10"));
    }

    [TestCase("- stop", StateEnd.Stop)]
    [TestCase("- loop", StateEnd.Loop)]
    [TestCase("- { goto: Spawn }", StateEnd.Next)]
    public void A_Marker_After_The_Last_Frame_Ends_It(string marker, StateEnd end)
    {
        var spec = StateFrames.Read(States($"""
            Thing:
              states:
                Attack:
                  - {"{"} sprite: GARD, frames: [F], tics-per-frame: 5 {"}"}
                  {marker}
            """));

        Assert.That(spec.End, Is.EqualTo(end));
    }

    [Test]
    public void Frame_Lines_Are_Read_As_Frames()
    {
        // Arrange
        var spec = StateFrames.Read(States("""
            Thing:
              states:
                Attack:
                  - GARD FG 20
                  - frame: GARD H 20 bright
                    action: T_Shoot
                    modifiers: [lighten(3)]
                  - goto Chase
            """));

        // Assert
        Assert.That(spec.Short, Is.True);
        Assert.That(spec.Frames.Select(frame => $"{frame.Sprite}{frame.Letter} {frame.Tics} {frame.Action} {string.Join(",", frame.ModifierList)}"),
            Is.EqualTo(new[] { "GARDF 20  ", "GARDG 20  ", "GARDH 20 T_Shoot bright,lighten(3)" }));
        Assert.That((spec.End, spec.Next), Is.EqualTo((StateEnd.Next, "Chase")));
    }

    [Test]
    public void A_State_Read_Short_Is_Written_Short()
    {
        // Arrange
        var spec = StateFrames.Read(States("""
            Thing:
              states:
                Attack:
                  - GARD F 20
                  - { sprite: GARD, frames: [G], tics-per-frame: 20, think: T_Chase }
                  - GARD H 20 bright
                  - { goto: Chase }
            """));

        // Act
        var written = StateFrames.Write(spec);

        // Assert: bare lines, frame: for the one with a think, a goto line to end
        Assert.That(written.Children.Select(YamlText.Inline), Is.EqualTo(new[]
        {
            "GARD F 20", "{ frame: GARD G 20, think: T_Chase }", "GARD H 20 bright", "goto Chase",
        }));
    }

    [Test]
    public void A_State_Read_Long_Is_Written_Long()
    {
        // Arrange
        var spec = StateFrames.Read(States("""
            Thing:
              states:
                Attack:
                  - { sprite: GARD, frames: [F], tics-per-frame: 20, next-state: Chase }
            """));

        // Act
        var written = YamlText.Inline(StateFrames.Write(spec));

        // Assert
        Assert.That(spec.Short, Is.False);
        Assert.That(written, Does.Contain("tics-per-frame: 20").And.Contain("next-state: Chase").And.Not.Contain("goto"));
    }

    [Test]
    public void Frames_That_Wont_Fit_A_Line_Are_Written_Long_In_A_Short_State()
    {
        // Arrange: a two-character letter, and a modifier with a space in it
        var spec = new StateSpec
        {
            Short = true,
            Frames = [new FrameSpec("GARD", "AB", "5"), new FrameSpec("GARD", "C", "5", Modifiers: ["lighten( 3 )"])],
            End = StateEnd.Stop,
        };

        // Act
        var written = StateFrames.Write(spec).Children.Select(YamlText.Inline).ToList();

        // Assert
        Assert.That(written[0], Does.Contain("sprite: GARD").And.Contain("frames: [AB]"));
        Assert.That(written[1], Does.StartWith("{ frame: GARD C 5, modifiers: [").And.Contain("lighten( 3 )"));
        Assert.That(written[2], Is.EqualTo("stop"));
    }

    [Test]
    public void Write_Short_Rewrites_Long_States_And_Leaves_Tagged_And_Short_Ones()
    {
        // Arrange
        var states = (YamlMappingNode)YamlNodes.Get(YamlText.ParseRoot("""
            Thing:
              states:
                Attack:
                  - { sprite: GARD, frames: [F], tics-per-frame: 20, action: T_Shoot, next-state: Chase }
                Pain: !remove
                Spawn:
                  - GARD A -1
                Death: !replace
                  - { sprite: GARD, frames: [K], tics-per-frame: -1 }
            """), ["Thing", "states"])!;

        // Act
        var changed = StateFrames.WriteShort(states);

        // Assert
        Assert.That(changed, Is.EqualTo(1));
        Assert.That(YamlText.Inline(states.Children[new YamlScalarNode("Attack")]), Is.EqualTo("[{ frame: GARD F 20, action: T_Shoot }, goto Chase]"));
        Assert.That(YamlText.Inline(states.Children[new YamlScalarNode("Pain")]), Is.EqualTo("!remove"));
        Assert.That(YamlText.Inline(states.Children[new YamlScalarNode("Spawn")]), Is.EqualTo("[GARD A -1]"));
        Assert.That(YamlText.Inline(states.Children[new YamlScalarNode("Death")]), Does.Contain("tics-per-frame"));
    }

    // Each state's frames as the game plays them: sprite, letter, tics, think, action, modifiers,
    // particles, light, and where each goes
    private static List<string> Played(Dictionary<string, List<StateData>> states)
    {
        var resolved = ActorStateResolver.Resolve(states);
        var lines = new List<string>();
        foreach (var (name, first) in resolved.OrderBy(pair => pair.Key, StringComparer.Ordinal))
        {
            var seen = new List<ActorStateFrame>();
            for (var frame = first; frame != null && !seen.Contains(frame); frame = frame.Next)
                seen.Add(frame);
            foreach (var frame in seen)
            {
                var next = frame.Next == null ? "-" : seen.Contains(frame.Next) ? $"#{seen.IndexOf(frame.Next)}" : $"{frame.Next.StateName}:{frame.Next.Sprite}{frame.Next.FrameLetter}";
                lines.Add($"{name} {frame.StateName} {frame.Sprite}{frame.FrameLetter} {frame.TicTime}+{frame.RandomTics} {frame.Think} {frame.Action} "
                          + $"{string.Join(",", frame.Modifiers)} {string.Join(",", frame.Particles ?? [])} {frame.Light?.ToString()} -> {next}");
            }
        }
        return lines;
    }

    [TestCase(false)]      // every state written out in full: sprite, frames, tics-per-frame
    [TestCase(true)]       // every state written short: frame lines, frame: and goto lines
    public void Every_State_Of_Every_Class_Plays_The_Same_Written_Back(bool writeShort)
    {
        // Arrange: every actordefs file in pfwolf-pk3, the Multiplayer mod and the example mods
        var root = TestPaths.RepoRoot();
        var files = new[] { TestPaths.Pk3SourceFolder(), Path.Combine(root, "multiplayer-pk3") }
            .Concat(Directory.GetDirectories(Path.Combine(root, "examples", "mods")))
            .Select(folder => Path.Combine(folder, "actordefs")).Where(Directory.Exists)
            .SelectMany(folder => Directory.GetFiles(folder, "*.yaml", SearchOption.AllDirectories))
            .ToList();
        Assert.That(files, Is.Not.Empty);

        // Act
        var differences = new List<string>();
        int states = 0;
        foreach (var file in files)
        {
            var tree = YamlText.ParseRoot(File.ReadAllText(file));
            foreach (var (key, value) in tree!.Children)
            {
                if (key is not YamlScalarNode { Value: { } className } || YamlNodes.Get(value, ["states"]) is not YamlMappingNode classStates)
                    continue;
                var rewritten = new YamlMappingNode();
                foreach (var (stateKey, stateValue) in classStates.Children)
                {
                    var spec = StateFrames.Read(stateValue);
                    spec.Short = writeShort;
                    var written = StateFrames.Write(spec);
                    rewritten.Add(stateKey, written);
                    states++;

                    // and read back, it's written the same again, in the same style
                    var again = StateFrames.Read(written);
                    if (again.Short != spec.Short && spec.Frames.Count > 0 || YamlText.Inline(StateFrames.Write(again)) != YamlText.Inline(written))
                        differences.Add($"{Path.GetFileName(file)} {className}.{stateKey}: {YamlText.Inline(written)} wasn't written back the same");
                }

                var before = Played(Parse(className, classStates));
                var after = Played(Parse(className, rewritten));
                if (!before.SequenceEqual(after))
                    differences.Add($"{Path.GetFileName(file)} {className}: {string.Join(" | ", before.Except(after).Take(2))} became {string.Join(" | ", after.Except(before).Take(2))}");
            }
        }

        // Assert
        Assert.That(states, Is.GreaterThan(800));
        Assert.That(differences, Is.Empty);
    }

    private static Dictionary<string, List<StateData>> Parse(string className, YamlMappingNode states)
    {
        var yaml = YamlTree.ToText(new YamlMappingNode { { className, new YamlMappingNode { { "states", states } } } });
        return YamlDataEntryLoader.Deserialize<Dictionary<string, ActorData>>(yaml)[className].States;
    }
}
