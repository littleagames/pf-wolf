using PFWolf.Assets;
using PFWolf.Editor.Definitions;
using PFWolf.Loaders;
using YamlDotNet.RepresentationModel;

namespace PFWolf.Tests;

/// <summary>
/// mapdefs things and player-starts given for a range of ids (`108-111: { class: Guard, angles:
/// [0, 90, 180, 270] }`): read as the ids one by one, merged with a mod's one by one, and edited
/// in the definitions window as the game reads them
/// </summary>
public class ThingRangesTests
{
    private const string Mod = @"C:\mods\mymod";

    private const string Guards = "things:\n  108-111: { class: Guard, angles: [0, 90, 180, 270], patrol: 0 }\n";

    private static MapObjectTranslationAsset Read(string yaml) => YamlDataEntryLoader.Deserialize<MapObjectTranslationAsset>(yaml);

    [Test]
    public void A_List_Gives_Each_Id_Its_Value_And_The_Rest_Are_Every_Ones()
    {
        // Act
        var things = Read(Guards).Things;

        // Assert
        Assert.That(things.Keys, Is.EquivalentTo(new[] { 108, 109, 110, 111 }));
        Assert.That(things.Values.Select(thing => thing.Angles), Is.EqualTo(new[] { 0, 90, 180, 270 }));
        Assert.That(things.Values.Select(thing => thing.Class).Distinct(), Is.EqualTo(new[] { "Guard" }));
    }

    [Test]
    public void Player_Starts_Take_Ranges_Too()
        => Assert.That(Read("player-starts:\n  410-413: { angles: [90, 0, 270, 180], deathmatch: true }\n").PlayerStarts[412],
            Is.EqualTo(new MapPlayerStartTranslation { Angles = 270, Deathmatch = true }));

    [TestCase("things:\n  108-111: { class: Guard, angles: [0, 90] }\n", "lists 2 values")]
    [TestCase("things:\n  111-108: { class: Guard }\n", "ends before it starts")]
    public void A_Range_Written_Wrong_Doesnt_Read(string yaml, string message)
        => Assert.That(() => Read(yaml), Throws.InstanceOf<FormatException>().With.Message.Contains(message));

    [Test]
    public void An_Id_Given_On_Its_Own_Too_Is_Laid_Over_The_Ranges()
    {
        // Act
        var things = Read(Guards + "  110: { patrol: 1 }\n").Things;

        // Assert
        Assert.That(things[110], Is.EqualTo(new MapActorTranslation { Class = "Guard", Angles = 180, Patrol = 1 }));
        Assert.That(things[109].Patrol, Is.Zero);
    }

    private static PfWolfPk3Loader Load(string baseThings, string modThings)
    {
        var basePk3 = new MemoryAssetSource("pfwolf.pk3", new()
        {
            ["gamepacks/gamepack-info.yaml"] = "alpha:\n  title: Alpha\n  game-palette: pal\n",
            ["mapdefs/alpha/enemies.yaml"] = baseThings,
        });
        return new PfWolfPk3Loader([basePk3], "alpha", "alpha", [new MemoryAssetSource("mod", new() { ["mapdefs/mine.yaml"] = modThings })]);
    }

    [Test]
    public void A_Mod_Changes_One_Id_Of_The_Games_Range()
    {
        // Act
        var loader = Load(Guards, "things:\n  110:\n    class: Officer\n");
        var things = loader.Load<MapObjectTranslationAsset>("alpha/mapdefs").Things;

        // Assert: the rest of 110 is the range's, and the other ids are as they were
        Assert.That(things[110], Is.EqualTo(new MapActorTranslation { Class = "Officer", Angles = 180 }));
        Assert.That(things[111].Class, Is.EqualTo("Guard"));
        Assert.That(loader.Warnings, Is.Empty);
    }

    [Test]
    public void A_Mods_Range_Is_Laid_Over_The_Games_Ids_One_By_One()
    {
        // Act: the game's written one by one, the mod's a range
        var loader = Load("things:\n  108: { class: Guard, angles: 0, min-skill: 2 }\n  109: { class: Guard, angles: 90, min-skill: 2 }\n",
            "things:\n  108-109: { class: Officer }\n");
        var things = loader.Load<MapObjectTranslationAsset>("alpha/mapdefs").Things;

        // Assert
        Assert.That(things[109], Is.EqualTo(new MapActorTranslation { Class = "Officer", Angles = 90, MinSkill = 2 }));
    }

    [Test]
    public void A_Range_Tagged_Remove_Takes_Out_Each_Id()
    {
        // Act
        var things = Load(Guards + "  124: { class: DeadGuard }\n", "things:\n  108-111: !remove\n")
            .Load<MapObjectTranslationAsset>("alpha/mapdefs").Things;

        // Assert
        Assert.That(things.Keys, Is.EqualTo(new[] { 124 }));
    }

    private static DefinitionSet MapDefs(string modText)
        => new(DefinitionKind.MapDefs, "wolf3d",
        [
            new DefinitionFile(null, "mapdefs/wolf3d/enemies.yaml", "", "things:\n  108: { class: Guard, angles: 0 }\n  109: { class: Guard, angles: 90 }\n"),
            new DefinitionFile(Mod, "mapdefs/things.yaml", "", modText),
        ]);

    [Test]
    public void The_Editor_Has_A_Mods_Range_As_Its_Ids()
    {
        // Act
        var set = MapDefs("things:\n  108-109: { class: Officer, angles: [45, 135] }\n");

        // Assert
        Assert.That((YamlNodes.Get(set.Merged, ["things", "109", "angles"]) as YamlScalarNode)?.Value, Is.EqualTo("135"));
        Assert.That(set.ModChanges(["things", "109"], Mod), Is.True);
        Assert.That(set.FilesDefining(["things", "109"]).Last().ModPath, Is.EqualTo(Mod));
    }

    [Test]
    public void Editing_An_Id_Of_A_Mods_Range_Saves_What_Differs_From_The_Range()
    {
        // Arrange: 109 put back to the game's angle and given a skill
        var set = MapDefs("things:\n  108-109: { class: Officer, angles: [45, 135] }\n");
        var edited = (YamlMappingNode)YamlNodes.Clone(set.ValueOf(["things", "109"], baseOnly: false)!);
        YamlNodes.Set(edited, ["angles"], new YamlScalarNode("90"));
        YamlNodes.Set(edited, ["min-skill"], new YamlScalarNode("2"));

        // Act
        var write = set.PlanWrite(["things", "109"], edited, Mod);
        var saved = set.With(write.File.WithText(write.NewText));

        // Assert: the range stays; what the game reads is the edit
        Assert.That(write.NewText, Does.Contain("108-109:"));
        Assert.That(YamlNodes.Equal(YamlNodes.Get(saved.Merged, ["things", "109"]), edited), Is.True, write.NewText);
        Assert.That((YamlNodes.Get(saved.Merged, ["things", "108", "angles"]) as YamlScalarNode)?.Value, Is.EqualTo("45"));
    }

    [Test]
    public void Taking_Out_An_Id_Of_A_Mods_Range_Is_Refused()
    {
        // Arrange
        var set = MapDefs("things:\n  108-109: { class: Officer }\n");

        // Act / Assert
        Assert.That(() => set.PlanTakeOut(["things", "109"], Mod), Throws.InstanceOf<InvalidDataException>().With.Message.Contains("range"));
    }
}
