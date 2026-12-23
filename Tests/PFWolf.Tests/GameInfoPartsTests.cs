using PFWolf.Assets;
using PFWolf.Editor.Definitions;
using PFWolf.Editor.Editing;
using PFWolf.Loaders;
using YamlDotNet.RepresentationModel;

namespace PFWolf.Tests;

/// <summary>
/// game-info split into parts: game-info/*.yaml laid over game-info.yaml all the way down, in
/// pfwolf.pk3 and in mods, and the editor reading and writing them as the game does
/// </summary>
public class GameInfoPartsTests
{
    private const string Mod = @"C:\mods\mymod";

    private static PfWolfPk3Loader Load(Dictionary<string, string> baseFiles, Dictionary<string, string>? modFiles = null)
    {
        var basePk3 = new MemoryAssetSource("pfwolf.pk3", new(baseFiles)
        {
            ["gamepacks/gamepack-info.yaml"] = "alpha:\n  title: Alpha\n  game-palette: pal\nbeta:\n  title: Beta\n  game-palette: pal\n  base-pack: alpha\n",
        });
        return new PfWolfPk3Loader([basePk3], "beta", "beta", modFiles == null ? [] : [new MemoryAssetSource("mod", modFiles)]);
    }

    private static GameInfoAsset GameInfo(PfWolfPk3Loader loader) => loader.Load<GameInfoAsset>("beta/game-info");

    [Test]
    public void A_Packs_Parts_Are_Laid_Over_Its_Game_Info_Whatever_Order_They_Are_Listed_In()
    {
        // Act: the part listed before game-info.yaml, and the base pack's parts under the pack's
        var info = GameInfo(Load(new()
        {
            ["gamepacks/alpha/game-info/maps.yaml"] = "maps:\n  MAP01: { name: First, music: ALPHA }\n",
            ["gamepacks/alpha/game-info.yaml"] = "extra-life-score: 1000\nmaps:\n  MAP01: { name: Overruled, par-time: 90 }\n",
            ["gamepacks/beta/game-info/maps.yaml"] = "maps:\n  MAP01: { music: BETA }\n",
            ["gamepacks/beta/game-info.yaml"] = "extra-life-score: 2000\n",
        }));

        // Assert
        Assert.That(info.ExtraLifeScore, Is.EqualTo(2000));
        Assert.That(info.Maps["MAP01"].Name, Is.EqualTo("First"));
        Assert.That(info.Maps["MAP01"].ParTime, Is.EqualTo(90));
        Assert.That(info.Maps["MAP01"].Music, Is.EqualTo("BETA"));
    }

    [Test]
    public void A_Skill_Has_Its_Own_Extra_Life_Score_Only_Where_It_Gives_One()
    {
        // Act
        var skills = GameInfo(Load(new()
        {
            ["gamepacks/beta/game-info.yaml"] = "extra-life-score: 2000\nskills:\n  EASY: { name: Easy, extra-life-score: 500 }\n  HARD: { name: Hard }\n",
        })).Skills;

        // Assert
        Assert.That(skills["EASY"].ExtraLifeScore, Is.EqualTo(500));
        Assert.That(skills["HARD"].ExtraLifeScore, Is.Null);
    }

    [Test]
    public void A_Mods_Game_Info_Parts_Load_From_Its_Root_And_Its_Games_Folder()
    {
        // Act
        var loader = Load(new() { ["gamepacks/beta/game-info.yaml"] = "maps:\n  MAP01: { name: First, music: BETA }\n" }, new()
        {
            ["game-info/maps.yaml"] = "maps:\n  MAP01: { name: Mine }\n",
            ["gamepacks/beta/game-info/music.yaml"] = "maps:\n  MAP01: { music: MINE }\n",
            ["game-info/deeper/x.yaml"] = "extra-life-score: 5\n",
        });

        // Assert
        Assert.That(GameInfo(loader).Maps["MAP01"].Name, Is.EqualTo("Mine"));
        Assert.That(GameInfo(loader).Maps["MAP01"].Music, Is.EqualTo("MINE"));
        Assert.That(GameInfo(loader).ExtraLifeScore, Is.Not.EqualTo(5));
        Assert.That(loader.Warnings, Has.One.Contains("game-info/deeper/"));
    }

