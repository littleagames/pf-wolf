using PFWolf.Definitions;
using PFWolf.Editor.Definitions;
using PFWolf.Editor.ViewModels;
using YamlDotNet.RepresentationModel;

namespace PFWolf.Tests;

/// <summary>
/// The definitions window's Status bar page: statusbar.yaml as a kind of definitions, its parts
/// listed by name, and each part showing the fields the game reads for it (StatusBarSchema)
/// </summary>
public class StatusBarPageTests
{
    // Every statusbar.yaml in the repo: pfwolf.pk3's packs' and the example mods'
    private static IEnumerable<string> StatusBarFiles()
    {
        var root = TestPaths.RepoRoot();
        return Directory.GetFiles(Path.Combine(TestPaths.Pk3SourceFolder(), "gamepacks"), "statusbar.yaml", SearchOption.AllDirectories)
            .Concat(Directory.GetFiles(Path.Combine(root, "examples", "mods"), "statusbar.yaml", SearchOption.AllDirectories));
    }

    // Each part a file sets, and the keys it sets for it
    private static IEnumerable<(string File, string Part, IReadOnlyList<string> Keys)> PartsOf(string file)
    {
        var stream = new YamlStream();
        using (var reader = new StreamReader(file))
            stream.Load(reader);
        if (stream.Documents.Count == 0 || stream.Documents[0].RootNode is not YamlMappingNode root)
            yield break;
        foreach (var (key, value) in root.Children)
        {
            var keys = (value as YamlMappingNode)?.Children.Keys.OfType<YamlScalarNode>().Select(k => k.Value!).ToList() ?? [];
            yield return (Path.GetRelativePath(TestPaths.RepoRoot(), file), ((YamlScalarNode)key).Value!, keys);
        }
    }

    [Test]
    public void Every_Part_The_Shipped_Status_Bars_Have_Is_One_The_Game_Draws()
    {
        // Arrange
        var parts = StatusBarFiles().SelectMany(PartsOf).ToList();

        // Assert
        Assert.That(parts, Is.Not.Empty);
        foreach (var (file, part, _) in parts)
            Assert.That(StatusBarSchema.PartOf(part), Is.Not.Null, $"{file}: {part}");
    }

    [Test]
    public void Every_Key_The_Shipped_Status_Bars_Set_Is_Shown_For_Its_Part()
    {
        // Arrange
        var parts = StatusBarFiles().SelectMany(PartsOf).ToList();

        // Assert: a key the page hid would be one the game reads, hidden away
        foreach (var (file, part, keys) in parts)
        {
            foreach (var key in keys)
                Assert.That(StatusBarSchema.AppliesTo(key, part), Is.True, $"{file}: {part}.{key}");
        }
    }

    [Test]
    public void Every_Key_A_Part_Is_Said_To_Read_Is_A_Field_And_Every_Field_Is_Read_By_A_Part()
    {
        // Arrange
        var fields = DefinitionSchemas.StatusBarPart.Fields.Select(field => field.Key).ToList();

        // Assert
        foreach (var part in StatusBarSchema.Parts)
        {
            var name = part.Name.EndsWith('-') ? part.Name + "x" : part.Name;
            Assert.That(fields.Any(key => StatusBarSchema.AppliesTo(key, name)), Is.True, $"{part.Name} reads nothing");
        }
        foreach (var key in fields)
            Assert.That(StatusBarSchema.Parts.Any(part => StatusBarSchema.AppliesTo(key, part.Name.EndsWith('-') ? part.Name + "x" : part.Name)),
                Is.True, $"no part reads {key}");
    }

    [TestCase("face", "faces", true)]
    [TestCase("face", "heart-good", false)]
    [TestCase("health", "digits", true)]
    [TestCase("health", "faces", false)]
    [TestCase("background", "pic", true)]
    [TestCase("background", "x", false)]
    [TestCase("icon-heart", "pic", true)]
    [TestCase("icon-heart", "digits", false)]
    [TestCase("count-medkits", "item", true)]
    [TestCase("count-medkits", "digits", true)]
    [TestCase("not-a-part", "faces", true)]
    public void A_Part_Shows_The_Fields_The_Game_Reads_For_It(string part, string key, bool applies)
    {
        // Act / Assert
        Assert.That(StatusBarSchema.AppliesTo(key, part), Is.EqualTo(applies));
    }

    [TestCase("background", "pic", true)]
    [TestCase("background", "height", true)]
    [TestCase("background", "pin-edges", true)]
    [TestCase("background", "overlay", false)]
    [TestCase("background", "side-color", false)]
    [TestCase("health", "digits", true)]
    [TestCase("top", "side-color", true)]
    public void A_Full_Screen_Part_Shows_The_Fields_The_Game_Reads_For_It_There(string part, string key, bool applies)
    {
        // Act / Assert: the full-screen background is always drawn over the view, with no sides filled
        Assert.That(StatusBarSchema.AppliesTo(key, part, fullScreen: true), Is.EqualTo(applies));
    }

