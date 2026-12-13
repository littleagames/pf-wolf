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

    [Test, Category("GameData")]
    public void The_HiRes_Demos_Sharp_Sprites_Stand_In_The_3D_View_As_Their_64_Ones_Do()
    {
        // Arrange
        var content = Load(Path.Combine(TestPaths.RepoRoot(), "examples", "mods", "hires-demo"));
        var document = new MapDocument("map01", content.FindMap("map01")!);

        // Act
        var mesh = LevelMesh.Build(new MapTiles(content, document.Map, () => document.Properties));
        Billboard Thing(string name) => mesh.Billboards.Single(billboard => billboard.Texture.Name == name);
        Surface Panel(string name) => mesh.Surfaces.Single(surface => surface.Texture.Name == name);

        // Assert: the scales loaded, and each sharp one the size and height of its 64 one
        Assert.That(content.Assets.SpriteScaleProblems, Is.Empty);
        Assert.That((content.Find<SpriteAsset>("HRVBA0")!.Scale, content.Find<SpriteAsset>("HRCBA0")!.Scale, content.Find<SpriteAsset>("HRBBA0")!.Scale),
            Is.EqualTo((4.0, 2.0, 2.0)));
        foreach (var (small, sharp) in new[] { ("HiResVase64", "HiResVase256"), ("HiResChalice64", "HiResChalice128") })
        {
            var (a, b) = (Thing(small), Thing(sharp));
            Assert.That((b.Width, b.Height, b.Shift, b.Base.Y), Is.EqualTo((a.Width, a.Height, a.Shift, a.Base.Y)), $"{small} and {sharp}");
        }
        var (bannerA, bannerB) = (Panel("HiResBanner64"), Panel("HiResBanner128"));
        Assert.That(bannerB.Points.Select(point => point.Y), Is.EqualTo(bannerA.Points.Select(point => point.Y)));
        Assert.That(bannerA.Points.Max(point => point.Y) - bannerA.Points.Min(point => point.Y), Is.EqualTo(1f));
    }

    [Test, Category("GameData")]
    public void The_Definitions_Windows_Sprite_Scales_Tab_Lists_The_HiRes_Demos()
    {
        // Arrange
        var mod = Path.Combine(TestPaths.RepoRoot(), "examples", "mods", "hires-demo");
        var definitions = new PFWolf.Editor.ViewModels.DefinitionsViewModel();
        definitions.Load(Load(mod), [mod]);

        // Act
        definitions.SpriteScales.Activate();
        var items = definitions.SpriteScales.Items;
        var vase = items.Single(item => item.Name == "HRVB");
        definitions.SpriteScales.SelectedItem = vase;

        // Assert: each scale on its own, from the mod's file, with the frames it scales
        Assert.That(items.Select(item => item.Name), Is.EquivalentTo(new[] { "HRVB", "HRCB", "HRBB" }));
        Assert.That(vase.Detail, Is.EqualTo("×4, 1 frame"));
        Assert.That(vase.Description, Does.Contain("HRVBA0"));
        Assert.That(definitions.SpriteScales.Subheading, Does.Contain("hires-demo"));
        Assert.That(definitions.SpriteScales.Rows.Single().Text, Is.EqualTo("4"));
        Assert.That(definitions.SpriteScales.CountText, Is.EqualTo("3 scales"));

        // New…'s check of a name: a sprite's 4 letters or a frame, without a scale yet
        var merged = DefinitionSet.Load(Load(mod), DefinitionKind.SpriteScales).Merged;
        Assert.That(definitions.SpriteScales.SpriteScaleNameProblem("GARD", merged), Is.Null);
        Assert.That(definitions.SpriteScales.SpriteScaleNameProblem("HRVAA0", merged), Is.Null);
        Assert.That(definitions.SpriteScales.SpriteScaleNameProblem("hrvb", merged), Does.Contain("has a scale already"));
        Assert.That(definitions.SpriteScales.SpriteScaleNameProblem("ZZZZ", merged), Does.Contain("No sprite's frames start ZZZZ"));
        Assert.That(definitions.SpriteScales.SpriteScaleNameProblem("GARDZ9", merged), Does.Contain("No sprite frame is named GARDZ9"));
    }

    [Test, Category("GameData")]
    public void A_Scale_Saved_From_The_Tab_Is_The_Games_When_It_Loads_Again()
    {
        // Arrange: the demo copied, so it can be saved to
        var mod = Path.Combine(Path.GetTempPath(), "pfwolf-hires-scale-" + Guid.NewGuid().ToString("N"));
        foreach (var file in Directory.GetFiles(Path.Combine(TestPaths.RepoRoot(), "examples", "mods", "hires-demo"), "*", SearchOption.AllDirectories))
        {
            var target = Path.Combine(mod, Path.GetRelativePath(Path.Combine(TestPaths.RepoRoot(), "examples", "mods", "hires-demo"), file));
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.Copy(file, target);
        }
        try
        {
            var set = DefinitionSet.Load(Load(mod), DefinitionKind.SpriteScales);

            // Act: the chalice's scale changed and a new one for the 64 vase's frame
            DefinitionSaver.Save(set.PlanWrite(["scales", "HRCB"], new YamlDotNet.RepresentationModel.YamlScalarNode("1.5"), mod));
            set = DefinitionSet.Load(Load(mod), DefinitionKind.SpriteScales);
            DefinitionSaver.Save(set.PlanWrite(["scales", "HRVAA0"], new YamlDotNet.RepresentationModel.YamlScalarNode("0.5"), mod));
            var reloaded = Load(mod);

            // Assert: in the mod's own file, and the game's scales
            Assert.That(Directory.GetFiles(Path.Combine(mod, "spritedefs")).Select(Path.GetFileName), Is.EqualTo(new[] { "hires-demo.yaml" }));
            Assert.That(reloaded.Find<SpriteAsset>("HRCBA0")!.Scale, Is.EqualTo(1.5));
            Assert.That(reloaded.Find<SpriteAsset>("HRVAA0")!.Scale, Is.EqualTo(0.5));
            Assert.That(reloaded.Find<SpriteAsset>("HRVBA0")!.Scale, Is.EqualTo(4.0));
            Assert.That(reloaded.Assets.SpriteScaleProblems, Is.Empty);
        }
        finally
        {
            Directory.Delete(mod, recursive: true);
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

    private static GameContent Load(params string[] mods)
    {
        var gameBin = Path.Combine(TestPaths.RepoRoot(), "PFWolf", "bin", "x64");
        var folder = new[] { Environment.GetEnvironmentVariable("PFWOLF_GAMEDATA"), Path.Combine(gameBin, "Debug", "net10.0"), Path.Combine(gameBin, "Release", "net10.0") }
            .FirstOrDefault(folder => !string.IsNullOrWhiteSpace(folder) && File.Exists(Path.Combine(folder, "pfwolf.pk3")));
        if (folder == null)
            Assert.Ignore("No built game folder with pfwolf.pk3; build PFWolf for x64 or set PFWOLF_GAMEDATA");

        var workingFolder = Directory.GetCurrentDirectory();
        try
        {
            return GameContent.Load(folder!, "wolf3d", mods);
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
