using System.Text;
using PFWolf.Constants;
using PFWolf.Editor.Editing;
using PFWolf.Loaders;

namespace PFWolf.Tests;

public class MapImportTests
{
    // A WDC .map file: "WDC3.1", map count, plane count, name length, then each map's name,
    // width, height and planes; tile i of plane p of map m is m * 10000 + p * 1000 + i % 97
    private static byte[] WdcFile(int maps, int planes, int size = MapConstants.ClassicMapSize, string name = "Imported")
    {
        using var ms = new MemoryStream();
        using var bw = new BinaryWriter(ms);
        bw.Write(Encoding.ASCII.GetBytes("WDC3.1"));
        bw.Write(maps);
        bw.Write((ushort)planes);
        bw.Write((ushort)16);
        for (int m = 0; m < maps; m++)
        {
            var nameBytes = new byte[16];
            Encoding.ASCII.GetBytes($"{name}{m + 1}", nameBytes);
            bw.Write(nameBytes);
            bw.Write((ushort)size);
            bw.Write((ushort)size);
            for (int p = 0; p < planes; p++)
                for (int i = 0; i < size * size; i++)
                    bw.Write((ushort)(m * 10000 + p * 1000 + i % 97));
        }
        bw.Flush();
        return ms.ToArray();
    }

    [Test]
    public void Read_Takes_Every_Map_And_Plane_Of_A_Wdc_File()
    {
        // Act
        var maps = WdcMapFile.ReadFile(WdcFile(maps: 2, planes: 3));

        // Assert
        Assert.That(maps, Has.Count.EqualTo(2));
        Assert.That(maps.Select(map => map.Name), Is.EqualTo(new[] { "Imported1", "Imported2" }));
        Assert.That(maps[1].Planes, Has.Length.EqualTo(3));
        Assert.That(maps[1].Planes[2][5], Is.EqualTo(12005));
    }

    [Test]
    public void ReadFile_Reads_An_EcWolf_Wad_Too()
    {
        // Arrange
        var wad = EcWolfMapLoader.Save(EditorMaps.Blank("Wad level"), "MAP01");

        // Act
        var maps = WdcMapFile.ReadFile(wad);

        // Assert
        Assert.That(maps.Single().Name, Is.EqualTo("Wad level"));
        Assert.That(maps.Single().Planes[0][0], Is.EqualTo(100));
    }

    // A UWMF level: a stone room with a wall the mapdefs don't have (tile 1), a guard on his
    // tile's middle and one off it
    private static readonly string Textmap = UwmfTranslatorTests.Level(["#####", "#..x#", "#...#", "#####"],
        """
        thing { x = 1.5; y = 1.5; type = "Guard"; angle = 90; skill1 = true; skill2 = true; skill3 = true; skill4 = true; }
        thing { x = 2.25; y = 2.5; type = "Guard"; angle = 0; skill1 = true; skill2 = true; skill3 = true; skill4 = true; }
        """,
        new() { ['x'] = "{1, 0, -1}" },
        tiles: UwmfTranslatorTests.Stone + """ tile { texturenorth = "MYWALL"; texturesouth = "MYWALL"; textureeast = "MYWALL"; texturewest = "MYWALL"; }""");

    private static readonly PlaneImport[] WallsAndThings = [new(0, 0), new(1, 1)];

    private static ImportFile ReadAs(string extension, byte[] data)
    {
        var path = Path.Combine(Path.GetTempPath(), $"pfwolf-import-{Guid.NewGuid():N}{extension}");
        File.WriteAllBytes(path, data);
        try
        {
            return MapImport.ReadFile(path, UwmfTranslatorTests.Defs());
        }
        finally
        {
            File.Delete(path);
        }
    }

    private static PFWolf.Loaders.Uwmf.UwmfMap Uwmf => PFWolf.Loaders.Uwmf.UwmfReader.Read(Textmap);