    [Test]
    public void The_Full_Screen_Bar_Has_Every_Part_But_The_Border()
    {
        // Assert: the view border is the status bar's own
        Assert.That(StatusBarSchema.FullScreenParts.Select(part => part.Name), Does.Not.Contain("border").And.Contain("background").And.Contain("health"));
        Assert.That(StatusBarSchema.FullScreenParts.Count, Is.EqualTo(StatusBarSchema.Parts.Count - 1));
        Assert.That(StatusBarSchema.PartOf("border", fullScreen: true), Is.Null);
        Assert.That(StatusBarSchema.PartOf("border", fullScreen: false), Is.Not.Null);
        Assert.That(StatusBarSchema.PartOf("background", fullScreen: true)!.Description, Does.Contain("over the bottom of the view"));
        Assert.That(new DefinitionsViewModel().FullScreenBar.NewChoices.Select(choice => choice.Key), Does.Not.Contain("border").And.Contain("health"));
    }

    [Test]
    public void Names_Of_Pictures_Fonts_Colors_And_Sounds_Are_Offered()
    {
        // Arrange
        var schema = DefinitionSchemas.StatusBarPart;

        // Assert
        Assert.That(schema.Field("pic")!.Hint, Is.EqualTo(FieldHint.Picture));
        Assert.That(schema.Field("grin")!.Hint, Is.EqualTo(FieldHint.Picture));
        Assert.That(schema.Field("heart-good")!.Hint, Is.EqualTo(FieldHint.Picture));
        Assert.That(schema.Field("key-pics")!.Item!.Hint, Is.EqualTo(FieldHint.Picture));
        Assert.That(schema.Field("font")!.Hint, Is.EqualTo(FieldHint.Font));
        Assert.That(schema.Field("box-color")!.Hint, Is.EqualTo(FieldHint.Color));
        Assert.That(schema.Field("beat-sound")!.Hint, Is.EqualTo(FieldHint.Sound));
        Assert.That(schema.Field("pin")!.Choices, Is.EquivalentTo(new[] { "left", "right", "center" }));
        Assert.That(schema.Field("digits")!.Default, Is.EqualTo("1"));
    }

    [Test]
    public void Statusbar_Yaml_And_The_Full_Screen_One_Are_Kinds_Of_Definitions()
    {
        // Assert
        Assert.That(YamlFileTypes.KindOf("gamepacks/wolf3d/statusbar.yaml", isMod: false), Is.EqualTo(DefinitionKind.StatusBar));
        Assert.That(YamlFileTypes.KindOf("statusbar.yaml", isMod: true), Is.EqualTo(DefinitionKind.StatusBar));
        Assert.That(YamlFileTypes.KindOf("gamepacks/wolf3d/statusbar-fullscreen.yaml", isMod: false), Is.EqualTo(DefinitionKind.FullScreenBar));
        Assert.That(YamlFileTypes.KindOf("statusbar-fullscreen.yaml", isMod: true), Is.EqualTo(DefinitionKind.FullScreenBar));
        Assert.That(DefinitionKinds.IsModFile(DefinitionKind.FullScreenBar, "statusbar-fullscreen.yaml"), Is.True);
        Assert.That(DefinitionKinds.Title(DefinitionKind.FullScreenBar), Is.EqualTo("Full-screen bar"));
        Assert.That(DefinitionKinds.IsModFile(DefinitionKind.StatusBar, "statusbar.yaml"), Is.True);
        Assert.That(DefinitionKinds.IsModFile(DefinitionKind.StatusBar, "statusbar-fullscreen.yaml"), Is.False);
        Assert.That(DefinitionKinds.Title(DefinitionKind.StatusBar), Is.EqualTo("Status bar"));
    }

    [Test]
    public void A_Status_Bar_That_Does_Not_Read_Says_Why()
    {
        // Act / Assert
        Assert.That(DefinitionKinds.Check(DefinitionKind.StatusBar, "face:\n  x: 17\n  faces: [{ health: 85, pics: [FACE1APIC] }]\n"), Is.Null);
        Assert.That(DefinitionKinds.Check(DefinitionKind.StatusBar, "face:\n  x: seventeen\n"), Is.Not.Null);
    }

    [Test]
    public void New_Offers_Each_Part()
    {
        // Act
        var editor = new DefinitionsViewModel().StatusBar;

        // Assert
        Assert.That(editor.CanAddEntries, Is.True);
        Assert.That(editor.HasNewChoices, Is.True);
        Assert.That(editor.NewChoices.Select(choice => choice.Key), Does.Contain("face").And.Contain(StatusBarSchema.IconPrefix));
        Assert.That(editor.NewChoices.All(choice => !string.IsNullOrEmpty(choice.Description)), Is.True);
    }
}
