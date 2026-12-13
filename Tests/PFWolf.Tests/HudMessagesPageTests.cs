using PFWolf.Assets;
using PFWolf.Definitions;
using PFWolf.Editor.Definitions;
using PFWolf.Editor.ViewModels;
using YamlDotNet.RepresentationModel;

namespace PFWolf.Tests;

/// <summary>The definitions window's HUD messages page: hud-messages.yaml's styles, by name, as fields</summary>
public class HudMessagesPageTests
{
    [Test]
    public void Every_Key_And_Anchor_The_Shipped_Styles_Use_Is_On_The_Page()
    {
        // Arrange: pfwolf.pk3's packs' styles and the example mods'
        var files = Directory.GetFiles(Path.Combine(TestPaths.Pk3SourceFolder(), "gamepacks"), "hud-messages.yaml", SearchOption.AllDirectories)
            .Concat(Directory.GetFiles(Path.Combine(TestPaths.RepoRoot(), "examples", "mods"), "hud-messages.yaml", SearchOption.AllDirectories))
            .ToList();
        var schema = DefinitionSchemas.MessageStyle;

        // Assert
        Assert.That(files, Is.Not.Empty);
        foreach (var file in files)
        {
            var stream = new YamlStream();
            using (var reader = new StreamReader(file))
                stream.Load(reader);
            foreach (var (name, style) in ((YamlMappingNode)stream.Documents[0].RootNode).Children)
            {
                foreach (var (key, value) in ((YamlMappingNode)style).Children)
                {
                    var field = schema.Field(((YamlScalarNode)key).Value!);
                    Assert.That(field, Is.Not.Null, $"{file}: {name}.{key}");
                    if (field!.Key == "anchor")
                        Assert.That(HudMessageSchema.Anchors, Does.Contain(((YamlScalarNode)value).Value), $"{file}: {name}");
                }
            }
        }
    }

    [Test]
    public void A_Parent_And_Game_Infos_Styles_Offer_The_Styles_There_Are()
    {
        // Arrange
        var hudMessages = FieldSchema.For(typeof(HudMessagesInfo));

        // Assert
        Assert.That(DefinitionSchemas.MessageStyle.Field("parent")!.Hint, Is.EqualTo(FieldHint.MessageStyle));
        Assert.That(DefinitionSchemas.MessageStyle.Field("font")!.Hint, Is.EqualTo(FieldHint.Font));
        Assert.That(DefinitionSchemas.MessageStyle.Field("color")!.Hint, Is.EqualTo(FieldHint.Color));
        Assert.That(DefinitionSchemas.MessageStyle.Field("anchor")!.Choices, Does.Contain("Status").And.Contain("TopLeft"));
        Assert.That(hudMessages.Field("pickup-style")!.Hint, Is.EqualTo(FieldHint.MessageStyle), "not a picture, for the pic in it");
        Assert.That(hudMessages.Field("obituary-style")!.Hint, Is.EqualTo(FieldHint.MessageStyle));
    }

    [Test]
    public void Hud_Messages_Yaml_Is_A_Kind_Of_Definitions()
    {
        // Assert
        Assert.That(YamlFileTypes.KindOf("gamepacks/blake/hud-messages.yaml", isMod: false), Is.EqualTo(DefinitionKind.HudMessages));
        Assert.That(YamlFileTypes.KindOf("hud-messages.yaml", isMod: true), Is.EqualTo(DefinitionKind.HudMessages));
        Assert.That(DefinitionKinds.IsModFile(DefinitionKind.HudMessages, "hud-messages.yaml"), Is.True);
        Assert.That(DefinitionKinds.Check(DefinitionKind.HudMessages, "Mine:\n  parent: Center\n  duration: 70\n"), Is.Null);
        Assert.That(DefinitionKinds.Check(DefinitionKind.HudMessages, "Mine:\n  duration: long\n"), Is.Not.Null);
    }

    [Test]
    public void A_Mods_Style_Merges_Into_The_Packs_Field_By_Field()
    {
        // Arrange
        var set = new DefinitionSet(DefinitionKind.HudMessages, "wolf3d",
        [
            new DefinitionFile(null, "gamepacks/wolf3d/hud-messages.yaml", "", "Default:\n  anchor: TopLeft\n  duration: 210\nCenter:\n  anchor: Center\n"),
            new DefinitionFile(@"C:\mods\mine", "hud-messages.yaml", "", "Default:\n  duration: 350\nMine:\n  parent: Center\n"),
        ]);

        // Act / Assert
        Assert.That((YamlNodes.Get(set.Merged, ["Default", "anchor"]) as YamlScalarNode)?.Value, Is.EqualTo("TopLeft"));
        Assert.That((YamlNodes.Get(set.Merged, ["Default", "duration"]) as YamlScalarNode)?.Value, Is.EqualTo("350"));
        Assert.That(set.Entries(baseOnly: false).Select(entry => entry.Name), Is.EquivalentTo(new[] { "Default", "Center", "Mine" }));
    }

    [Test]
    public void New_Makes_A_Style_Without_A_List_Of_Choices()
    {
        // Act
        var editor = new DefinitionsViewModel().HudMessages;

        // Assert
        Assert.That(editor.CanAddWithoutChoice, Is.True);
        Assert.That(editor.Title, Is.EqualTo("HUD messages"));
    }
}
