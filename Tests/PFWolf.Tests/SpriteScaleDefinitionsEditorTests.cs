using PFWolf.Editor.Definitions;
using PFWolf.Editor.ViewModels;
using YamlDotNet.RepresentationModel;

namespace PFWolf.Tests;

/// <summary>
/// The definitions editor's Sprite scales tab: spritedefs' scales merged as the game merges them,
/// each listed on its own, and saved into a mod scale by scale
/// </summary>
public class SpriteScaleDefinitionsEditorTests
{
    private const string Mod = @"C:\mods\mymod";

    private static DefinitionSet Scales(params DefinitionFile[] mods)
        => new(DefinitionKind.SpriteScales, "wolf3d",
        [
            new DefinitionFile(null, "spritedefs/spritedefs.yaml", DefinitionFile.SharedLayer, "scales:\n  GARD: 2\n  SSWV: 2\n"),
            new DefinitionFile(null, "spritedefs/wolf3d/spritedefs.yaml", "", "scales:\n  GARD: 4\n  GARDA1: 1.5\n"),
            .. mods,
        ]);

    private static string? Scalar(YamlNode? node, params string[] path) => (YamlNodes.Get(node, path) as YamlScalarNode)?.Value;

    [Test]
    public void The_Packs_Scales_Go_Over_The_Shared_Ones_Scale_By_Scale()
    {
        // Act
        var set = Scales();

        // Assert
        Assert.That(Scalar(set.Merged, "scales", "GARD"), Is.EqualTo("4"));
        Assert.That(Scalar(set.Merged, "scales", "SSWV"), Is.EqualTo("2"));
        Assert.That(set.Entries(baseOnly: false).Select(entry => string.Join("/", entry.Path)),
            Is.EquivalentTo(new[] { "scales/GARD", "scales/SSWV", "scales/GARDA1" }));
        Assert.That(set.Entries(baseOnly: false).Single(entry => entry.Name == "SSWV").Group, Is.Not.Empty);
    }

    [Test]
    public void A_Mods_Scale_Changes_One_And_Leaves_The_Rest()
    {
        // Act
        var set = Scales(new DefinitionFile(Mod, "spritedefs/mine.yaml", "", "scales:\n  GARD: 3\n  MUTA: 2\n"));

        // Assert
        Assert.That(Scalar(set.Merged, "scales", "GARD"), Is.EqualTo("3"));
        Assert.That(Scalar(set.Merged, "scales", "GARDA1"), Is.EqualTo("1.5"));
        Assert.That(Scalar(set.Merged, "scales", "MUTA"), Is.EqualTo("2"));
        Assert.That(set.FilesDefining(["scales", "GARD"]).Last().ModPath, Is.EqualTo(Mod));
    }

    [Test]
    public void Changing_A_Scale_In_A_Mod_Writes_Only_That_Scale()
    {
        // Arrange
        var set = Scales();

        // Act
        var write = set.PlanWrite(["scales", "GARD"], new YamlScalarNode("3"), Mod);

        // Assert: a new spritedefs file with just the one scale
        Assert.That(write.File.EntryPath, Is.EqualTo("spritedefs/spritedefs.yaml"));
        Assert.That(write.File.IsNew, Is.True);
        var saved = YamlText.ParseRoot(write.NewText);
        Assert.That(Scalar(saved, "scales", "GARD"), Is.EqualTo("3"));
        Assert.That(((YamlMappingNode)YamlNodes.Get(saved, ["scales"])!).Children, Has.Count.EqualTo(1));
    }

    [Test]
    public void A_New_Scale_Goes_In_The_Mods_File_That_Has_Scales()
    {
        // Arrange
        var set = Scales(new DefinitionFile(Mod, "spritedefs/mine.yaml", "", "scales:\n  MUTA: 2\n"));

        // Act
        var write = set.PlanWrite(["scales", "OFFI"], new YamlScalarNode("2"), Mod);

        // Assert
        Assert.That(write.File.EntryPath, Is.EqualTo("spritedefs/mine.yaml"));
        var saved = YamlText.ParseRoot(write.NewText);
        Assert.That(Scalar(saved, "scales", "MUTA"), Is.EqualTo("2"));
        Assert.That(Scalar(saved, "scales", "OFFI"), Is.EqualTo("2"));
    }

