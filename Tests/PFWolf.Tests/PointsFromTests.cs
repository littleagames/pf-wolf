using PFWolf.Assets;
using PFWolf.Entities;
using PFWolf.Entities.Actors;
using PFWolf.Loaders;

namespace PFWolf.Tests;

/// <summary>Which of an enemy's deaths give its points (game-info rules.points-from, the points.from property)</summary>
public class PointsFromTests
{
    private const string Yaml = """
        Monster: {}
        Guard:
          parent: Monster
        Clone:
          parent: Guard
          properties:
            "points.from": [player, World, enemies]
        Worthless:
          parent: Guard
          properties:
            "points.from": []
        TrapOnly:
          parent: Guard
          properties:
            "points.from": world
        """;

    private static Monster Make(string className, GameSession session)
    {
        var monster = (Monster)new InventoryManager(ActorDefs.Metadata(Yaml)).CreateActor(className)!;
        monster.World = new ActorWorld(null!, null!, null!, null!, null!, null!, null!, null!, null!, null!, null!, null!,
            null!, null!, null!, null!, null!, null!, null!, null, null, session);
        return monster;
    }

    private static string[] Paying(Monster monster) =>
        [.. new[] { "player", "world", "enemies", "self" }.Where(monster.PaysPointsFor)];

    [Test]
    public void All_But_An_Enemys_Kills_Pay_By_Default()
    {
        Assert.That(Paying(Make("Guard", new GameSession())), Is.EqualTo(new[] { "player", "world", "self" }));
        Assert.That(new GameInfoAsset().Rules.PointsFrom, Is.EqualTo(new[] { "player", "world", "self" }));
    }

    [TestCase("[player, world, enemies, self]", new[] { "player", "world", "enemies", "self" })]
    [TestCase("[player]", new[] { "player" })]
    [TestCase("[]", new string[0])]
    public void Game_Info_Sets_It_For_Every_Enemy(string yaml, string[] pays)
    {
        // Arrange
        var info = YamlDataEntryLoader.Deserialize<GameInfoAsset>($"rules:\n  points-from: {yaml}\n");
        var session = new GameSession { PointsFrom = info.Rules.PointsFrom };

        // Assert: its list in place of the default, not added to it
        Assert.That(Paying(Make("Guard", session)), Is.EqualTo(pays));
    }

    [TestCase("Clone", new[] { "player", "world", "enemies" })]
    [TestCase("Worthless", new string[0])]
    [TestCase("TrapOnly", new[] { "world" })]
    public void A_Class_Has_Its_Own_In_Place_Of_The_Games(string className, string[] pays)
    {
        // Arrange: every death pays in this game
        var session = new GameSession { PointsFrom = ["player", "world", "enemies", "self"] };

        // Assert
        Assert.That(Paying(Make(className, session)), Is.EqualTo(pays));
    }

    [Test]
    public void What_Killed_It_Is_A_Player_The_World_Another_Enemy_Or_Itself()
    {
        Assert.That(Monster.PointsSourceOf(new PlayerPawn { Name = "Player" }, false), Is.EqualTo("player"));
        Assert.That(Monster.PointsSourceOf(new Monster { Name = "Barrel" }, false), Is.EqualTo("enemies"));
        Assert.That(Monster.PointsSourceOf(null, false), Is.EqualTo("world"));
        Assert.That(Monster.PointsSourceOf(null, true), Is.EqualTo("self"));
    }
}

