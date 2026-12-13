using PFWolf.Definitions;
using PFWolf.Editor.Definitions;
using PFWolf.Editor.ViewModels;
using YamlDotNet.RepresentationModel;

namespace PFWolf.Tests;

/// <summary>The definitions window's Intermission page: intermission.yaml's sections, as fields</summary>
public class IntermissionPageTests
{
    [Test]
    public void Every_Section_And_Field_The_Shipped_Files_Set_Is_On_The_Page()
    {
        // Arrange: pfwolf.pk3's packs' files and the example mods'
        var files = Directory.GetFiles(Path.Combine(TestPaths.Pk3SourceFolder(), "gamepacks"), "intermission.yaml", SearchOption.AllDirectories)
            .Concat(Directory.GetFiles(Path.Combine(TestPaths.RepoRoot(), "examples", "mods"), "intermission.yaml", SearchOption.AllDirectories))
            .ToList();
        var schema = DefinitionSchemas.Intermission;

        // Assert: each section, and each key of a section that's a record
        Assert.That(files, Is.Not.Empty);
        foreach (var file in files)
        {
            var stream = new YamlStream();
            using (var reader = new StreamReader(file))
                stream.Load(reader);
            foreach (var (key, value) in ((YamlMappingNode)stream.Documents[0].RootNode).Children)
            {
                var section = schema.Field(((YamlScalarNode)key).Value!);
                Assert.That(section, Is.Not.Null, $"{file}: {key}");
                if (section!.Type == FieldType.Record && value is YamlMappingNode fields)
                    foreach (var (field, _) in fields.Children)
                        Assert.That(section.Field(((YamlScalarNode)field).Value!), Is.Not.Null, $"{file}: {key}.{field}");
            }
        }
    }

    [Test]
    public void The_Sounds_And_The_Stars_Offer_Sounds_And_Pictures()
    {
        // Arrange
        var schema = DefinitionSchemas.Intermission;

        // Assert
        Assert.That(schema.Field("sounds")!.Field("tally")!.Hint, Is.EqualTo(FieldHint.Sound));
        Assert.That(schema.Field("sounds")!.Field("perfect")!.Hint, Is.EqualTo(FieldHint.Sound));
        Assert.That(schema.Field("sounds")!.Field("pause-ms")!.Hint, Is.Not.EqualTo(FieldHint.Sound));
        Assert.That(schema.Field("stars")!.Field("gold")!.Hint, Is.EqualTo(FieldHint.Picture));
        Assert.That(schema.Field("unlock-pics")!.Field("locked")!.Hint, Is.EqualTo(FieldHint.Picture));
        Assert.That(schema.Field("font")!.Hint, Is.EqualTo(FieldHint.Font));
        Assert.That(schema.Field("music")!.Description, Does.Contain("music"));
    }

    [Test]
    public void Intermission_Yaml_Is_A_Kind_Of_Definitions()
    {
        // Assert
        Assert.That(YamlFileTypes.KindOf("gamepacks/wolf3d/intermission.yaml", isMod: false), Is.EqualTo(DefinitionKind.Intermission));
        Assert.That(YamlFileTypes.KindOf("intermission.yaml", isMod: true), Is.EqualTo(DefinitionKind.Intermission));
        Assert.That(DefinitionKinds.IsSections(DefinitionKind.Intermission), Is.True);
        Assert.That(DefinitionKinds.IsModFile(DefinitionKind.Intermission, "intermission.yaml"), Is.True);
        Assert.That(DefinitionKinds.Check(DefinitionKind.Intermission, "bj:\n  x: 8\n  breath-tics: 20\n"), Is.Null);
        Assert.That(DefinitionKinds.Check(DefinitionKind.Intermission, "bj:\n  x: left\n"), Is.Not.Null);
    }

    [Test]
    public void A_Packs_Section_Replaces_Its_Base_Packs_Field_By_Field_And_A_Mods_Merges()
    {
        // Arrange: Spear on Wolf3D, then a mod
        var set = new DefinitionSet(DefinitionKind.Intermission, "spear",
        [
            new DefinitionFile(null, "gamepacks/wolf3d/intermission.yaml", "", "music: ENDLEVEL\nbj:\n  x: 0\n  y: 16\n  breath-tics: 35\n"),
            new DefinitionFile(null, "gamepacks/spear/intermission.yaml", "", "bj:\n  y: 8\n"),
            new DefinitionFile(@"C:\mods\mine", "intermission.yaml", "", "bj:\n  breath-tics: 20\nscoring:\n  time-bonus: 700\n"),
        ]);

        // Act / Assert
        Assert.That((YamlNodes.Get(set.Merged, ["music"]) as YamlScalarNode)?.Value, Is.EqualTo("ENDLEVEL"));
        Assert.That((YamlNodes.Get(set.Merged, ["bj", "x"]) as YamlScalarNode)?.Value, Is.EqualTo("0"));
        Assert.That((YamlNodes.Get(set.Merged, ["bj", "y"]) as YamlScalarNode)?.Value, Is.EqualTo("8"));
        Assert.That((YamlNodes.Get(set.Merged, ["bj", "breath-tics"]) as YamlScalarNode)?.Value, Is.EqualTo("20"));
        Assert.That((YamlNodes.Get(set.Merged, ["scoring", "time-bonus"]) as YamlScalarNode)?.Value, Is.EqualTo("700"));
    }

    [Test]
    public void Its_Sections_Are_Kept_Not_Added_Or_Deleted()
    {
        // Act
        var editor = new DefinitionsViewModel().Intermission;

        // Assert
        Assert.That(editor.Title, Is.EqualTo("Intermission"));
        Assert.That(editor.CanAddEntries, Is.False);
    }
}
