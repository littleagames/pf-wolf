using PFWolf.Definitions;
using PFWolf.Editor.Definitions;
using PFWolf.Editor.ViewModels;
using YamlDotNet.RepresentationModel;

namespace PFWolf.Tests;

/// <summary>The definitions window's Language strings page: language/en-us.yaml's $NAME strings, shared and the game pack's own</summary>
public class LanguagePageTests
{
    [Test]
    public void Every_Shipped_Language_File_Reads_And_Names_Its_Strings_With_A_Dollar()
    {
        // Arrange: pfwolf.pk3's and the example mods'
        var files = Directory.GetFiles(TestPaths.Pk3SourceFolder(), $"{LanguageSchema.Language}.yaml", SearchOption.AllDirectories)
            .Concat(Directory.GetFiles(Path.Combine(TestPaths.RepoRoot(), "examples", "mods"), $"{LanguageSchema.Language}.yaml", SearchOption.AllDirectories))
            .Where(file => file.Replace('\\', '/').Contains("/language/"))
            .ToList();

        // Assert: each a $NAME (anything else is never looked up)
        Assert.That(files, Is.Not.Empty);
        foreach (var file in files)
        {
            Assert.That(DefinitionKinds.Check(DefinitionKind.Language, File.ReadAllText(file)), Is.Null, file);
            var stream = new YamlStream();
            using (var reader = new StreamReader(file))
                stream.Load(reader);
            if (stream.Documents.Count == 0)
                continue;
            foreach (var (key, _) in ((YamlMappingNode)stream.Documents[0].RootNode).Children)
                Assert.That(LanguageSchema.IsKey(key.ToString()), Is.True, $"{file}: {key}");
        }
    }

    [TestCase("$MENU_QUIT", true)]
    [TestCase("$ENDSTR1", true)]
    [TestCase("$_x", true)]
    [TestCase("MENU_QUIT", false)]
    [TestCase("$MENU QUIT", false)]
    [TestCase("$1ST", false)]
    [TestCase("$", false)]
    [TestCase("$A-B", false)]
    public void A_Strings_Name_Is_A_Dollar_And_A_Word(string name, bool isKey)
    {
        // Assert
        Assert.That(LanguageSchema.IsKey(name), Is.EqualTo(isKey));
        Assert.That(LanguageSchema.CheckName(name), isKey ? Is.Null : Is.Not.Null);
    }

    [Test]
    public void The_Keys_Some_Text_Names_Are_Found_Whole()
    {
        // Assert: $ENDSTR10 isn't $ENDSTR1, and each is found once
        Assert.That(LanguageSchema.KeysIn("end-strings: [$ENDSTR1, $ENDSTR10]\ntext: \"$ENDSTR1\" costs $5"),
            Is.EqualTo(new[] { "$ENDSTR1", "$ENDSTR10" }));
    }

    [TestCase("language/en-us.yaml", false, true)]
    [TestCase("gamepacks/wolf3d/language/en-us.yaml", false, true)]
    [TestCase("language/en-us.yaml", true, true)]
    [TestCase("language/de.yaml", false, false)]
    [TestCase("gamepacks/wolf3d/language/de.yaml", false, false)]
    public void En_Us_Language_Files_Are_The_Kind(string path, bool isMod, bool isLanguage)
    {
        // Assert: the game reads en-us only
        Assert.That(YamlFileTypes.KindOf(path, isMod), isLanguage ? Is.EqualTo(DefinitionKind.Language) : Is.Null);
    }

    [Test]
    public void The_Packs_String_Wins_Over_The_Shared_One_And_A_Mods_Over_Both()
    {
        // Arrange: the mod's path in the system's own form (its group is the folder's name)
        var mod = Path.Combine(Path.GetTempPath(), "mods", "mine");
        var set = new DefinitionSet(DefinitionKind.Language, "wolf3d",
        [
            new DefinitionFile(null, "language/en-us.yaml", DefinitionFile.SharedLayer, "$A: shared a\n$B: shared b\n$C: shared c\n"),
            new DefinitionFile(null, "gamepacks/wolf3d/language/en-us.yaml", "", "$B: wolf3d b\n"),
            new DefinitionFile(mod, "language/en-us.yaml", "", "$C: mine c\n$D: mine d\n"),
        ]);

        // Act
        var entries = set.Entries(baseOnly: false).ToDictionary(entry => entry.Name);

        // Assert: what LanguageStrings.Load makes, and each listed under where it comes from
        Assert.That(set.Merged.Children.ToDictionary(pair => pair.Key.ToString(), pair => pair.Value.ToString()),
            Is.EqualTo(new Dictionary<string, string> { ["$A"] = "shared a", ["$B"] = "wolf3d b", ["$C"] = "mine c", ["$D"] = "mine d" }));
        Assert.That(entries["$A"].Group, Is.EqualTo("every game"));
        Assert.That(entries["$B"].Group, Is.EqualTo("wolf3d"));
        Assert.That(entries["$C"].Group, Is.EqualTo("mine"));
    }

    [Test]
    public void A_String_Over_Lines_Is_Saved_Into_The_Mods_Language_File_As_It_Reads()
    {
        // Arrange
        var set = new DefinitionSet(DefinitionKind.Language, "wolf3d",
            [new DefinitionFile(null, "gamepacks/wolf3d/language/en-us.yaml", "", "$ENDSTR2: \"Chickening out...\\nalready?\"\n")]);

        // Act
        var write = set.PlanWrite(["$ENDSTR2"], new YamlScalarNode("Leaving\nso soon?\n"), @"C:\mods\mine");
        var after = set.With(write.File.WithText(write.NewText));

        // Assert
        Assert.That(write.File.EntryPath, Is.EqualTo("language/en-us.yaml"));
        Assert.That(write.NewText, Does.Contain("$ENDSTR2: \"Leaving\\nso soon?\\n\""));
        Assert.That(((YamlScalarNode)after.ValueOf(["$ENDSTR2"], baseOnly: false)!).Value, Is.EqualTo("Leaving\nso soon?\n"));
    }

    [Test]
    public void A_Strings_Field_Takes_Lines_And_Keeps_Them_As_Typed()
    {
        // Arrange
        var schema = LanguageSchema.String("$ENDSTR2");
        var node = new FieldNode(schema, "$ENDSTR2", new YamlScalarNode("Chickening out...\nalready?"), null, null, new FieldContext(), isEntry: true);

        // Act: typed in a box on Windows, ending on a line break and a space
        node.Text = "Chickening out...\r\nalready? \r\n";
        var built = (YamlScalarNode)node.Build([])!;

        // Assert
        Assert.That(node.IsLines, Is.True);
        Assert.That(node.IsText, Is.False);
        Assert.That(built.Value, Is.EqualTo("Chickening out...\nalready? \n"));
    }

    [Test]
    public void The_Page_Is_Called_Language_Strings()
    {
        // Assert
        Assert.That(new DefinitionsViewModel().Language.Title, Is.EqualTo("Language strings"));
        Assert.That(DefinitionKinds.IsModFile(DefinitionKind.Language, "language/en-us.yaml"), Is.True);
        Assert.That(DefinitionKinds.IsModFile(DefinitionKind.Language, "language/de.yaml"), Is.False);
    }
}
