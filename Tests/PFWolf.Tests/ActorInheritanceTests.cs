using PFWolf.Assets;
using PFWolf.Entities.Actors;

namespace PFWolf.Tests;

/// <summary>
/// ActorInheritance's flags: a class has its parents' flags, and ~FLAG takes one of them away
/// (Planet Strike's MorphedMutantHuman2 drops MutantHuman2's NOSLIDE this way).
/// </summary>
public class ActorInheritanceTests
{
    private static Dictionary<string, ActorData> Classes(params (string Name, string? Parent, string[] Flags)[] classes) =>
        classes.ToDictionary(c => c.Name, c => new ActorData { Parent = c.Parent!, Flags = [.. c.Flags] });

    private static HashSet<string> Built(Dictionary<string, ActorData> classes, string name)
    {
        var actor = classes[name];
        ActorInheritance.Inherit(actor, [.. ActorInheritance.Ancestors(name, actor, classes).Select(a => a.Data)]);
        return actor.Flags;
    }

    private static bool Has(HashSet<string> flags, string flag) => flags.Contains(flag);

    [Test]
    public void A_Class_Has_Its_Parents_Flags()
    {
        var classes = Classes(("Base", null, ["NOTICEWHENSEEN"]), ("Alien", "Base", ["NOSLIDE"]));

        var flags = Built(classes, "Alien");

        Assert.That(Has(flags, "NOTICEWHENSEEN") && Has(flags, "NOSLIDE"));
    }

    [Test]
    public void A_Tilde_Flag_Takes_Away_A_Parents_Flag()
    {
        var classes = Classes(("Base", null, ["NOTICEWHENSEEN"]), ("Alien", "Base", ["NOSLIDE"]), ("Morphed", "Alien", ["~NOSLIDE"]));

        var flags = Built(classes, "Morphed");

        Assert.That(Has(flags, "NOSLIDE"), Is.False);
        Assert.That(Has(flags, "NOTICEWHENSEEN"));
    }

    [Test]
    public void A_Flag_Taken_Away_Stays_Away_Once_The_Parent_Is_Built_First_And_In_A_Child()
    {
        // The game builds a class's data in place, so the parent may already be built
        var classes = Classes(("Base", null, ["SOLID"]), ("Middle", "Base", ["~SOLID"]), ("Child", "Middle", []));
        Built(classes, "Middle");

        Assert.That(Has(Built(classes, "Child"), "SOLID"), Is.False);
        Assert.That(Has(Built(classes, "Child"), "SOLID"), Is.False, "building it again");
    }

    [Test]
    public void A_Nearer_Class_Can_Put_Back_A_Flag_An_Ancestor_Took_Away()
    {
        var classes = Classes(("Base", null, ["SOLID"]), ("Middle", "Base", ["~SOLID"]), ("Child", "Middle", ["SOLID"]));

        Assert.That(Has(Built(classes, "Child"), "SOLID"));
    }
}
