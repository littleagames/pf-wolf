using PFWolf.Editor;
using PFWolf.Editor.Editing;
using PFWolf.Loaders;
using PFWolf.Ui;
using PFWolf.Updates;

namespace PFWolf.Tests;

/// <summary>Looking for a newer PFWolf (Updates/UpdateCheck), and the version mods are stamped with</summary>
public class UpdateCheckTests
{
    private const string Page = "https://github.com/littleagames/pf-wolf/releases/tag/";

    private string _folder = null!;
    private DateTimeOffset _now;
    private int _asked;

    private string StatePath => Path.Combine(_folder, "PFWolf", "updates.json");

    [SetUp]
    public void SetUp()
    {
        _folder = Path.Combine(Path.GetTempPath(), $"pfwolf-updates-{Guid.NewGuid():N}");
        _now = new DateTimeOffset(2026, 12, 22, 12, 0, 0, TimeSpan.Zero);
        _asked = 0;
    }

    [TearDown]
    public void TearDown()
    {
        if (Directory.Exists(_folder))
            Directory.Delete(_folder, recursive: true);
    }

    private static ReleaseVersion Version(string text) => ReleaseVersion.Parse(text)!;

    private static Release Made(string tag) => new(tag, Page + tag, []);

    private static string Json(params string[] tags)
        => "[" + string.Join(",", tags.Select(tag => $$"""
            { "tag_name": "{{tag}}", "draft": false, "html_url": "{{Page}}{{tag}}", "assets": [
              { "browser_download_url": "https://github.com/littleagames/pf-wolf/releases/download/{{tag}}/pfwolf-win-x64.zip" } ] }
            """)) + "]";

    private UpdateCheck Check(Func<string> answer) => new(StatePath, _ =>
    {
        _asked++;
        return Task.FromResult(answer());
    }, () => _now);

    [TestCase("0.9.5", "0.9.6-beta", -1)]
    [TestCase("0.9.10", "0.9.9", 1)]
    [TestCase("v1.0.0-rc", "1.0.0", -1)]
    [TestCase("1.0.0-beta", "1.0.0-rc", -1)]
    [TestCase("1.0.0-rc.2", "1.0.0-rc.10", -1)]
    [TestCase("1.0.0-rc", "1.0.0-rc.1", -1)]
    [TestCase("v0.9.5-beta", "0.9.5-beta+abc123", 0)]
    [TestCase("0.9.5+abc-123", "0.9.5", 0)]
    public void Versions_Are_In_Order(string a, string b, int expected)
    {
        Assert.That(Math.Sign(Version(a).CompareTo(Version(b))), Is.EqualTo(expected));
        Assert.That(Math.Sign(Version(b).CompareTo(Version(a))), Is.EqualTo(-expected));
    }

    [TestCase("0.9.5", "v0.9.6-beta", TestName = "A build with no tag is offered the next beta")]
    [TestCase("0.9.6", null, TestName = "A build with no tag isn't offered its own version's beta")]
    [TestCase("0.9.6-beta", null, TestName = "The newest has nothing newer")]
    [TestCase("1.0.0-rc", "v1.0.0", TestName = "A release candidate is offered the release")]
    public void The_Newest_Is_Offered(string current, string? expected)
    {
        Release[] releases = current.StartsWith('1')
            ? [Made("v0.9.6-beta"), Made("v1.0.0"), Made("v1.0.0-rc")]
            : [Made("v0.9.4-beta"), Made("v0.9.6-beta"), Made("v0.9.5-beta")];
        Assert.That(UpdateCheck.Newest(releases, Version(current))?.Tag, Is.EqualTo(expected));
    }

    [Test]
    public void A_Final_Release_Is_Only_Offered_Final_Releases()
    {
        Release[] releases = [Made("v1.0.0"), Made("v1.0.1"), Made("v1.1.0-beta")];
        Assert.That(UpdateCheck.Newest(releases, Version("1.0.0"))?.Tag, Is.EqualTo("v1.0.1"));
        Assert.That(UpdateCheck.Newest(releases, Version("1.1.0-alpha"))?.Tag, Is.EqualTo("v1.1.0-beta"));
    }

