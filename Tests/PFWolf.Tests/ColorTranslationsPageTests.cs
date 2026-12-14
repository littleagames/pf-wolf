using PFWolf.Assets;
using PFWolf.Definitions;
using PFWolf.Editor.Definitions;
using PFWolf.Editor.ViewModels;
using YamlDotNet.RepresentationModel;

namespace PFWolf.Tests;

/// <summary>The definitions window's Color translations page: translations.yaml's translations, a list of ranges each</summary>
public class ColorTranslationsPageTests
{
    [Test]
    public void Every_Shipped_Range_Reads()
    {
        // Arrange: pfwolf.pk3's and the example mods'
        var files = Directory.GetFiles(Path.Combine(TestPaths.Pk3SourceFolder(), "gamepacks"), "translations.yaml", SearchOption.AllDirectories)
            .Concat(Directory.GetFiles(Path.Combine(TestPaths.RepoRoot(), "examples", "mods"), "translations.yaml", SearchOption.AllDirectories))
            .ToList();

        // Assert: none the game would leave out
        Assert.That(files, Is.Not.Empty);
        foreach (var file in files)
        {
            Assert.That(DefinitionKinds.Check(DefinitionKind.Translations, File.ReadAllText(file)), Is.Null, file);
            var stream = new YamlStream();
            using (var reader = new StreamReader(file))
                stream.Load(reader);
            foreach (var (name, ranges) in ((YamlMappingNode)stream.Documents[0].RootNode).Children)
                Assert.That(ColorTranslationSchema.Problems(name.ToString(), ((YamlSequenceNode)ranges).Children.Select(range => ((YamlScalarNode)range).Value)),
                    Is.Empty, $"{file}: {name}");
        }
    }

    [TestCase("96:111=32:47", true)]
    [TestCase("207:223=[255,255,255]:[110,110,120]", true)]
    [TestCase("1:254=%[0,0,0]:[2,0.35,0.3]", true)]
    [TestCase("198:206=97:101 below 10", true)]
    [TestCase("96:111", false)]
    [TestCase("96:300=32:47", false)]
    [TestCase("96:111=[1,2]:[3,4,5]", false)]
    [TestCase("96:111=32:47 below ten", false)]
    public void A_Range_Reads_As_The_Game_Reads_It(string range, bool reads)
    {
        // Assert
        Assert.That(ColorTranslationSchema.Problems("mine", [range]), reads ? Is.Empty : Is.Not.Empty);
    }

    [Test]
    public void The_Summary_Counts_The_Colors_Changed()
    {
        // Arrange: a grey palette
        var palette = Enumerable.Range(0, 256).Select(i => new PaletteColor((byte)i, (byte)i, (byte)i)).ToArray();

        // Assert
        Assert.That(ColorTranslationSchema.Summary(["96:111=32:47"], palette), Is.EqualTo((16, false)));
        Assert.That(ColorTranslationSchema.Summary(["207:223=102:111", "198:206=97:101 below 10"], palette), Is.EqualTo((26, true)));
        Assert.That(ColorTranslationSchema.Summary([], palette), Is.EqualTo((0, false)));
    }

    [Test]
    public void A_Range_The_Game_Would_Leave_Out_Is_Not_Saved()
    {
        // Arrange
        var set = new DefinitionSet(DefinitionKind.Translations, "wolf3d",
            [new DefinitionFile(null, "gamepacks/wolf3d/translations.yaml", "", "red: [\"96:111=32:47\"]\n")]);

        // Act / Assert
        Assert.That(() => set.PlanWrite(["red"], new YamlSequenceNode(new YamlScalarNode("96:111=32")), @"C:\mods\mine"), Throws.Nothing);
        Assert.That(() => set.PlanWrite(["red"], new YamlSequenceNode(new YamlScalarNode("96:111")), @"C:\mods\mine"), Throws.InstanceOf<InvalidDataException>());
    }

    [Test]
    public void A_Packs_Translation_Replaces_Its_Base_Packs_Whole_And_A_Mod_Adds_Its_Own()
    {
        // Arrange
        var set = new DefinitionSet(DefinitionKind.Translations, "spear",
        [
            new DefinitionFile(null, "gamepacks/wolf3d/translations.yaml", "", "red: [\"96:111=32:47\", \"1:2=3:4\"]\nblue: [\"96:111=144:159\"]\n"),
            new DefinitionFile(null, "gamepacks/spear/translations.yaml", "", "red: [\"96:111=40:47\"]\n"),
            new DefinitionFile(@"C:\mods\mine", "translations.yaml", "", "mine: [\"1:254=%[0,0,0]:[2,0,0]\"]\n"),
        ]);

        // Act / Assert
        Assert.That((YamlNodes.Get(set.Merged, ["red"]) as YamlSequenceNode)?.Children.Select(range => range.ToString()), Is.EqualTo(new[] { "96:111=40:47" }));
        Assert.That(set.Entries(baseOnly: false).Select(entry => entry.Name), Is.EquivalentTo(new[] { "red", "blue", "mine" }));
    }

    [Test]
    public void Translations_Yaml_Is_A_Kind_Of_Definitions_And_Player_Colors_Name_Them()
    {
        // Assert
        Assert.That(YamlFileTypes.KindOf("gamepacks/wolf3d/translations.yaml", isMod: false), Is.EqualTo(DefinitionKind.Translations));
        Assert.That(YamlFileTypes.KindOf("translations.yaml", isMod: true), Is.EqualTo(DefinitionKind.Translations));
        Assert.That(DefinitionKinds.IsModFile(DefinitionKind.Translations, "translations.yaml"), Is.True);
        Assert.That(new DefinitionsViewModel().Translations.Title, Is.EqualTo("Color translations"));
        // player-colors are translations' names, not colors (its "color" had made it a color field)
        Assert.That(FieldSchema.For(typeof(GameInfoAsset)).Field("player-colors")!.Hint, Is.EqualTo(FieldHint.Translation));
        Assert.That(ColorTranslationSchema.Translation("red").Item!.Hint, Is.EqualTo(FieldHint.None), "a range isn't offered names");
        Assert.That(ColorTranslationSchema.Translation("red").IsInlineList, Is.False, "a row each: ranges have commas");
    }
}
