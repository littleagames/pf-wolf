using PFWolf.Assets;

namespace PFWolf.Tests;

/// <summary>
/// Messages shown about something (the attack info's attacker class) come down early when it
/// goes: HudMessageManager.EndFrom, as Blake Stone's KillActor ends "ATTACKING:"
/// </summary>
public class HudMessageSourceTests
{
    private HudMessageManager _messages = null!;

    [SetUp]
    public void Make() =>
        _messages = new HudMessageManager(new Lazy<AssetManager>(() => new AssetManager()), new Lazy<ConsoleManager>(new ConsoleManager()));

    [Test]
    public void Ending_Its_Source_Takes_A_Message_Down_On_The_Next_Tick()
    {
        // Arrange: attack info about a rent-a-cop
        _messages.Show(HudMessageKind.Other, "ATTACKING: RENT-A-COP", source: "RentACop");

        // Act: one of the class is killed
        _messages.EndFrom("RentACop");

        // Assert: up for this tic still, gone on the next
        Assert.That(_messages.Messages, Has.Count.EqualTo(1));
        _messages.Tick(1);
        Assert.That(_messages.Messages, Is.Empty);
    }

    [Test]
    public void Another_Source_Ending_Leaves_It_Up()
    {
        _messages.Show(HudMessageKind.Other, "ATTACKING: RENT-A-COP", source: "RentACop");

        _messages.EndFrom("ProGuard");
        _messages.Tick(1);

        Assert.That(_messages.Messages.Select(m => m.Text), Is.EqualTo(new[] { "ATTACKING: RENT-A-COP" }));
    }

    [Test]
    public void A_Message_With_No_Source_Is_Never_Ended_Early()
    {
        _messages.Show(HudMessageKind.Other, "FOOD TOKEN");

        _messages.EndFrom("RentACop");
        _messages.Tick(1);

        Assert.That(_messages.Messages, Has.Count.EqualTo(1));
    }

    [Test]
    public void The_Same_Text_From_Another_Source_Takes_The_New_Source()
    {
        // Arrange: two classes that share one attack message; the second hit is the last attacker
        _messages.Show(HudMessageKind.Other, "ATTACKING: MUTANT", source: "MutantHuman1");
        _messages.Show(HudMessageKind.Other, "ATTACKING: MUTANT", source: "MutantHuman2");

        // Act: the first class is killed
        _messages.EndFrom("MutantHuman1");
        _messages.Tick(1);

        // Assert: it's about the second now, so it stays
        Assert.That(_messages.Messages, Has.Count.EqualTo(1));
        Assert.That(_messages.Messages[0].Source, Is.EqualTo("MutantHuman2"));
    }
}