    [Test]
    public void Drafts_Odd_Tags_And_Other_Addresses_Are_Left_Out()
    {
        const string json = """
            [ { "tag_name": "v2.0.0", "draft": true, "html_url": "https://github.com/littleagames/pf-wolf/releases/tag/v2.0.0", "assets": [] },
              { "tag_name": "nightly", "draft": false, "html_url": "https://github.com/littleagames/pf-wolf/releases/tag/nightly", "assets": [] },
              { "tag_name": "v3.0.0", "draft": false, "html_url": "https://example.com/v3.0.0", "assets": [] },
              { "tag_name": "v1.0.0", "draft": false, "html_url": "https://github.com/littleagames/pf-wolf/releases/tag/v1.0.0",
                "assets": [ { "browser_download_url": "file:///c:/x-win-x64.zip" },
                            { "browser_download_url": "https://github.com/littleagames/pf-wolf/releases/download/v1.0.0/pfwolf-1.0.0-osx-arm64.zip" } ] } ]
            """;
        var release = UpdateCheck.ParseReleases(json).Single();
        Assert.That(release.Tag, Is.EqualTo("v1.0.0"));
        Assert.That(release.DownloadUrl("osx-arm64"), Does.EndWith("pfwolf-1.0.0-osx-arm64.zip"));
        Assert.That(release.DownloadUrl("win-x64"), Is.EqualTo(release.PageUrl), "none for this system: its page");
    }

    [Test]
    public async Task GitHub_Is_Asked_Once_A_Day_And_Both_Programs_Go_By_The_Answer()
    {
        Assert.That((await Check(() => Json("v0.9.6-beta")).FindNewer(Version("0.9.5")))?.Tag, Is.EqualTo("v0.9.6-beta"));
        _now += TimeSpan.FromHours(23);
        Assert.That((await Check(() => Json("v0.9.7-beta")).FindNewer(Version("0.9.5")))?.Tag, Is.EqualTo("v0.9.6-beta"));
        Assert.That(await Check(() => Json("v0.9.7-beta")).FindNewer(Version("0.9.6")), Is.Null, "updated since");
        Assert.That(_asked, Is.EqualTo(1));

        _now += TimeSpan.FromHours(2);
        Assert.That((await Check(() => Json("v0.9.7-beta")).FindNewer(Version("0.9.5")))?.Tag, Is.EqualTo("v0.9.7-beta"));
        Assert.That((await Check(() => Json("v0.9.8-beta")).FindNewer(Version("0.9.5"), force: true))?.Tag, Is.EqualTo("v0.9.8-beta"));
        Assert.That(_asked, Is.EqualTo(3));
    }

    [Test]
    public async Task No_Answer_Says_Nothing_And_Is_Asked_Again()
    {
        var offline = await Check(() => throw new HttpRequestException("offline")).Check(Version("0.9.5"));
        Assert.That(offline, Is.EqualTo(((Release?)null, false)));
        Assert.That(await Check(() => "<html>").FindNewer(Version("0.9.5")), Is.Null);
        Assert.That(await Check(() => Json("v0.9.6-beta")).FindNewer(Version("0.9.5")), Is.Not.Null);
        Assert.That(_asked, Is.EqualTo(3));
    }

    [Test]
    public async Task The_Games_Setting_Is_Kept_Beside_The_Answer()
    {
        Assert.That(Check(() => "[]").GameChecks, Is.True, "on to begin with");
        Check(() => "[]").GameChecks = false;
        await Check(() => Json("v0.9.6-beta")).FindNewer(Version("0.9.5"));
        Assert.That(Check(() => "[]").GameChecks, Is.False);

        File.WriteAllText(StatePath, "{ broken");
        Assert.That(Check(() => "[]").GameChecks, Is.True);
    }

