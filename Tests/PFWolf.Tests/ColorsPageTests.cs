using PFWolf.Definitions;
using PFWolf.Editor.Definitions;
using PFWolf.Editor.ViewModels;
using YamlDotNet.RepresentationModel;

namespace PFWolf.Tests;

/// <summary>The definitions window's Colors page: colors.yaml's named colors, one field each</summary>
public class ColorsPageTests
{
    private static List<string> ShippedFiles() =>
        Directory.GetFiles(Path.Combine(TestPaths.Pk3SourceFolder(), "gamepacks"), "colors.yaml", SearchOption.AllDirectories)
            .Concat(Directory.GetFiles(Path.Combine(TestPaths.RepoRoot(), "examples", "mods"), "colors.yaml", SearchOption.AllDirectories))
            .ToList();

    [Test]
    public void Every_Shipped_Color_Reads()
    {
        // Assert: what the editor checks is what the game reads
        foreach (var file in ShippedFiles())
            Assert.That(DefinitionKinds.Check(DefinitionKind.Colors, File.ReadAllText(file)), Is.Null, file);
    }

    [Test]
    public void Every_Color_The_Engine_Draws_In_Is_In_Wolf3Ds_And_Blakes_Colors()
    {
        // Arrange: what the base games ship
        static HashSet<string> Names(string pack)
        {
            var stream = new YamlStream();
            using (var reader = new StreamReader(Path.Combine(TestPaths.Pk3SourceFolder(), "gamepacks", pack, "colors.yaml")))
                stream.Load(reader);
            return ((YamlMappingNode)stream.Documents[0].RootNode).Children.Keys.Select(key => ((YamlScalarNode)key).Value!)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
        }
        var wolf3d = Names("wolf3d");
        var blake = Names("blake");

        // Assert: each name the page describes is one a game has (MENUBACK is Blake Stone's alone)
        foreach (var name in ColorsSchema.EngineUses.Keys)
            Assert.That(wolf3d.Contains(name) || blake.Contains(name), Is.True, name);
        Assert.That(ColorsSchema.UseOf("player-green"), Does.Contain("player-colors"));
        Assert.That(ColorsSchema.UseOf("BORDCOLOR"), Is.Not.Null);
        Assert.That(ColorsSchema.UseOf("Navy"), Is.Null, "a name the engine doesn't draw in itself");
    }

    [TestCase("#890000", true)]
    [TestCase("#89000080", true)]
    [TestCase("890000", true)]
    [TestCase("#89000", false)]
    [TestCase("#GG0000", false)]
    [TestCase("red", false)]
    [TestCase("", false)]
    public void A_Color_Is_Hex_As_The_Game_Reads_It(string value, bool reads)
    {
        // Assert
        Assert.That(ColorsSchema.Check("Mine", value) == null, Is.EqualTo(reads));
        Assert.That(DefinitionKinds.Check(DefinitionKind.Colors, $"Mine: \"{value}\"\n") == null, Is.EqualTo(reads));
    }

    [Test]
    public void Colors_Yaml_Is_A_Kind_Of_Definitions()
    {
        // Assert
        Assert.That(YamlFileTypes.KindOf("gamepacks/wolf3d/colors.yaml", isMod: false), Is.EqualTo(DefinitionKind.Colors));
        Assert.That(YamlFileTypes.KindOf("colors.yaml", isMod: true), Is.EqualTo(DefinitionKind.Colors));
        Assert.That(DefinitionKinds.IsModFile(DefinitionKind.Colors, "colors.yaml"), Is.True);
        Assert.That(YamlFileTypes.Check("colors.yaml", isMod: true, "Mine: \"#12\"\n"), Is.Not.Null, "YAML files says so too");
    }

    [Test]
    public void A_Packs_Colors_Lay_Over_Its_Base_Packs_And_A_Mods_Over_Those()
    {
        // Arrange: Planet Strike on Aliens of Gold, then a mod
        var set = new DefinitionSet(DefinitionKind.Colors, "planetstrike",
        [
            new DefinitionFile(null, "gamepacks/blake/colors.yaml", "", "MENUBACK: \"#1C1C1C\"\nTEXTCOLOR: \"#00A400\"\n"),
            new DefinitionFile(null, "gamepacks/planetstrike/colors.yaml", "", "MENUBACK: \"#0C0C0C\"\n"),
            new DefinitionFile(@"C:\mods\mine", "colors.yaml", "", "TEXTCOLOR: \"#FFFFFF\"\nMine: \"#123456\"\n"),
        ]);

        // Act / Assert
        Assert.That((YamlNodes.Get(set.Merged, ["MENUBACK"]) as YamlScalarNode)?.Value, Is.EqualTo("#0C0C0C"));
        Assert.That((YamlNodes.Get(set.Merged, ["TEXTCOLOR"]) as YamlScalarNode)?.Value, Is.EqualTo("#FFFFFF"));
        Assert.That(set.Entries(baseOnly: false).Select(entry => entry.Name), Is.EquivalentTo(new[] { "MENUBACK", "TEXTCOLOR", "Mine" }));
    }

    [Test]
    public void A_Color_That_Would_Stop_The_Game_Loading_Is_Not_Saved()
    {
        // Arrange
        var set = new DefinitionSet(DefinitionKind.Colors, "wolf3d",
            [new DefinitionFile(null, "gamepacks/wolf3d/colors.yaml", "", "TEXTCOLOR: \"#8D8D8D\"\n")]);

        // Act / Assert
        Assert.That(() => set.PlanWrite(["TEXTCOLOR"], new YamlScalarNode("grey"), @"C:\mods\mine"), Throws.InstanceOf<InvalidDataException>());
        Assert.That(() => set.PlanWrite(["TEXTCOLOR"], new YamlScalarNode("#C2C2C2"), @"C:\mods\mine"), Throws.Nothing);
    }

    [Test]
    public void Color_Fields_Offer_The_Named_Colors_And_The_Page_Adds_Them()
    {
        // Arrange
        var editor = new DefinitionsViewModel().Colors;

        // Assert: New… asks for a name; no game loaded, so no names to offer
        Assert.That(editor.Title, Is.EqualTo("Colors"));
        Assert.That(editor.CanAddEntries, Is.True);
        Assert.That(new DefinitionSuggestions(null).For(FieldHint.Color), Is.Empty);
        Assert.That(ColorsSchema.Color("TEXTCOLOR").Type, Is.EqualTo(FieldType.Text));
    }
}
