using PFWolf.Assets;
using PFWolf.Editor.Data;
using PFWolf.Editor.Definitions;
using PFWolf.Editor.Editing;
using PFWolf.Editor.Rendering;

namespace PFWolf.Tests;

/// <summary>
/// The editor and spritedefs' scales: a sharper sprite shows in the 3D view the size the game
/// draws it, and spritedefs files are read and checked as the game reads them.
/// docs/dev/hires-textures-plan.md, Sprites.
/// </summary>
public class EditorHiResSpriteTests
{
    [Test]
    public void A_Sprites_Pixels_In_Stories_Are_Over_Its_Scale()
    {
        // Arrange
        var sprite = new SpriteAsset { Width = 128, Height = 128 };

        // Assert: 128 pixels at scale 2 are a story, as 64 are at 1
        Assert.That(LevelMesh.Stories(sprite with { Scale = 2 }, 128), Is.EqualTo(1f));
        Assert.That(LevelMesh.Stories(sprite, 64), Is.EqualTo(1f));
        Assert.That(LevelMesh.Stories(sprite with { Scale = 4 }, -32), Is.EqualTo(-0.125f));
    }

    [Test]
    public void Spritedefs_Files_Are_Read_As_Sprite_Scales()
    {
        Assert.That(YamlFileTypes.Describe("spritedefs/mine.yaml", isMod: true), Is.EqualTo("sprite scales"));
        Assert.That(YamlFileTypes.LoadedPath("spritedefs/mine.yaml", isMod: true, "wolf3d"), Is.EqualTo("spritedefs/wolf3d/mine.yaml"));
        Assert.That(YamlFileTypes.ModPathFor("spritedefs/wolf3d/sharp.yaml", out _), Is.EqualTo("spritedefs/sharp.yaml"));
        Assert.That(YamlFileTypes.Check("spritedefs/mine.yaml", isMod: true, "scales:\n  GARD: 2\n  CHANA0: 1.5\n  LAMP: !remove\n"), Is.Null);
        Assert.That(YamlFileTypes.Check("spritedefs/mine.yaml", isMod: true, "scales:\n  GARD: 0\n"), Does.Contain("GARD"));
        Assert.That(YamlFileTypes.Check("spritedefs/mine.yaml", isMod: true, "scales:\n  GARD: big\n"), Does.Contain("GARD"));
    }

    [Test, Category("GameData")]
    public void E1M1s_Guards_At_Twice_The_Pixels_And_Scale_2_Stand_As_The_Stock_Ones_Do()
    {
        // Arrange: E1M1 as it is, and with every guard frame blown up 2x at scale 2
        var stock = Load();
        var sharp = Load();
        var blownUp = new List<(string, Asset)>();
        foreach (var letter in "ABCDEFGHIJKLMNOPQRSTUVWXYZ")
            for (int view = 0; view <= 8; view++)
                if (sharp.Assets.Exists<SpriteAsset>($"GARD{letter}{view}"))
                    blownUp.Add(($"GARD{letter}{view}", BlownUp(sharp.Find<SpriteAsset>($"GARD{letter}{view}")!, 2)));
        Assume.That(blownUp, Is.Not.Empty);
        var definitions = new SpriteDefinitionsAsset();
        definitions.Scales["GARD"] = "2";
        blownUp.Add(("spritedefs", definitions));
        sharp.Assets.UseAssets("wolf3d", blownUp);

        // Act
        var before = Guards(stock);
        var after = Guards(sharp);

        // Assert: where each stands and how big, views and all
        Assume.That(before, Is.Not.Empty);
        Assert.That(sharp.Find<SpriteAsset>("GARDA1")!.Scale, Is.EqualTo(2));
        Assert.That(after, Has.Count.EqualTo(before.Count));
        for (int i = 0; i < before.Count; i++)
        {
            foreach (var (a, b) in new[] { before[i] }.Concat(before[i].Views ?? []).Zip(new[] { after[i] }.Concat(after[i].Views ?? [])))
            {
                Assert.That(b.Base.X, Is.EqualTo(a.Base.X).Within(1e-5));
                Assert.That(b.Base.Y, Is.EqualTo(a.Base.Y).Within(1e-5));
                Assert.That(b.Base.Z, Is.EqualTo(a.Base.Z).Within(1e-5));
                Assert.That((b.Shift, b.Width, b.Height), Is.EqualTo((a.Shift, a.Width, a.Height)));
            }
        }
    }

    private static List<Billboard> Guards(GameContent content)
    {
        var document = new MapDocument("map01", content.FindMap("map01")!);
        return LevelMesh.Build(new MapTiles(content, document.Map, () => document.Properties)).Billboards
            .Where(billboard => billboard.Views != null && billboard.Facing != null).ToList();
    }

    // Each pixel made n x n, its offset n times as far
    private static SpriteAsset BlownUp(SpriteAsset sprite, int n)
    {
        int w = sprite.Width * n, h = sprite.Height * n;
        var raw = new byte[w * h];
        var mask = new byte[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                raw[y * w + x] = sprite.RawData[y / n * sprite.Width + x / n];
                mask[y * w + x] = sprite.OpacityMask[y / n * sprite.Width + x / n];
            }
        return sprite with
        {
            Width = (short)w, Height = (short)h, RawData = raw, OpacityMask = mask,
            Offset = new Point { X = sprite.Offset.X * n, Y = sprite.Offset.Y * n },
        };
    }

    private static GameContent Load()
    {
        var gameBin = Path.Combine(TestPaths.RepoRoot(), "PFWolf", "bin", "x64");
        var folder = new[] { Environment.GetEnvironmentVariable("PFWOLF_GAMEDATA"), Path.Combine(gameBin, "Debug", "net10.0"), Path.Combine(gameBin, "Release", "net10.0") }
            .FirstOrDefault(folder => !string.IsNullOrWhiteSpace(folder) && File.Exists(Path.Combine(folder, "pfwolf.pk3")));
        if (folder == null)
            Assert.Ignore("No built game folder with pfwolf.pk3; build PFWolf for x64 or set PFWOLF_GAMEDATA");

        var workingFolder = Directory.GetCurrentDirectory();
        try
        {
            return GameContent.Load(folder!, "wolf3d", []);
        }
        catch (PFWolf.Exceptions.DataFilesException)
        {
            Assert.Ignore($"Wolf3D's data files aren't in {folder}");
            throw;
        }
        finally
        {
            Directory.SetCurrentDirectory(workingFolder);
        }
    }
}
