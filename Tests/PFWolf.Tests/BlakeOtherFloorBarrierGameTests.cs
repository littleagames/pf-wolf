namespace PFWolf.Tests;

/// <summary>
/// Aliens of Gold's barrier switches for another floor's barriers, headless (bstone's barrier
/// table, 3d_act2.cpp ActivateWallSwitch): mission 1 floor 4 (MAP05) has two, both on, whose F8
/// codes name floor 7 (MAP08: the posts at 30,6..8) and floor 6 (MAP07: 34,59..61). The switches
/// are used from the open tiles beside them (`use`); `map` goes to another floor as a warp does,
/// keeping the floors left. `tp 30 7` only goes onto open floor, so whether it gets there tells
/// whether the posts block. Needs the Aliens of Gold data files.
/// </summary>
[Category("GameData")]
public class BlakeOtherFloorBarrierGameTests
{
    // The floor 7 switch, used; then the message up. Uses 300 tics apart: the same message
    // still up isn't shown again
    private const string UseFloor7Switch = "tp 16 9 180; use; wait 2; msg_list; wait 300";
    private const string Floor7Posts = "map MAP08; wait 5; actors PostBarrier; tp 30 7; tp 29 7";

    private static List<string> Play(string commands)
    {
        var workFolder = Path.Combine(Path.GetTempPath(), "pfwolf-otherfloor-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(workFolder);
        try
        {
            HeadlessGame.PrepareFolder(workFolder, "blake-aog");
            var (exitCode, output) = HeadlessGame.Run(workFolder, "blake", "wait 5; killall; wait 430; " + commands + "; quit",
                TimeSpan.FromMinutes(2), extraArgs: ["--warp", "MAP05", "--skill", "3", "--cheats"]);
            foreach (var line in output.Where(line => !line.StartsWith("Movie ")))
                TestContext.Out.WriteLine(line);
            Assert.That(exitCode, Is.Zero, string.Join(Environment.NewLine, output.TakeLast(30)));
            return output;
        }
        finally
        {
            try { Directory.Delete(workFolder, recursive: true); } catch (IOException) { }
        }
    }

    // Each `tp 30 7` in turn: true where it got between the posts, false where it was refused
    private static List<bool> OntoPosts(List<string> output) =>
        [.. output.Where(line => line is "Teleported to 30,7" or "tp: tile 30,7 is not open floor")
            .Select(line => line.StartsWith("Teleported"))];

    // The posts' states, each time `actors PostBarrier` listed them
    private static List<string> PostStates(List<string> output, string tile) =>
        [.. output.Where(line => line.StartsWith($"PostBarrier at {tile} "))];

    [Test]
    public void A_Switch_Turns_Off_Another_Floors_Barriers_And_Names_That_Floor()
    {
        // Act: both switches thrown, then floor 7 and floor 6 gone to
        var output = Play($"god; {UseFloor7Switch}; tp 17 10 270; use; wait 2; msg_list; "
            + $"{Floor7Posts}; map MAP07; wait 5; actors PostBarrier");

        // Assert: bstone's message, the linked floor's number in it
        Assert.That(output, Has.Some.Matches(@"^Message up: Default, \d+ tics: DEACTIVATING BARRIER ON FLOOR 7$"));
        Assert.That(output, Has.Some.Matches(@"^Message up: Default, \d+ tics: DEACTIVATING BARRIER ON FLOOR 6$"));
        // floor 7's linked posts off and passable; its others still on
        foreach (var tile in new[] { "30,6", "30,7", "30,8" })
            Assert.That(PostStates(output, tile), Has.Count.EqualTo(1).And.All.Contains("state Inactive"), tile);
        Assert.That(PostStates(output, "58,17"), Has.All.Contains("state Spawn"), "not linked to the switch");
        Assert.That(OntoPosts(output), Is.EqualTo(new[] { true }));
        // and floor 6's
        foreach (var tile in new[] { "34,59", "34,60", "34,61" })
            Assert.That(PostStates(output, tile), Has.Count.EqualTo(1).And.All.Contains("state Inactive"), tile);
    }

    [Test]
    public void A_Switch_Thrown_Back_Turns_The_Kept_Floors_Barriers_Back_On()
    {
        // Act: off, floor 7 seen (and kept), back to floor 4 to throw it again, floor 7 again
        var output = Play($"god; {UseFloor7Switch}; {Floor7Posts}; map MAP05; wait 5; {UseFloor7Switch}; {Floor7Posts}");

        // Assert: the second throw turns them on, and floor 7 has them on when it's come back to
        Assert.That(output, Has.Some.Matches(@"^Message up: Default, \d+ tics: ACTIVATING BARRIER ON FLOOR 7$"));
        Assert.That(PostStates(output, "30,7").Select(line => line.Contains("state Inactive")), Is.EqualTo(new[] { true, false }));
        Assert.That(PostStates(output, "30,7")[1], Does.Contain("state Spawn"), "crackling again");
        Assert.That(OntoPosts(output), Is.EqualTo(new[] { true, false }), "passable, then blocking");
    }

    [Test]
    public void A_Saved_Game_Keeps_What_Was_Switched_On_Another_Floor()
    {
        // Act: off and saved, thrown back on, the save loaded, then floor 7
        var output = Play($"god; {UseFloor7Switch}; save off; {UseFloor7Switch}; load off; wait 5; {Floor7Posts}");

        // Assert: off, as saved
        Assert.That(output, Has.Some.Matches(@"^Message up: Default, \d+ tics: ACTIVATING BARRIER ON FLOOR 7$"), "thrown back on before the load");
        Assert.That(PostStates(output, "30,7"), Has.Count.EqualTo(1).And.All.Contains("state Inactive"));
        Assert.That(OntoPosts(output), Is.EqualTo(new[] { true }));
    }

    [Test]
    public void Dying_Puts_Back_What_Was_Switched_On_Another_Floor()
    {
        // Act: thrown, then killed; the floor starts over (bstone's gamestate, barrier table and
        // all, goes back to how it was coming in), then floor 7
        var output = Play($"{UseFloor7Switch}; hurt 999; wait 20; {Floor7Posts}");

        // Assert: still on
        Assert.That(output, Has.Some.EqualTo("You died."));
        Assert.That(output, Has.Some.Matches(@"^Message up: Default, \d+ tics: DEACTIVATING BARRIER ON FLOOR 7$"));
        Assert.That(PostStates(output, "30,7"), Has.Count.EqualTo(1).And.All.Contains("state Spawn"));
        Assert.That(OntoPosts(output), Is.EqualTo(new[] { false }));
    }
}
