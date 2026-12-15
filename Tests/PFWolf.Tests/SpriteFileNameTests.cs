using PFWolf.Assets;
using PFWolf.Loaders;

namespace PFWolf.Tests;

/// <summary>Sprite files that give two views, the second mirrored (GARDA2A8.png)</summary>
public class SpriteFileNameTests
{
    private const string GamePackInfo = "alpha:\n  title: Alpha\n  game-palette: pal\n";

    [TestCase("GARDA2A8", "GARDA2", "GARDA8")]
    [TestCase("garda2a8", "garda2", "garda8")]
    [TestCase("GARDA8A2", "GARDA8", "GARDA2")]      // drawn from the other side
    [TestCase("GARDB2D8", "GARDB2", "GARDD8")]      // two frames of a walk
    [TestCase("FIREA0B0", "FIREA0", "FIREB0")]
    public void A_Name_With_Two_Views_Gives_Both(string name, string drawn, string mirrored)
    {
        Assert.That(SpriteFileName.TrySplit(name, out var first, out var second), Is.True);
        Assert.That((first, second), Is.EqualTo((drawn, mirrored)));
    }

    [TestCase("GARDA2")]
    [TestCase("GARDA2A9")]      // there's no view 9
    [TestCase("GARDA2A")]
    [TestCase("GARDA2A88")]
    [TestCase("GARDA2A2")]      // the same one twice
    [TestCase("GARD1234")]
    [TestCase("")]
    public void Any_Other_Name_Is_One_Sprites_Own(string name)
        => Assert.That(SpriteFileName.TrySplit(name, out _, out _), Is.False);

    // 4 wide, 2 high: colors 1-4 over 5-8, the first pixel see-through
    private static SpriteAsset Small(Point? offset = null) => new()
    {
        Width = 4, Height = 2, RawData = [1, 2, 3, 4, 5, 6, 7, 8], OpacityMask = [0, 1, 1, 1, 1, 1, 1, 1],
        HasOffset = offset != null, Offset = offset ?? Point.Zero,
    };

    [Test]
    public void A_Mirrored_Sprite_Turns_About_The_Point_It_Stands_On()
    {
        // Act
        var mirrored = Small(new Point { X = 1, Y = 2 }).Mirror();

        // Assert: one pixel was left of its spot and three right; now three left and one right
        Assert.That(mirrored.RawData, Is.EqualTo(new byte[] { 4, 3, 2, 1, 8, 7, 6, 5 }));
        Assert.That(mirrored.OpacityMask, Is.EqualTo(new byte[] { 1, 1, 1, 0, 1, 1, 1, 1 }));
        Assert.That(mirrored.Origin, Is.EqualTo((3, 2)));
    }

    [TestCase(64, 1.0, 32)]
    [TestCase(128, 2.0, 64)]
    [TestCase(40, 1.0, 8)]      // it stood on its column 32 of 40
    [TestCase(80, 2.0, 16)]
    public void Without_An_Offset_It_Stands_As_Far_From_Its_Other_Edge(int width, double scale, int x)
    {
        // Arrange
        var sprite = new SpriteAsset { Width = (short)width, Height = 1, RawData = new byte[width], OpacityMask = new byte[width] };

        // Assert: its scale is only known after it's loaded
        Assert.That((sprite.Mirror() with { Scale = scale }).Origin.X, Is.EqualTo(x));
    }

    private static MemoryAssetSource Base(params string[] sprites)
    {
        var files = new Dictionary<string, string> { ["gamepacks/gamepack-info.yaml"] = GamePackInfo };
        foreach (var sprite in sprites)
            files[sprite] = "png";
        return new MemoryAssetSource("pfwolf.pk3", files);
    }

    // The file each sprite comes from
    private static string? From(PfWolfPk3Loader loader, string sprite)
        => loader.GetAssetOrigins().GetValueOrDefault($"spriteasset:{sprite}")?.Last().Path;

    [Test]
    public void One_File_Loads_As_Both_Views()
    {
        // Act
        var loader = new PfWolfPk3Loader([Base("sprites/guards/GARDA2A8.png", "sprites/GARDA1.png")], "alpha", "alpha");

        // Assert
        Assert.That(From(loader, "garda2"), Is.EqualTo("sprites/guards/GARDA2A8.png"));
        Assert.That(From(loader, "garda8"), Is.EqualTo("sprites/guards/GARDA2A8.png"));
        Assert.That(From(loader, "garda2a8"), Is.Null);
    }

    [TestCase("sprites/GARDA2A8.png", "sprites/GARDA8.png")]
    [TestCase("sprites/GARDA8.png", "sprites/GARDA2A8.png")]
    public void A_Views_Own_File_Wins_Over_One_For_Two_Beside_It(string first, string second)
    {
        // Act
        var loader = new PfWolfPk3Loader([Base(first, second)], "alpha", "alpha");

        // Assert
        Assert.That(From(loader, "garda2"), Is.EqualTo("sprites/GARDA2A8.png"));
        Assert.That(From(loader, "garda8"), Is.EqualTo("sprites/GARDA8.png"));
    }

    [Test]
    public void A_Later_Mods_File_For_Two_Replaces_Each_Views_Own()
    {
        // Arrange: the game's own two, and a mod with one for both; in its pack folder, over its root
        var mod = new MemoryAssetSource("mod.pk3", new()
        {
            ["sprites/GARDA2.png"] = "png",
            ["sprites/alpha/GARDA2A8.png"] = "png",
        });

        // Act
        var loader = new PfWolfPk3Loader([Base("sprites/GARDA2.png", "sprites/GARDA8.png")], "alpha", "alpha", [mod]);

        // Assert
        Assert.That(From(loader, "garda2"), Is.EqualTo("sprites/alpha/GARDA2A8.png"));
        Assert.That(From(loader, "garda8"), Is.EqualTo("sprites/alpha/GARDA2A8.png"));
    }
}