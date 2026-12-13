using PFWolf.Assets;
using PFWolf.Loaders;
using PFWolf.Managers;

namespace PFWolf.Tests;

/// <summary>spritedefs scales: how many of a sprite's pixels make one of the game's, stamped on the sprites</summary>
public class SpriteScaleTests
{
    private static SpriteAsset Sprite(short size = 64) => new()
    {
        Width = size,
        Height = size,
        RawData = new byte[size * size],
        OpacityMask = new byte[size * size],
    };

    private static SpriteDefinitionsAsset Definitions(string yaml)
        => SpriteDefinitionsAsset.From(YamlDataEntryLoader.Deserialize<SpriteDefinitionsAsset.Yaml>(yaml));

    private static AssetManager Assets(string yaml, string? packYaml = null, params (string, Asset)[] more)
    {
        var assets = new AssetManager();
        var list = new List<(string, Asset)>
        {
            ("GARDA1", Sprite(128)), ("GARDA2", Sprite(128)), ("GARDB1", Sprite(128)), ("CHANA0", Sprite(256)), ("LAMPA0", Sprite()),
            ("spritedefs", Definitions(yaml)),
        };
        if (packYaml != null)
            list.Add(("alpha/spritedefs", Definitions(packYaml)));
        list.AddRange(more);
        assets.UseAssets("alpha", list);
        return assets;
    }

    [Test]
    public void A_Sprite_Name_Scales_All_Its_Frames_And_A_Frame_Name_Wins()
    {
        // Act
        var assets = Assets("scales:\n  GARD: 2\n  GARDB1: 1.5\n  chana0: 4\n");

        // Assert: the frame's own entry over its sprite's, any case; one not listed stays 1
        Assert.That(assets.Find<SpriteAsset>("GARDA1")!.Scale, Is.EqualTo(2));
        Assert.That(assets.Find<SpriteAsset>("GARDA2")!.Scale, Is.EqualTo(2));
        Assert.That(assets.Find<SpriteAsset>("GARDB1")!.Scale, Is.EqualTo(1.5));
        Assert.That(assets.Find<SpriteAsset>("CHANA0")!.Scale, Is.EqualTo(4));
        Assert.That(assets.Find<SpriteAsset>("LAMPA0")!.Scale, Is.EqualTo(1));
        Assert.That(assets.SpriteScaleProblems, Is.Empty);
    }

    [Test]
    public void A_Sprite_Without_An_Offset_Stands_On_Its_Scaled_Bottom_Middle()
    {
        // Act
        var assets = Assets("scales:\n  GARD: 2\n  CHAN: 4\n");
        var withOffset = Sprite(128) with { HasOffset = true, Offset = new Point { X = 60, Y = 120 } };

        // Assert: 64, 128 for a 128 at 2; an offset is in the sprite's own pixels, as given
        Assert.That(assets.Find<SpriteAsset>("GARDA1")!.Origin, Is.EqualTo((64, 128)));
        Assert.That(assets.Find<SpriteAsset>("CHANA0")!.Origin, Is.EqualTo((128, 256)));
        Assert.That(assets.Find<SpriteAsset>("LAMPA0")!.Origin, Is.EqualTo((32, 64)));
        Assert.That((withOffset with { Scale = 2 }).Origin, Is.EqualTo((60, 120)));
    }

    [Test]
    public void The_Packs_Own_Scales_Win_Over_The_Shared_Ones()
    {
        // Act
        var assets = Assets("scales:\n  GARD: 2\n  CHAN: 2\n", "scales:\n  CHAN: 4\n");

        // Assert
        Assert.That(assets.Find<SpriteAsset>("GARDA1")!.Scale, Is.EqualTo(2));
        Assert.That(assets.Find<SpriteAsset>("CHANA0")!.Scale, Is.EqualTo(4));
    }

    [TestCase("0")]
    [TestCase("-2")]
    [TestCase("big")]
    [TestCase("")]
    public void A_Scale_That_Isnt_A_Number_Above_0_Is_Left_Out_With_A_Problem(string scale)
    {
        // Act
        var assets = Assets($"scales:\n  GARD: '{scale}'\n");

        // Assert
        Assert.That(assets.Find<SpriteAsset>("GARDA1")!.Scale, Is.EqualTo(1));
        Assert.That(assets.SpriteScaleProblems.Keys, Is.EquivalentTo(new[] { "GARD" }));
    }

    [Test]
    public void A_Scale_For_No_Sprite_Is_A_Problem()
    {
        // Act
        var assets = Assets("scales:\n  NOPE: 2\n  GARD: 2\n");

        // Assert
        Assert.That(assets.SpriteScaleProblems.Keys, Is.EquivalentTo(new[] { "NOPE" }));
        Assert.That(assets.SpriteScaleProblems["NOPE"], Does.Contain("no sprite"));
    }

    [Test]
    public void Mods_Spritedefs_Merge_Scale_By_Scale_And_Can_Remove_One()
    {
        // Arrange
        var basePk3 = new MemoryAssetSource("pfwolf.pk3", new()
        {
            ["gamepacks/gamepack-info.yaml"] = "alpha:\n  title: Alpha\n  game-palette: pal\n",
            ["spritedefs/alpha/spritedefs.yaml"] = "scales:\n  GARD: 2\n  CHAN: 4\n",
        });
        var mod = new MemoryAssetSource("mod", new()
        {
            ["spritedefs/mine.yaml"] = "scales:\n  GARD: !remove\n  CHAN: 2\n  LAMP: 3\n",
        });

        // Act
        var scales = new PfWolfPk3Loader([basePk3], "alpha", "alpha", [mod]).Load<SpriteDefinitionsAsset>("alpha/spritedefs").Scales;

        // Assert
        Assert.That(scales, Is.EquivalentTo(new Dictionary<string, string> { ["CHAN"] = "2", ["LAMP"] = "3" }));
    }

    [Test]
    public void A_Mods_Spritedefs_In_A_Subfolder_Is_Left_Out()
    {
        // Arrange
        var basePk3 = new MemoryAssetSource("pfwolf.pk3", new()
        {
            ["gamepacks/gamepack-info.yaml"] = "alpha:\n  title: Alpha\n  game-palette: pal\n",
        });
        var mod = new MemoryAssetSource("mod", new()
        {
            ["spritedefs/more/mine.yaml"] = "scales:\n  GARD: 2\n",
        });

        // Act
        var loader = new PfWolfPk3Loader([basePk3], "alpha", "alpha", [mod]);
        loader.GetAssets();

        // Assert
        Assert.That(loader.Warnings, Has.Some.Contains("spritedefs/"));
    }
}