/// <summary>
/// The same in the real game, headless: on Wolf3D's MAP01 a bomb worth 1000 blows itself up
/// (A_SelfDestruct on a plain Monster), a barrel's blast kills a target worth 100, and the console
/// kills one worth 10. Needs Wolf3D's data files.
/// </summary>
[Category("GameData")]
public class PointsFromGameTests
{
    [TestCase(null, null, 1010, TestName = "By_Default_An_Enemys_Kill_Gives_Nothing")]
    [TestCase("[player, world, enemies, self]", null, 1110, TestName = "With_Enemies_A_Barrels_Kill_Pays_Too")]
    [TestCase("[player, world, enemies, self]", "[player, world, enemies]", 110, TestName = "A_Class_Can_Leave_Out_Blowing_Itself_Up")]
    [TestCase("[]", null, 0, TestName = "With_An_Empty_List_No_Death_Pays")]
    public void Scores(string? game, string? bomb, int expected)
    {
        var workFolder = Path.Combine(Path.GetTempPath(), "pfwolf-points-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(workFolder);
        try
        {
            // Arrange
            HeadlessGame.PrepareFolder(workFolder, "wolf3d");
            var mod = Path.Combine(workFolder, "points-mod");
            Directory.CreateDirectory(Path.Combine(mod, "actordefs"));
            File.WriteAllText(Path.Combine(mod, "modinfo.yaml"), "name: Points test\nversion: \"1\"\ngame-packs: [wolf3d]\n");
            if (game != null)
                File.WriteAllText(Path.Combine(mod, "game-info.yaml"), $"rules:\n  points-from: {game}\n");
            File.WriteAllText(Path.Combine(mod, "actordefs", "points.yaml"), $$"""
                PointsTarget:
                  parent: Monster
                  states:
                    Spawn:
                      - { sprite: GARD, frames: [A], tics-per-frame: -1 }
                    Chase:                  # (killall's enemies have one)
                      - { sprite: GARD, frames: [A], tics-per-frame: -1 }
                    Death:
                      - { sprite: GARD, frames: [N], tics-per-frame: -1 }
                  properties: { health: 5, points: 100 }
                PointsTargetTen:
                  parent: PointsTarget
                  properties: { points: 10 }
                PointsBarrel:
                  parent: PointsTarget
                  states:
                    Death:
                      - { sprite: GARD, frames: [N], tics-per-frame: 5, action: "A_Explode(500, 500, 2)" }
                      - { sprite: GARD, frames: [N], tics-per-frame: -1 }
                  properties: { points: 0 }
                PointsBomb:
                  parent: PointsTarget
                  states:
                    Spawn:
                      - { sprite: GARD, frames: [A], tics-per-frame: 10, action: A_SelfDestruct }
                      - { sprite: GARD, frames: [A], tics-per-frame: -1 }
                  properties: { points: 1000{{(bomb == null ? "" : $", points.from: {bomb}")}} }
                """);

            // Act
            var (exitCode, output) = HeadlessGame.Run(workFolder, "wolf3d",
                "wait 5; god; summon PointsTarget 0 31 57; summon PointsBarrel 0 31 56; wait 5; killall PointsBarrel; wait 30; "
                + "summon PointsBomb 0 33 57; wait 40; summon PointsTargetTen 0 33 56; wait 5; killall PointsTargetTen; wait 5; "
                + "lua for _, a in ipairs(game.actors()) do if a.name:find('Points') then print('LEFT', a.name, a.state) end end; "
                + "give points 1; quit",
                TimeSpan.FromMinutes(2), extraArgs: ["--warp", "MAP01", "--cheats"], mods: mod);
            foreach (var line in output.Where(line => !line.StartsWith("Movie ")))
                TestContext.Out.WriteLine(line);
            Assert.That(exitCode, Is.Zero, string.Join(Environment.NewLine, output.TakeLast(30)));

            // Assert: all four died, whatever they paid
            var left = output.Where(line => line.StartsWith("LEFT")).ToList();
            Assert.That(left, Has.Count.EqualTo(4));
            Assert.That(left, Has.All.Contains("Death"));
            Assert.That(output, Has.Some.EqualTo($"Score is {expected + 1}"), "with the point given to read it");
        }
        finally
        {
            try { Directory.Delete(workFolder, recursive: true); } catch (IOException) { }
        }
    }
}
