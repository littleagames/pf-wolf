using PFWolf.Assets;
using PFWolf.Loaders;

namespace PFWolf.Tests;

/// <summary>
/// A gamepack-info file-pack's data files: audio:, maps:, graphics:, vswap: and movies: in the
/// file-pack itself, and the form before 0.9.5, under file-loaders: by the loaders' names
/// </summary>
public class FilePackFormTests
{
    private const string Now = """
        my-game:
          title: Mine
          file-pack:
            description: My files
            audio:
              header: { file: audiohed.wl6, md5: AA }
              data: audiot.wl6
            maps: { header: maphead.wl6, data: gamemaps.wl6 }
            graphics: { dict: vgadict.wl6, header: vgahead.wl6, data: vgagraph.wl6, font-count: 5 }
            vswap: { data: vswap.wl6 }
            movies:
              IntroMovie: ianim.bs6
        """;

    private const string Before = """
        my-game:
          title: Mine
          file-pack:
            description: My files
            file-loaders:
              Wolf3DAudioFileLoader:
                header:
                  file: audiohed.wl6
                  md5: AA
                data:
                  file: audiot.wl6
              Wolf3DMapFileLoader: { header: { file: maphead.wl6 }, data: { file: gamemaps.wl6 } }
              Wolf3DVgaFileLoader:
                dict: { file: vgadict.wl6 }
                header: { file: vgahead.wl6 }
                data: { file: vgagraph.wl6 }
                font-count: 5
              Wolf3DVswapFileLoader: { data: { file: vswap.wl6 } }
              JamMovieFileLoader:
                movies:
                  IntroMovie: { file: ianim.bs6 }
        """;

    private static FilePack Read(string yaml) => YamlDataEntryLoader.Deserialize<Dictionary<string, GamePack>>(yaml)["my-game"].FilePack!;

    [TestCase(Now)]
    [TestCase(Before)]
    public void Both_Forms_Give_The_Same_Files(string yaml)
    {
        // Act
        var pack = Read(yaml);

        // Assert
        Assert.That(pack.Audio!.Header, Is.EqualTo(new FileReference { File = "audiohed.wl6", Md5 = "AA" }));
        Assert.That(pack.Audio.Data!.File, Is.EqualTo("audiot.wl6"));
        Assert.That(pack.Maps!.Data!.File, Is.EqualTo("gamemaps.wl6"));
        Assert.That((pack.Graphics!.Dict!.File, pack.Graphics.FontCount), Is.EqualTo(("vgadict.wl6", 5)));
        Assert.That(pack.Vswap!.Data!.File, Is.EqualTo("vswap.wl6"));
        Assert.That(pack.Movies!["IntroMovie"].File, Is.EqualTo("ianim.bs6"));
        Assert.That(pack.AllFiles.Select(files => files.Kind), Is.EqualTo(new[] { "audio", "maps", "graphics", "vswap" }));
    }

    [Test]
    public void A_Kind_Is_Found_By_Its_Key_Or_Its_Loaders_Former_Name()
    {
        var pack = Read(Now);
        Assert.That(pack.Files("graphics"), Is.SameAs(pack.Graphics));
        Assert.That(pack.Files("Wolf3DVgaFileLoader"), Is.SameAs(pack.Graphics));
        Assert.That(pack.Files("nothing"), Is.Null);
    }

    [Test]
    public void A_Kind_Given_Both_Ways_Is_The_New_Ways()
    {
        var pack = Read("""
            my-game:
              file-pack:
                vswap: { data: new.wl6 }
                file-loaders:
                  Wolf3DVswapFileLoader: { data: { file: old.wl6 } }
            """);
        Assert.That(pack.Vswap!.Data!.File, Is.EqualTo("new.wl6"));
    }

    [Test]
    public void Pfwolf_Pk3s_Releases_All_Have_Their_Files()
    {
        var info = PfWolfPk3Loader.ReadGamePackInfo(new DirectoryAssetSource(TestPaths.Pk3SourceFolder()))!;
        foreach (var (id, pack) in info.GamePacks.Where(game => game.Value.FilePack != null))
        {
            var files = pack.FilePack!;
            Assert.That(files.AllFiles.Select(kind => kind.Kind), Is.EqualTo(new[] { "audio", "maps", "graphics", "vswap" }), id);
            Assert.That(files.AllFiles.SelectMany(kind => new[] { kind.Files.Header, kind.Files.Data, kind.Files.Dict }).OfType<FileReference>()
                .All(file => !string.IsNullOrEmpty(file.File) && !string.IsNullOrEmpty(file.Md5)), id);
        }
        Assert.That(info.GetFilePack("blake")!.Movies!.Keys, Is.EqualTo(new[] { "IntroMovie", "EndMovie", "ShuttleMovie", "GoldfireMovie" }));
    }
}
