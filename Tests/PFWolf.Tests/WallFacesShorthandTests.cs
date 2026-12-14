using PFWolf.Assets;
using PFWolf.Loaders;

namespace PFWolf.Tests;

/// <summary>
/// mapdefs walls written short (`'1': [GSTONEA1, GSTONEA2]`): read as the four faces, and a mod's
/// file laid over one as over the four written out
/// </summary>
public class WallFacesShorthandTests
{
    private static MapTextureTranslation Wall(string yaml, int id)
        => YamlDataEntryLoader.Deserialize<MapObjectTranslationAsset>(yaml).Walls[id];

    private static (string, string, string, string) Faces(MapTextureTranslation wall) => (wall.North, wall.South, wall.East, wall.West);

    [Test]
    public void Two_Textures_Are_North_And_South_Then_East_And_West()
        => Assert.That(Faces(Wall("walls:\n  '1': [GSTONEA1, GSTONEA2]\n", 1)), Is.EqualTo(("GSTONEA1", "GSTONEA1", "GSTONEA2", "GSTONEA2")));

    [Test]
    public void One_Texture_Is_On_All_Four()
        => Assert.That(Faces(Wall("walls:\n  '3': GSTONEA1\n", 3)), Is.EqualTo(("GSTONEA1", "GSTONEA1", "GSTONEA1", "GSTONEA1")));

    [Test]
    public void Four_Textures_Go_Round_From_North()
        => Assert.That(Faces(Wall("walls:\n  '4': [N, E, S, W]\n", 4)), Is.EqualTo(("N", "S", "E", "W")));

    [Test]
    public void Three_Textures_Dont_Read()
        => Assert.That(() => Wall("walls:\n  '5': [A, B, C]\n", 5), Throws.InstanceOf<YamlDotNet.Core.YamlException>());

    [Test]
    public void A_Door_Written_Short_Has_Its_Faces_Too()
        => Assert.That(Faces(YamlDataEntryLoader.Deserialize<MapObjectTranslationAsset>("doors:\n  '90': [DOOR1, JAMB1]\n").Doors[90]),
            Is.EqualTo(("DOOR1", "DOOR1", "JAMB1", "JAMB1")));

    [Test]
    public void A_Mod_Laid_Over_A_Short_Wall_Keeps_Its_Other_Faces()
    {
        // Arrange: the game's walls written short; a mod adding a switch to one and changing one face of another
        var basePk3 = new MemoryAssetSource("pfwolf.pk3", new()
        {
            ["gamepacks/gamepack-info.yaml"] = "alpha:\n  title: Alpha\n  game-palette: pal\n",
            ["mapdefs/alpha/walls.yaml"] = "walls:\n  '7': [BSTCELB1, BSTCELB2]\n  '8': [BSTONEA1, BSTONEA2]\n",
        });
        var mod = new MemoryAssetSource("mod", new()
        {
            ["mapdefs/walls.yaml"] = "walls:\n  '7':\n    switch:\n      to: 8\n  '8':\n    East: MINE\n",
        });

        // Act
        var loader = new PfWolfPk3Loader([basePk3], "alpha", "alpha", [mod]);
        var walls = loader.Load<MapObjectTranslationAsset>("alpha/mapdefs").Walls;

        // Assert
        Assert.That(Faces(walls[7]), Is.EqualTo(("BSTCELB1", "BSTCELB1", "BSTCELB2", "BSTCELB2")));
        Assert.That(walls[7].Switch?.To, Is.EqualTo(8));
        Assert.That(Faces(walls[8]), Is.EqualTo(("BSTONEA1", "BSTONEA1", "MINE", "BSTONEA2")));
        Assert.That(loader.Warnings, Is.Empty);
    }

    [Test]
    public void A_Mods_Short_Wall_Replaces_The_Games_Faces()
    {
        // Arrange
        var basePk3 = new MemoryAssetSource("pfwolf.pk3", new()
        {
            ["gamepacks/gamepack-info.yaml"] = "alpha:\n  title: Alpha\n  game-palette: pal\n",
            ["mapdefs/alpha/walls.yaml"] = "walls:\n  '7':\n    North: A1\n    South: A1\n    East: A2\n    West: A2\n    hint: lever\n",
        });
        var mod = new MemoryAssetSource("mod", new() { ["mapdefs/walls.yaml"] = "walls:\n  '7': [B1, B2]\n" });

        // Act
        var wall = new PfWolfPk3Loader([basePk3], "alpha", "alpha", [mod]).Load<MapObjectTranslationAsset>("alpha/mapdefs").Walls[7];

        // Assert: the faces, key by key; what else the wall had stays
        Assert.That(Faces(wall), Is.EqualTo(("B1", "B1", "B2", "B2")));
        Assert.That(wall.Hint, Is.EqualTo("lever"));
    }
}
