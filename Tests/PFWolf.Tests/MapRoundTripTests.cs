using PFWolf.Assets;
using PFWolf.Constants;
using PFWolf.Editor.Editing;
using PFWolf.Loaders;
using PFWolf.Loaders.Uwmf;

namespace PFWolf.Tests;

/// <summary>
/// Every level the repository ships, and the games' own levels when their data files are about,
/// saved the way the editor saves them and read back unchanged
/// </summary>
public class MapRoundTripTests
{
    /// <summary>The maps/NAME.wad files in the repository (mods, examples, the arenas)</summary>
    public static IEnumerable<TestCaseData> RepositoryWads()
    {
        var root = RepoRootFrom(AppContext.BaseDirectory);
        if (root == null)
            yield break;

        foreach (var wad in Directory.EnumerateFiles(root, "*.wad", SearchOption.AllDirectories)
                     .Where(path => !path.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}")
                                    && !path.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}")
                                    && !path.Contains($"{Path.DirectorySeparatorChar}.git{Path.DirectorySeparatorChar}"))
                     .Order())
            yield return new TestCaseData(wad).SetName($"RoundTrip_{Path.GetRelativePath(root, wad).Replace('\\', '/')}");
    }

    [TestCaseSource(nameof(RepositoryWads))]
    public void A_Repository_Level_Saves_And_Loads_Back_Unchanged(string wad)
    {
        // Arrange: a level saved as UWMF is turned into planes through its mod's mapdefs, as the
        // game and the editor do once all's loaded
        var original = EcWolfMapLoader.Load(File.ReadAllBytes(wad));
        var name = Path.GetFileNameWithoutExtension(wad);
        var mapdefs = original.NeedsTranslation ? MapDefsFor(wad) : null;
        var warnings = new List<string>();
        MapAsset InPlanes(MapAsset map) => map.NeedsTranslation ? UwmfTranslator.ToMapAsset(map.Uwmf!, mapdefs!, warnings.Add) : map;
        original = InPlanes(original);

        // Act
        var saved = SaveThroughEditor(name, original, mapdefs, warnings.Add);
        var reloaded = InPlanes(EcWolfMapLoader.Load(saved));

        // Assert
        Assert.That(reloaded.Format, Is.EqualTo(original.Format), "it keeps its format");
        AssertSameLevel(reloaded, original);
        Assert.That(reloaded.ExtraThings, Is.EqualTo(original.ExtraThings), "things the planes have no room for");
        Assert.That(SaveThroughEditor(name, reloaded, mapdefs, warnings.Add), Is.EqualTo(saved), "saving it again writes the same bytes");
        Assert.That(warnings, Is.Empty);
    }

    // The mapdefs a mod's level is read through: its game's, with the mod's own over them. The game
    // is the one its folder is for (maps/spear/NAME.wad), or Wolf3D
    private static MapObjectTranslationAsset MapDefsFor(string wad)
    {
        var folder = new DirectoryInfo(Path.GetDirectoryName(wad)!);
        var pack = "wolf3d";
        if (!folder.Name.Equals("maps", StringComparison.OrdinalIgnoreCase))
        {
            pack = folder.Name;
            folder = folder.Parent!;
        }
        var loader = new PfWolfPk3Loader([new DirectoryAssetSource(TestPaths.Pk3SourceFolder())], pack, pack,
            [new DirectoryAssetSource(folder.Parent!.FullName)]);
        return loader.Load<MapObjectTranslationAsset>($"{pack}/mapdefs");
    }

    [TestCase("GAMEMAPS.WL6", "MAPHEAD.WL6")]
    [TestCase("GAMEMAPS.SOD", "MAPHEAD.SOD")]
    [TestCase("MAPTEMP.BS6", "MAPHEAD.BS6")]
    [TestCase("MAPTEMP.VSI", "MAPHEAD.VSI")]
    [Category("GameData")]
    public void Every_Game_Level_Saves_And_Loads_Back_Unchanged(string gameMaps, string mapHead)
    {
        // Arrange
        var folder = DataFolderCandidates().FirstOrDefault(folder => File.Exists(Path.Combine(folder, gameMaps)) && File.Exists(Path.Combine(folder, mapHead)));
        if (folder == null)
            Assert.Ignore($"{gameMaps} isn't in {string.Join(" or ", DataFolderCandidates())}; set PFWOLF_GAMEDATA to a folder that has it");
        var loader = Wolf3dMapFileLoader.FromFiles(Path.Combine(folder!, mapHead), Path.Combine(folder!, gameMaps));
        var levels = loader.GetAssets(Enumerable.Range(1, 100).Select(n => $"MAP{n:00}").ToList());

        // Act / Assert
        Assert.That(levels, Is.Not.Empty);
        foreach (var (name, level) in levels)
        {
            var original = (MapAsset)level;
            var reloaded = EcWolfMapLoader.Load(SaveThroughEditor(name, original));
            AssertSameLevel(reloaded, original, name);
        }
    }

    [TestCase("GAMEMAPS.WL6", "MAPHEAD.WL6")]
    [TestCase("GAMEMAPS.WL1", "MAPHEAD.WL1")]
    [TestCase("GAMEMAPS.SOD", "MAPHEAD.SOD")]
    [TestCase("gamemaps.sdm", "maphead.sdm")]
    [TestCase("MAPTEMP.BS6", "MAPHEAD.BS6")]
    [TestCase("MAPTEMP.VSI", "MAPHEAD.VSI")]
    [Category("GameData")]
    public void No_Game_Level_Uses_The_High_Byte_Of_Plane_0(string gameMaps, string mapHead)
    {
        // Arrange: wall patches are kept there (MapConstants.PatchShift)
        var folder = DataFolderCandidates().FirstOrDefault(folder => File.Exists(Path.Combine(folder, gameMaps)) && File.Exists(Path.Combine(folder, mapHead)));
        if (folder == null)
            Assert.Ignore($"{gameMaps} isn't in {string.Join(" or ", DataFolderCandidates())}; set PFWOLF_GAMEDATA to a folder that has it");
        var loader = Wolf3dMapFileLoader.FromFiles(Path.Combine(folder!, mapHead), Path.Combine(folder!, gameMaps));

        // Act
        var levels = loader.GetAssets(Enumerable.Range(1, 200).Select(n => $"MAP{n:00}").ToList());

        // Assert
        Assert.That(levels, Is.Not.Empty);
        foreach (var (name, level) in levels)
            Assert.That(((MapAsset)level).MapData[0], Has.All.LessThan(0x100), name);
    }

    /// <summary>The bytes MapFiles.Save writes for the level</summary>
    private static byte[] SaveThroughEditor(string name, MapAsset map, MapObjectTranslationAsset? mapdefs = null, Action<string>? warn = null)
    {
        var folder = Path.Combine(Path.GetTempPath(), "pfwolf-roundtrip-" + Guid.NewGuid().ToString("N"));
        try
        {
            return File.ReadAllBytes(MapFiles.Save(new MapDocument(name, map), folder, mapdefs, warn));
        }
        finally
        {
            if (Directory.Exists(folder))
                Directory.Delete(folder, recursive: true);
        }
    }

    private static void AssertSameLevel(MapAsset actual, MapAsset expected, string what = "")
    {
        Assert.That(actual.Name, Is.EqualTo(expected.Name), $"{what} name");
        Assert.That(actual.Width, Is.EqualTo(expected.Width), $"{what} width");
        Assert.That(actual.Height, Is.EqualTo(expected.Height), $"{what} height");
        for (int plane = 0; plane < MapConstants.LevelPlanes; plane++)
            Assert.That(actual.MapData[plane], Is.EqualTo(expected.MapData[plane]), $"{what} plane {plane}");
    }

    private static string? RepoRootFrom(string start)
    {
        for (var dir = new DirectoryInfo(start); dir != null; dir = dir.Parent)
        {
            if (Directory.Exists(Path.Combine(dir.FullName, "pfwolf-pk3")))
                return dir.FullName;
        }
        return null;
    }

    private static IEnumerable<string> DataFolderCandidates()
    {
        var fromEnvironment = Environment.GetEnvironmentVariable("PFWOLF_GAMEDATA");
        if (!string.IsNullOrWhiteSpace(fromEnvironment))
            yield return fromEnvironment;

        var gameBin = Path.Combine(TestPaths.RepoRoot(), "PFWolf", "bin", "x64");
        foreach (var configuration in new[] { "Debug", "Release" })
            yield return Path.Combine(gameBin, configuration, "net10.0");
    }
}
