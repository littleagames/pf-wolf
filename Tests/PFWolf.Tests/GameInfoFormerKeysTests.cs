using PFWolf.Assets;
using PFWolf.Definitions;
using PFWolf.Editor.Definitions;
using PFWolf.Editor.ViewModels;
using PFWolf.Loaders;
using YamlDotNet.RepresentationModel;

namespace PFWolf.Tests;

/// <summary>
/// game-info's settings as written before 0.9.5, each a key at the root (death-fade-style), read
/// in the groups they're written in now (fades: death: style), by the game and the editor
/// </summary>
public class GameInfoFormerKeysTests
{
    private const string Mod = @"C:\mods\mymod";

    private static PfWolfPk3Loader Load(string baseGameInfo, string? modGameInfo = null)
    {
        var basePk3 = new MemoryAssetSource("pfwolf.pk3", new()
        {
            ["gamepacks/gamepack-info.yaml"] = "alpha:\n  title: Alpha\n  game-palette: pal\n",
            ["gamepacks/alpha/game-info.yaml"] = baseGameInfo,
        });
        return new PfWolfPk3Loader([basePk3], "alpha", "alpha",
            modGameInfo == null ? [] : [new MemoryAssetSource("mod", new() { ["game-info.yaml"] = modGameInfo })]);
    }

    private static GameInfoAsset GameInfo(PfWolfPk3Loader loader) => loader.Load<GameInfoAsset>("alpha/game-info");

    [Test]
    public void Every_Former_Key_Has_A_Place_The_Grouped_Game_Info_Reads()
    {
        foreach (var (former, path) in GameInfoFormerKeys.Moves)
        {
            var field = DefinitionSchemas.GameInfo.Field(path[0]);
            foreach (var step in path.Skip(1))
                field = field?.Field(step);
            Assert.That(field, Is.Not.Null, $"{former} -> {string.Join(".", path)}");
            Assert.That(DefinitionSchemas.GameInfo.Field(former), Is.Null, former);
        }
    }

    [Test]
    public void Former_Keys_Read_In_Their_Groups()
    {
        // Act
        var info = YamlDataEntryLoader.Deserialize<GameInfoAsset>(
            "death-fade-style: melt\ndeath-fade-color: Red\nmenu-music: MENU\ndemo-skill: HARD\nmenu-easter-eggs:\n  - keys: [I, D]\n" +
            "pushwall-speed: 4\nareas-mark-player: true\nblast-flash: Flash\nquick-load-after-death: \"Load?\"\nlevel-start-tics: 210\n");

        // Assert
        Assert.That(info.Fades.Death.Style, Is.EqualTo("melt"));
        Assert.That(info.Fades.Death.Color, Is.EqualTo("Red"));
        Assert.That(info.Music.Menu, Is.EqualTo("MENU"));
        Assert.That(info.Demos.Skill, Is.EqualTo("HARD"));
        Assert.That(info.Menu.EasterEggs, Has.Count.EqualTo(1));
        Assert.That(info.Pushwalls.Speed, Is.EqualTo(4));
        Assert.That(info.Rules.AreasMarkPlayer, Is.True);
        Assert.That(info.Blasts.Flash, Is.EqualTo("Flash"));
        Assert.That(info.Death.QuickLoad, Is.EqualTo("Load?"));
        Assert.That(info.LevelStart.Tics, Is.EqualTo(210));
    }

    [Test]
    public void In_One_File_The_Grouped_Way_Wins_Over_A_Former_Key()
    {
        // Act
        var info = YamlDataEntryLoader.Deserialize<GameInfoAsset>("death-fade-style: melt\nfades:\n  death: { style: burn }\n  menu: { tics: 5 }\nmenu-fade-tics: 9\n");

        // Assert
        Assert.That(info.Fades.Death.Style, Is.EqualTo("burn"));
        Assert.That(info.Fades.Menu.Tics, Is.EqualTo(5));
    }

    [Test]
    public void A_Mods_Former_Key_Changes_Only_That_Setting_Of_A_Grouped_Base()
    {
        // Act
        var info = GameInfo(Load("fades:\n  death: { style: fizzle, tics: 70, color: Maroon }\nmusic: { intro: INTRO }\n",
            "death-fade-style: melt\nmenu-music: MENU\n"));

        // Assert
        Assert.That(info.Fades.Death.Style, Is.EqualTo("melt"));
        Assert.That(info.Fades.Death.Tics, Is.EqualTo(70));
        Assert.That(info.Fades.Death.Color, Is.EqualTo("Maroon"));
        Assert.That(info.Music.Intro, Is.EqualTo("INTRO"));
        Assert.That(info.Music.Menu, Is.EqualTo("MENU"));
    }