    [Test]
    public void A_Parts_Misspelt_Key_Is_Warned_Of_In_That_File()
    {
        // Act
        var loader = Load(new() { ["gamepacks/beta/game-info.yaml"] = "extra-life-score: 1\n" }, new() { ["game-info/maps.yaml"] = "mapz: {}\n" });

        // Assert
        Assert.That(loader.Warnings, Has.One.EqualTo("mod: game-info/maps.yaml:1: mapz isn't read (GameInfoAsset has no mapz)"));
    }

    private static DefinitionSet Set(params DefinitionFile[] mods)
        => new(DefinitionKind.GameInfo, "wolf3d",
        [
            new DefinitionFile(null, "gamepacks/wolf3d/game-info.yaml", "", "extra-life-score: 40000\n"),
            new DefinitionFile(null, "gamepacks/wolf3d/game-info/maps.yaml", "", "maps:\n  MAP01: { name: First }\n  MAP02: { name: Second }\n"),
            .. mods,
        ]);

    [Test]
    public void The_Editor_Saves_A_Level_Into_The_Mods_Part_That_Has_Its_Levels()
    {
        // Arrange: the mod keeps its levels in game-info/maps.yaml, MAP01 among them
        var set = Set(
            new DefinitionFile(Mod, "game-info.yaml", "", "extra-life-score: 20000\n"),
            new DefinitionFile(Mod, "game-info/maps.yaml", "", "maps:\n  MAP01: { name: Mine }\n"));

        // Act
        var changed = set.PlanWrite(["maps", "MAP01"], new YamlMappingNode { { "name", "Changed" } }, Mod);
        var added = set.PlanWrite(["maps", "MAP02"], new YamlMappingNode { { "name", "Also mine" } }, Mod);
        var setting = set.PlanWrite(["extra-life-score"], new YamlScalarNode("30000"), Mod);

        // Assert
        Assert.That(changed.File.EntryPath, Is.EqualTo("game-info/maps.yaml"));
        Assert.That(added.File.EntryPath, Is.EqualTo("game-info/maps.yaml"));
        Assert.That(setting.File.EntryPath, Is.EqualTo("game-info.yaml"));
    }

    [Test]
    public void The_Editor_Reads_A_Mods_Parts_After_Its_Game_Info()
    {
        // Arrange
        var folder = Path.Combine(Path.GetTempPath(), $"pfwolf-gameinfo-parts-{Guid.NewGuid():N}");
        Directory.CreateDirectory(Path.Combine(folder, "game-info"));
        try
        {
            File.WriteAllText(Path.Combine(folder, "game-info", "maps.yaml"), "maps:\n  MAP01: { name: Part }\n");
            File.WriteAllText(Path.Combine(folder, "game-info.yaml"), "maps:\n  MAP01: { name: Root }\n");
            File.WriteAllText(Path.Combine(folder, "modinfo.yaml"), "name: Parts\n");

            // Act
            var files = DefinitionSet.ReadModFiles(DefinitionKind.GameInfo, folder).Select(file => file.EntryPath.Replace('\\', '/')).ToList();
            var levelFile = GameInfoFile.FileFor(folder, "MAP01");

            // Assert: the part has the last say, so a level's properties go in it
            Assert.That(files, Is.EqualTo(new[] { "game-info.yaml", "game-info/maps.yaml" }));
            Assert.That(levelFile.Replace('\\', '/'), Is.EqualTo("game-info/maps.yaml"));
            Assert.That(GameInfoFile.FileFor(folder, "MAP09").Replace('\\', '/'), Is.EqualTo("game-info/maps.yaml"));
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [TestCase("game-info/maps.yaml", true, "gamepacks/wolf3d/game-info/maps.yaml")]
    [TestCase("gamepacks/wolf3d/game-info/maps.yaml", false, "gamepacks/wolf3d/game-info/maps.yaml")]
    public void A_Part_Is_Game_Info_In_The_Yaml_Files(string path, bool isMod, string loaded)
    {
        Assert.That(YamlFileTypes.LoadedPath(path, isMod, "wolf3d"), Is.EqualTo(loaded));
        Assert.That(YamlFileTypes.KindOf(path, isMod), Is.EqualTo(DefinitionKind.GameInfo));
        Assert.That(YamlFileTypes.Describe(path, isMod), Is.EqualTo("game info"));
    }

    [Test]
    public void A_Mod_Changes_A_Pk3_Part_In_Its_Own_Part()
        => Assert.That(YamlFileTypes.ModPathFor("gamepacks/wolf3d/game-info/maps.yaml", out _), Is.EqualTo("game-info/maps.yaml"));
}
