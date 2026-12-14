using PFWolf.Assets;
using PFWolf.Loaders;

namespace PFWolf.Tests;

/// <summary>
/// A mod's YAML keys the game doesn't read are warned of as it loads (the loader itself skips
/// them without a word): the first few of a file on the signon screen's warnings, every one in the log
/// </summary>
public class ModKeyWarningsTests
{
    private static PfWolfPk3Loader Load(Dictionary<string, string> modFiles)
    {
        var basePk3 = new MemoryAssetSource("pfwolf.pk3", new()
        {
            ["gamepacks/gamepack-info.yaml"] = "alpha:\n  title: Alpha\n  game-palette: pal\n",
            ["gamepacks/alpha/game-info.yaml"] = "extra-life-score: 40000\n",
        });
        return new PfWolfPk3Loader([basePk3], "alpha", "alpha", [new MemoryAssetSource("mod", modFiles)]);
    }

    [Test]
    public void A_Misspelt_Key_Is_Warned_Of_With_Its_File_And_Line()
    {
        // Act
        var loader = Load(new() { ["game-info.yaml"] = "extra-life-score: 20000\ndeathcam: true\n" });

        // Assert: the file still loads, as before
        Assert.That(loader.Warnings, Has.One.EqualTo("mod: game-info.yaml:2: deathcam isn't read (GameInfoAsset has no deathcam)"));
        Assert.That(loader.Load<GameInfoAsset>("alpha/game-info").ExtraLifeScore, Is.EqualTo(20000));
    }

    [Test]
    public void Actor_Properties_And_Flags_Are_Checked_But_Not_Script_Actions()
    {
        // Act: an action a mod's script could define isn't one the loader can know of
        var loader = Load(new()
        {
            ["actordefs/things.yaml"] = """
                Thing:
                  flags: [SOLID, SOILD]
                  properties:
                    health: 10
                    helth: 10
                  states:
                    Spawn:
                      - frame: TNT1 A 5
                        action: A_SomeScriptAction
                """,
        });

        // Assert
        Assert.That(loader.Warnings, Has.Exactly(2).Items);
        Assert.That(loader.Warnings, Has.Some.Contains("SOILD isn't checked"));
        Assert.That(loader.Warnings, Has.Some.Contains("helth isn't read"));
    }

    [Test]
    public void Past_Three_A_Files_Keys_Are_Summed_Up()
    {
        // Act
        var loader = Load(new() { ["game-info.yaml"] = "a: 1\nb: 1\nc: 1\nd: 1\ne: 1\n" });

        // Assert
        Assert.That(loader.Warnings, Has.Count.EqualTo(4));
        Assert.That(loader.Warnings[3], Is.EqualTo("mod: game-info.yaml: 2 more keys the game doesn't read (listed in the log)"));
    }

    [Test]
    public void A_Key_Tagged_Remove_Isnt_Looked_Into()
    {
        // Act
        var loader = Load(new() { ["game-info.yaml"] = "extra-life-score: !remove\n" });

        // Assert
        Assert.That(loader.Warnings, Is.Empty);
    }
}