    [Test]
    public void A_Mods_Former_Key_Tagged_Remove_Takes_The_Grouped_Setting_Out()
    {
        // Act
        var loader = Load("menu:\n  backdrop: Back\n  easter-eggs:\n    - keys: [I, D]\n", "menu-easter-eggs: !remove\n");

        // Assert
        Assert.That(GameInfo(loader).Menu.EasterEggs, Is.Null.Or.Empty);
        Assert.That(GameInfo(loader).Menu.Backdrop, Is.EqualTo("Back"));
        Assert.That(loader.Warnings, Is.Empty);
    }

    [Test]
    public void A_Former_Base_Under_A_Grouped_Mod_Reads_Too()
    {
        // Act
        var info = GameInfo(Load("death-fade-style: fizzle\ndeath-fade-tics: 70\n", "fades:\n  death: { style: melt }\n"));

        // Assert
        Assert.That(info.Fades.Death.Style, Is.EqualTo("melt"));
        Assert.That(info.Fades.Death.Tics, Is.EqualTo(70));
    }

    private static DefinitionSet Set(string modText)
        => new(DefinitionKind.GameInfo, "wolf3d",
        [
            new DefinitionFile(null, "gamepacks/wolf3d/game-info.yaml", "", "fades:\n  death: { style: fizzle, tics: 70 }\nmusic:\n  intro: NAZI_NOR\n"),
            new DefinitionFile(Mod, "game-info.yaml", "", modText),
        ]);

    [Test]
    public void The_Editor_Shows_A_Mods_Former_Keys_In_Their_Groups()
    {
        // Act
        var set = Set("death-fade-style: melt\n");

        // Assert
        Assert.That(((YamlScalarNode)YamlNodes.Get(set.Merged, ["fades", "death", "style"])!).Value, Is.EqualTo("melt"));
        Assert.That(((YamlScalarNode)YamlNodes.Get(set.Merged, ["fades", "death", "tics"])!).Value, Is.EqualTo("70"));
        Assert.That(set.ModChanges(["fades", "death", "style"], Mod), Is.True);
        Assert.That(set.ModChanges(["music"], Mod), Is.False);
    }

    [Test]
    public void The_Editor_Writes_A_Mods_Former_Keys_The_Grouped_Way_When_It_Changes_The_File()
    {
        // Arrange: the mod's file has a comment and two former keys
        var set = Set("# my mod\nextra-life-score: 20000\ndeath-fade-style: melt\nmenu-music: MENU\n");

        // Act
        var write = set.PlanWrite(["extra-life-score"], new YamlScalarNode("30000"), Mod);

        // Assert
        var tree = YamlTree.Parse(write.NewText);
        Assert.That(write.NewText, Does.StartWith("# my mod\n"));
        Assert.That(write.NewText, Does.Not.Contain("death-fade-style").And.Not.Contain("menu-music"));
        Assert.That(((YamlScalarNode)YamlNodes.Get(tree, ["fades", "death", "style"])!).Value, Is.EqualTo("melt"));
        Assert.That(((YamlScalarNode)YamlNodes.Get(tree, ["music", "menu"])!).Value, Is.EqualTo("MENU"));
        Assert.That(((YamlScalarNode)YamlNodes.Get(tree, ["extra-life-score"])!).Value, Is.EqualTo("30000"));
        Assert.That(write.Notes, Has.Some.Contains("death-fade-style, menu-music"));
    }

    [Test]
    public void The_Editor_Takes_Out_A_Setting_A_Mod_Gives_By_Its_Former_Key()
    {
        // Arrange
        var set = Set("extra-life-score: 20000\ndeath-fade-style: melt\n");

        // Act
        var write = set.PlanTakeOut(["fades", "death", "style"], Mod);

        // Assert
        Assert.That(write.NewText, Does.Not.Contain("melt"));
        Assert.That(write.NewText, Does.Contain("extra-life-score: 20000"));
    }
}
