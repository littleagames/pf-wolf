namespace PFWolf.Tests;

/// <summary>
/// Messages a script shows as a level starts (game.message from game.onspawn or game.onlevel) are
/// up once it's playing, and the last level's are gone: in a new game, on the next map, in a
/// loaded game, in a demo, and on a floor warped to (Blake Stone). Needs the games' data files.
/// </summary>
[Category("GameData")]
public class LevelStartMessageGameTests
{
    // A message from each hook: one kept up to date by a key, and a plain one
    private const string Script = """
        game.onspawn(function(player, reason) game.message("Spawned " .. reason, nil, "spawned") end)
        game.onlevel(function(reason, map) game.message("Welcome to " .. map .. " " .. reason) end)
        """;

    private string _workFolder = "";

    [SetUp]
    public void SetUp()
    {
        _workFolder = Path.Combine(Path.GetTempPath(), "pfwolf-levelmsg-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_workFolder);
    }

    [TearDown]
    public void TearDown()
    {
        try { Directory.Delete(_workFolder, recursive: true); } catch (IOException) { }
    }

    [Test]
    public void A_New_Levels_Messages_Are_Up_And_The_Last_Levels_Are_Gone()
    {
        // Act
        var lists = Play("wolf3d", "MAP01", Script,
            "wait 5; echo LIST; msg_list; msg Old news; echo LIST; msg_list; map MAP02; wait 5; echo LIST; msg_list; quit");

        // Assert
        Assert.That(lists[0], Is.EqualTo(new[] { "Spawned new", "Welcome to MAP01 new" }));
        Assert.That(lists[1], Has.Member("Old news"));
        Assert.That(lists[2], Is.EqualTo(new[] { "Spawned new", "Welcome to MAP02 new" }));
    }

    [Test]
    public void A_Loaded_Games_Message_Is_Up_And_The_One_Before_It_Gone()
    {
        // Act
        var lists = Play("wolf3d", "MAP01", Script,
            "wait 5; save Test; wait 2; msg Old news; echo LIST; msg_list; load Test; wait 5; echo LIST; msg_list; quit");

        // Assert: (game.onspawn isn't called for a loaded game)
        Assert.That(lists[0], Has.Member("Old news"));
        Assert.That(lists[1], Is.EqualTo(new[] { "Welcome to MAP01 loaded" }));
    }

    [Test]
    public void A_Demos_Messages_Are_Up()
    {
        // Arrange
        var demos = Directory.CreateDirectory(Path.Combine(_workFolder, "demos")).FullName;
        File.WriteAllBytes(Path.Combine(demos, "DEMO1.dmo"), HeadlessGame.ScriptedDemo(0, new HeadlessGame.DemoStep(0, 0, 0, 140)));

        // Act
        var lists = Play("wolf3d", null, Script, "playdemo 1; wait 5; echo LIST; msg_list; quit");

        // Assert
        Assert.That(lists[0], Is.EqualTo(new[] { "Spawned new", "Welcome to MAP01 new" }));
    }

    [Test]
    public void A_Floor_Warped_To_Says_What_Its_Script_Does_In_Place_Of_Transporting()
    {
        // Act: Planet Strike's teleporter wall at 11,42 to MAP21 (PlanetStrikeTeleportGameTests)
        var lists = Play("planetstrike", "MAP02", """
            game.onlevel(function(reason, map) if map == "MAP21" then game.message("Welcome to " .. map) end end)
            """, "wait 5; god; tp 10 42 0; wait 2; use; wait 5; echo LIST; msg_list; quit");

        // Assert: the info area holds one message
        Assert.That(lists[0], Is.EqualTo(new[] { "Welcome to MAP21" }));
    }

    [Test]
    public void A_Floor_Warped_To_With_Nothing_To_Say_Is_Still_Transporting()
    {
        // Act
        var lists = Play("planetstrike", "MAP02", "", "wait 5; god; tp 10 42 0; wait 2; use; wait 5; echo LIST; msg_list; quit");

        // Assert
        Assert.That(lists[0], Is.EqualTo(new[] { "TRANSPORTING..." }));
    }

    // Runs the commands with a mod of the script: the texts each "echo LIST; msg_list" listed
    private List<List<string>> Play(string pack, string? map, string script, string commands)
    {
        HeadlessGame.PrepareFolder(_workFolder, pack);
        var mod = Path.Combine(_workFolder, "levelmsg");
        Directory.CreateDirectory(Path.Combine(mod, "scripts"));
        File.WriteAllText(Path.Combine(mod, "modinfo.yaml"), $"name: Level messages\nversion: \"1\"\ngame-packs: [{pack}]\n");
        File.WriteAllText(Path.Combine(mod, "game-info.yaml"), "setting-defaults:\n  messages: true\n");
        File.WriteAllText(Path.Combine(mod, "scripts", "messages.lua"), script);

        var (exitCode, output) = HeadlessGame.Run(_workFolder, pack, commands, TimeSpan.FromMinutes(2),
            extraArgs: map == null ? ["--cheats"] : ["--warp", map, "--cheats"], mod);
        var log = string.Join(Environment.NewLine, output);
        TestContext.Out.WriteLine(log);
        Assert.That(exitCode, Is.Zero, log);

        var lists = new List<List<string>>();
        foreach (var line in output)
        {
            if (line.Trim() == "LIST")
                lists.Add([]);
            else if (line.StartsWith("Message up: ") && lists.Count > 0)
                lists[^1].Add(line[(line.IndexOf(" tics: ", StringComparison.Ordinal) + " tics: ".Length)..]);
        }
        Assert.That(lists, Is.Not.Empty, log);
        return lists;
    }
}