    [Test]
    public void ReadFile_Takes_A_Uwmf_Wad_And_A_Uwmf_Text_File()
    {
        var text = Encoding.UTF8.GetBytes(Textmap);
        var wad = WadFile.Write([new("PH02", []), new("TEXTMAP", text), new("ENDMAP", [])]);

        foreach (var file in new[] { ReadAs(".wad", wad), ReadAs(".uwmf", text) })
        {
            Assert.That(file.Uwmf, Is.Not.Null);
            Assert.That((file.Maps.Single().Name, file.Maps[0].Width, file.Maps[0].Height), Is.EqualTo(("Test", 5, 4)));
            Assert.That(file.Maps[0].Planes[0][0], Is.EqualTo(1));
            Assert.That(file.Maps[0].Planes[1][6], Is.EqualTo(109));
        }
    }

    [Test]
    public void ReadFile_Still_Takes_Binary_Maps_And_Refuses_Other_Wads()
    {
        var binary = ReadAs(".wad", EcWolfMapLoader.Save(EditorMaps.Blank("Wad level"), "MAP01"));
        Assert.That((binary.Uwmf, binary.Maps.Single().Name), Is.EqualTo(((PFWolf.Loaders.Uwmf.UwmfMap?)null, "Wad level")));

        Assert.That(() => ReadAs(".wad", WadFile.Write([new("MAP01", []), new("LINEDEFS", [])])),
            Throws.TypeOf<InvalidDataException>().With.Message.Contains("TEXTMAP"));
    }

    [Test]
    public void Apply_Brings_A_Uwmf_Levels_Own_Wall_And_Extra_Things_As_One_Undo_Step()
    {
        // Arrange: a level with a wall of its own already, and an extra thing where the import goes and one past it
        var defs = UwmfTranslatorTests.Defs();
        var document = EditorMaps.Document();
        var own = new PFWolf.Assets.MapObjectTranslationAsset();
        own.Walls[MapConstants.MaxWallId] = new() { North = "OLDWALL", South = "OLDWALL", East = "OLDWALL", West = "OLDWALL" };
        document.Map.LocalDefs = own;
        var near = new PFWolf.Assets.MapThing("SS", 1.25, 1.5, 0);
        var far = new PFWolf.Assets.MapThing("SS", 30.25, 30.5, 0);
        document.Map.ExtraThings = [near, far];

        // Act
        MapImport.Apply(document, Uwmf, WallsAndThings, "Import", defs);

        // Assert
        int code = document[0, 3, 1];
        Assert.That(code, Is.Not.EqualTo(MapConstants.MaxWallId), "that code is the level's own wall's");
        Assert.That(document.Map.LocalDefs!.Walls[code].North, Is.EqualTo("MYWALL"));
        Assert.That(document.Map.LocalDefs.Walls[MapConstants.MaxWallId].North, Is.EqualTo("OLDWALL"));
        Assert.That(document.Map.ExtraThings.Select(t => (t.Class, t.X)), Is.EquivalentTo(new[] { ("SS", 30.25), ("Guard", 2.25) }));

        // Again: the same wall is found, not made twice
        MapImport.Apply(document, Uwmf, WallsAndThings, "Import", defs);
        Assert.That(document.Map.LocalDefs.Walls, Has.Count.EqualTo(2));

        document.Undo();
        Assert.That(document.CanUndo, Is.False, "the second import changed nothing");
        Assert.That(document.Map.LocalDefs, Is.SameAs(own));
        Assert.That(document.Map.ExtraThings, Is.EqualTo(new[] { near, far }));
        Assert.That(document[0, 3, 1], Is.EqualTo(100));

        document.Redo();
        Assert.That(document.Map.LocalDefs!.Walls[code].North, Is.EqualTo("MYWALL"));
        Assert.That(document.Map.ExtraThings, Has.Count.EqualTo(2));
    }

    [Test]
    public void Apply_Leaves_Out_What_The_Planes_Not_Picked_Need()
    {
        var document = EditorMaps.Document();

        MapImport.Apply(document, Uwmf, [new PlaneImport(2, 2)], "Import", UwmfTranslatorTests.Defs());

        Assert.That(document.Map.LocalDefs, Is.Null);
        Assert.That(document.Map.ExtraThings, Is.Empty);
    }