    [Test]
    public void Taking_Out_The_Packs_Scale_In_A_Mod_Writes_Remove()
    {
        // Arrange
        var set = Scales();

        // Act
        var write = set.PlanWrite(["scales", "GARDA1"], null, Mod);

        // Assert
        Assert.That(write.NewText, Does.Contain("GARDA1: !remove"));
        Assert.That(YamlNodes.Get(set.With(write.File.WithText(write.NewText)).Merged, ["scales", "GARDA1"]), Is.Null);
    }

    [TestCase("0")]
    [TestCase("-2")]
    [TestCase("big")]
    public void A_Scale_That_Is_Not_A_Number_Above_0_Is_Not_Saved(string scale)
    {
        // Arrange
        var set = Scales();

        // Act / Assert
        var e = Assert.Throws<InvalidDataException>(() => set.PlanWrite(["scales", "GARD"], new YamlScalarNode(scale), Mod));
        Assert.That(e!.Message, Does.Contain("isn't a number above 0"));
    }

    [Test]
    public void A_Mods_File_With_A_Bad_Scale_Is_Still_Read_As_The_Game_Reads_It()
    {
        // Act: the game leaves the one scale out with a warning, not the file
        var set = Scales(new DefinitionFile(Mod, "spritedefs/mine.yaml", "", "scales:\n  MUTA: 2\n  OFFI: big\n"));

        // Assert
        Assert.That(set.Files.Last().Error, Is.Null);
        Assert.That(Scalar(set.Merged, "scales", "MUTA"), Is.EqualTo("2"));
        Assert.That(Scalar(set.Merged, "scales", "OFFI"), Is.EqualTo("big"));
    }

    [TestCase("2")]
    [TestCase("1.5")]
    [TestCase("0.25")]
    public void A_Scales_Field_Builds_Back_Unchanged(string scale)
    {
        // Arrange
        var value = new YamlScalarNode(scale);
        var node = new FieldNode(DefinitionSchemas.SpriteScale("GARD"), "GARD", value, null, null, new FieldContext(), isEntry: true);
        node.EnsureChildren();

        // Act
        var errors = new List<string>();
        var built = node.Build(errors);

        // Assert
        Assert.That(errors, Is.Empty);
        Assert.That(YamlNodes.Equal(built, value), Is.True);
        Assert.That(node.Label, Is.EqualTo("GARD"));
    }

    [Test]
    public void A_Mods_Spritedefs_File_Is_Read_As_Sprite_Scales()
    {
        // Act / Assert
        Assert.That(YamlFileTypes.KindOf("spritedefs/mine.yaml", isMod: true), Is.EqualTo(DefinitionKind.SpriteScales));
        Assert.That(DefinitionKinds.IsModFile(DefinitionKind.SpriteScales, "spritedefs/mine.yaml"), Is.True);
        Assert.That(DefinitionKinds.IsModFile(DefinitionKind.SpriteScales, "spritedefs/wolf3d/mine.yaml"), Is.False);
        Assert.That(DefinitionKinds.Title(DefinitionKind.SpriteScales), Is.EqualTo("Sprite scales"));
        // The YAML editor's check is stricter than the game's: a bad scale is a mistake there
        Assert.That(YamlFileTypes.Check("spritedefs/mine.yaml", isMod: true, "scales:\n  GARD: big\n"), Does.Contain("isn't a number above 0"));
        Assert.That(DefinitionKinds.Check(DefinitionKind.SpriteScales, "scales:\n  GARD: big\n"), Is.Null);
    }
}
