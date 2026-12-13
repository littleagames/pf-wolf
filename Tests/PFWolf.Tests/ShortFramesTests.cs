using PFWolf.Assets;
using PFWolf.Entities.Actors;
using YamlDotNet.Core;

namespace PFWolf.Tests;

/// <summary>
/// Actordefs states written with DECORATE-style frame lines (TNT1 A -1, frame: GARD B 10,
/// goto Chase) read the same as the long form (docs/dev/short-frames-plan.md)
/// </summary>
public class ShortFramesTests
{
    private static Dictionary<string, ActorStateFrame> Resolve(string statesYaml) =>
        ActorStateResolver.Resolve(ActorDefs.Parse("Thing:\n  states:\n" + statesYaml)["Thing"].States);

    [Test]
    public void A_Frame_Line_Reads_As_The_Long_Entry()
    {
        // Arrange
        var longForm = Resolve("""
                Spawn:
                  - { sprite: TNT1, frames: [A], tics-per-frame: -1 }
                Death:
                  - { sprite: GARD, frames: [I, J, K], tics-per-frame: 15, modifiers: [bright] }
                  - { sprite: GARD, frames: [L], tics-per-frame: -1 }
            """);

        // Act
        var shortForm = Resolve("""
                Spawn:
                  - TNT1 A -1
                Death:
                  - GARD IJK 15 bright
                  - GARD L -1
            """);

        // Assert
        Assert.That(Describe(shortForm), Is.EqualTo(Describe(longForm)));
        Assert.That(shortForm["Death"].Bright, Is.True);
    }

    [Test]
    public void A_Frame_Field_Carries_The_Line_With_The_Rest_Beside_It()
    {
        // Arrange
        var longForm = Resolve("""
                Attack:
                  - { sprite: GARD, frames: [F], tics-per-frame: 20 }
                  - { sprite: GARD, frames: [G], tics-per-frame: 20, action: T_Shoot, modifiers: [bright, lighten(3)] }
                  - { sprite: GARD, frames: [H], tics-per-frame: 20, next-state: Chase }
                Chase:
                  - { sprite: GARD, frames: [B], tics-per-frame: 10, think: T_Chase, random-tics: 4 }
            """);

        // Act: frame: plus fields; modifiers on the line and in a list are added together
        var shortForm = Resolve("""
                Attack:
                  - GARD F 20
                  - frame: GARD G 20 bright
                    action: T_Shoot
                    modifiers: [lighten(3)]
                  - frame: GARD H 20
                    next-state: Chase
                Chase:
                  - { frame: GARD B 10, think: T_Chase, random-tics: 4 }
            """);

        // Assert
        Assert.That(Describe(shortForm), Is.EqualTo(Describe(longForm)));
    }

    [Test]
    public void Goto_As_A_Line_Is_The_Goto_Mapping()
    {
        // Arrange
        var mapping = Resolve("""
                Pain:
                  - GARD I 10
                  - { goto: Chase }
                Chase:
                  - GARD B 10
            """);

        // Act
        var line = Resolve("""
                Pain:
                  - GARD I 10
                  - goto Chase
                Chase:
                  - GARD B 10
            """);

        // Assert
        Assert.That(Describe(line), Is.EqualTo(Describe(mapping)));
        Assert.That(line["Pain"].Next, Is.SameAs(line["Chase"]));
    }

    [Test]
    public void The_Old_Frame_Typo_Still_Means_Frames()
    {
        // Act
        var states = Resolve("""
                Spawn:
                  - { sprite: GARD, frame: A, tics-per-frame: -1 }
            """);

        // Assert
        Assert.That((states["Spawn"].Sprite, states["Spawn"].FrameLetter), Is.EqualTo(("GARD", "A")));
    }

    [TestCase("      - GARD A ten", "aren't a number")]
    [TestCase("      - GARD A", "SPRITE LETTERS TICS")]
    [TestCase("      - goto", "goto takes one state name")]
    [TestCase("      - goto Chase Spawn", "goto takes one state name")]
    [TestCase("      - wait", "Unrecognized actor state marker 'wait'")]
    [TestCase("      - frame: GARD A ten", "aren't a number")]
    [TestCase("      - { frame: GARD A 10, tics-per-frame: 5 }", "also has tics-per-frame")]
    [TestCase("      - { frame: GARD A 10, sprite: GARD }", "also has sprite")]
    [TestCase("      - GARD A 10:\n          think: T_Chase", "followed by ':'")]
    public void A_Bad_Entry_Is_Refused_Where_It_Is(string entry, string message)
    {
        // Arrange: the entry is on line 4
        var yaml = "Thing:\n  states:\n    Spawn:\n" + entry + "\n";

        // Act
        var thrown = Assert.Throws(Is.InstanceOf<YamlException>(), () => YamlDataEntryLoaderQuietly(yaml));

        // Assert
        var exception = (YamlException)thrown!;
        Assert.That(InnerMost(exception).Message, Does.Contain(message));
        Assert.That(InnerMost(exception).Start.Line, Is.EqualTo(4));
    }

    // Every frame reachable from the states, in a fixed order, with where its Next goes
    private static List<string> Describe(Dictionary<string, ActorStateFrame> states)
    {
        var order = new List<ActorStateFrame>();
        var ids = new Dictionary<ActorStateFrame, int>();
        foreach (var first in states.Values)
        {
            for (var frame = first; frame != null && !ids.ContainsKey(frame); frame = frame.Next)
            {
                ids[frame] = order.Count;
                order.Add(frame);
            }
        }

        return [.. order.Select(frame =>
            $"{frame.StateName} {frame.Sprite}{frame.FrameLetter} {frame.TicTime}+{frame.RandomTics}{(frame.SmartAnim ? " smart" : "")}" +
            $" [{string.Join(",", frame.Modifiers)}] think={frame.Think} action={frame.Action} light={frame.Light}" +
            $" particles={(frame.Particles == null ? "-" : string.Join(",", frame.Particles))} loop={frame.LoopSound ?? "-"}" +
            $" -> {(frame.Next == null ? "none" : ids.GetValueOrDefault(frame.Next, -1).ToString())}")];
    }

    private static void YamlDataEntryLoaderQuietly(string yaml) =>
        PFWolf.Loaders.YamlDataEntryLoader.DeserializeQuietly<Dictionary<string, ActorData>>(yaml);

    private static YamlException InnerMost(YamlException exception)
    {
        var deepest = exception;
        for (var inner = exception.InnerException; inner != null; inner = inner.InnerException)
            if (inner is YamlException yaml)
                deepest = yaml;
        return deepest;
    }
}