    [Test]
    public void NewLevel_Of_A_Uwmf_Level_Has_Its_Own_Wall_And_Extra_Things()
    {
        var map = MapImport.NewLevel("New", Uwmf, WallsAndThings, wall: 1, floor: 107, UwmfTranslatorTests.Defs());

        Assert.That((map.Width, map.Height), Is.EqualTo(((ushort)5, (ushort)4)));
        Assert.That(map.LocalDefs!.Walls[map.MapData[0][8]].North, Is.EqualTo("MYWALL"));
        Assert.That(map.ExtraThings.Single().X, Is.EqualTo(2.25));
    }

    [Test]
    public void Read_Refuses_A_File_That_Isnt_One()
    {
        Assert.Throws<InvalidDataException>(() => WdcMapFile.ReadFile(Encoding.ASCII.GetBytes("not a map at all")));
        Assert.Throws<InvalidDataException>(() => WdcMapFile.ReadFile(WdcFile(1, 3)[..^10]));
    }

    [Test]
    public void Check_Refuses_A_Size_A_Level_Cant_Be()
    {
        var map = WdcMapFile.Read(WdcFile(1, 2, size: 2))[0];

        Assert.That(MapImport.Check(map), Does.Contain("2x2"));
        Assert.That(MapImport.Check(WdcMapFile.Read(WdcFile(1, 2, size: 32))[0]), Is.Null);
        Assert.That(MapImport.Check(WdcMapFile.Read(WdcFile(1, 2))[0]), Is.Null);
    }

    [Test]
    public void Apply_Replaces_Only_The_Planes_Picked_As_One_Undo_Step()
    {
        // Arrange
        var document = EditorMaps.Document();
        var source = WdcMapFile.Read(WdcFile(1, 3))[0];

        // Act: just the things
        MapImport.Apply(document, source, [new PlaneImport(1, 1)], "Import");

        // Assert
        Assert.That(document.Map.MapData[1], Is.EqualTo(source.Planes[1]));
        Assert.That(document.Map.MapData[0], Has.All.EqualTo(100));
        Assert.That(document.Map.MapData[2], Has.All.EqualTo(0));
        document.Undo();
        Assert.That(document.Map.MapData[1], Has.All.EqualTo(0));
        Assert.That(document.CanUndo, Is.False);
    }

    [Test]
    public void Apply_Puts_A_Plane_Onto_Another()
    {
        // Arrange: an old level with its wall heights on plane 2
        var document = EditorMaps.Document();
        var source = WdcMapFile.Read(WdcFile(1, 3))[0];

        // Act
        MapImport.Apply(document, source, [new PlaneImport(2, MapConstants.HeightPlane)], "Import");

        // Assert
        Assert.That(document.Map.MapData[MapConstants.HeightPlane], Is.EqualTo(source.Planes[2]));
        Assert.That(document.Map.MapData[2], Has.All.EqualTo(0));
    }

    [Test]
    public void NewLevel_Fills_The_Planes_Not_Imported_As_A_New_Level()
    {
        // Arrange
        var source = WdcMapFile.Read(WdcFile(1, 3))[0];

        // Act: things only, so the walls are a new level's walled square
        var map = MapImport.NewLevel("Imported1", source, [new PlaneImport(1, 1)], wall: 1, floor: 107);

        // Assert
        Assert.That(map.Name, Is.EqualTo("Imported1"));
        Assert.That(map.MapData, Has.Length.EqualTo(MapConstants.LevelPlanes));
        Assert.That(map.MapData[1], Is.EqualTo(source.Planes[1]));
        Assert.That(map.MapData[0][0], Is.EqualTo(1));
        Assert.That(map.MapData[0][MapConstants.ClassicMapSize + 1], Is.EqualTo(107));
        Assert.That(map.MapData[2], Has.All.EqualTo(0));
    }

    [Test]
    public void ImportablePlanes_Stops_At_The_Planes_A_Level_Has()
    {
        var source = WdcMapFile.Read(WdcFile(1, 8))[0];

        Assert.That(MapImport.ImportablePlanes(source), Is.EqualTo(Enumerable.Range(0, MapConstants.LevelPlanes)));
    }
}