    [TestCase("Tab/X: Get PFWolf {version}", "Tab/X: Get PFWolf 0.9.6-beta")]
    [TestCase("TAB GETS PFWOLF {version}", "TAB GETS PFWOLF 0.9.6-BETA")]
    public void The_Notice_Names_The_Version(string text, string expected)
        => Assert.That(UpdateNotice.Text(text, Version("v0.9.6-beta")), Is.EqualTo(expected));

    [Test]
    public void The_Programs_Know_Their_Version()
    {
        var game = UpdateCheck.VersionOf(typeof(UpdateNotice).Assembly);
        Assert.That(game, Is.Not.Null);
        Assert.That(UpdateCheck.VersionOf(typeof(EditorInfo).Assembly), Is.EqualTo(game), "the game and the editor go out together");
    }

    [TestCase(null)]
    [TestCase("wolf3d")]
    public void A_New_Mod_Says_The_Version_It_Was_Made_With(string? basePack)
    {
        var request = new NewModRequest("x.pk3", "My Mod", "my-mod", basePack);
        var modInfo = NewMod.Files(request).Single(file => file.EntryPath == "modinfo.yaml").Data;
        var read = YamlDataEntryLoader.DeserializeQuietly<ModInfo>(System.Text.Encoding.UTF8.GetString(modInfo));
        Assert.That(read!.Pfwolf, Is.EqualTo($">={EditorInfo.ModVersion}"));
        Assert.That(VersionRange.TryParse(read.Pfwolf!, out var range) && range.Includes(typeof(EditorInfo).Assembly.GetName().Version!));
    }

    [Test]
    [Category("GameData")]
    public void The_Editor_Lists_A_Mod_For_Another_Version_Once()
    {
        var folder = Path.Combine(TestPaths.RepoRoot(), "PFWolf", "bin", "x64", "Debug", "net10.0");
        if (!File.Exists(Path.Combine(folder, "pfwolf.pk3")))
            Assert.Ignore("No built game folder with pfwolf.pk3; build PFWolf for x64");
        Directory.CreateDirectory(_folder);
        File.WriteAllText(Path.Combine(_folder, "modinfo.yaml"), "name: Later\npfwolf: \">=99.0\"\n");

        var warnings = new List<string>();
        var sink = WarningLog.Sink;
        var workingFolder = Directory.GetCurrentDirectory();
        WarningLog.Sink = warnings.Add;
        try
        {
            PFWolf.Editor.Data.GameContent.Load(folder, "wolf3d", [_folder]);
        }
        catch (PFWolf.Exceptions.DataFilesException)
        {
            Assert.Ignore($"wolf3d's data files aren't in {folder}");
        }
        finally
        {
            WarningLog.Sink = sink;
            Directory.SetCurrentDirectory(workingFolder);
        }
        Assert.That(warnings.Count(warning => warning.StartsWith("Mod 'Later' is made for PFWolf >=99.0")), Is.EqualTo(1), string.Join("\n", warnings));
    }

    [Test]
    public void Every_Bundled_Mod_Says_It_Works_In_This_Version()
    {
        var root = TestPaths.RepoRoot();
        var files = Directory.GetDirectories(Path.Combine(root, "examples", "mods")).Append(Path.Combine(root, "multiplayer-pk3"))
            .Select(folder => Path.Combine(folder, "modinfo.yaml"));
        var engine = typeof(UpdateNotice).Assembly.GetName().Version!;
        Assert.Multiple(() =>
        {
            foreach (var file in files)
            {
                var info = YamlDataEntryLoader.DeserializeQuietly<ModInfo>(File.ReadAllText(file));
                Assert.That(info?.Pfwolf != null && VersionRange.TryParse(info.Pfwolf, out var range) && range.Includes(engine), file);
            }
        });
    }
}
