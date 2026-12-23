using System.Diagnostics;
using PFWolf.Definitions;
using PFWolf.Editor.Data;
using PFWolf.Editor.Definitions;
using PFWolf.Editor.ViewModels;
using YamlDotNet.RepresentationModel;

namespace PFWolf.Tests;

/// <summary>
/// The definitions window's sidebar with a game loaded: the kinds with no page listed for the
/// files the game has, the file each opens at, and Go to finding entries. Needs a built game
/// folder with the data files.
/// </summary>
[Category("GameData")]
public class DefinitionsSidebarGameTests
{
    private static DefinitionsViewModel Load(string game)
    {
        var gameBin = Path.Combine(TestPaths.RepoRoot(), "PFWolf", "bin", "x64");
        var folder = new[] { Environment.GetEnvironmentVariable("PFWOLF_GAMEDATA"), Path.Combine(gameBin, "Debug", "net10.0"), Path.Combine(gameBin, "Release", "net10.0") }
            .FirstOrDefault(folder => !string.IsNullOrWhiteSpace(folder) && File.Exists(Path.Combine(folder, "pfwolf.pk3")));
        if (folder == null)
            Assert.Ignore("No built game folder with pfwolf.pk3; build PFWolf for x64 or set PFWOLF_GAMEDATA");

        var workingFolder = Directory.GetCurrentDirectory();
        try
        {
            var definitions = new DefinitionsViewModel();
            definitions.Load(GameContent.Load(folder!, game, []), []);
            return definitions;
        }
        catch (PFWolf.Exceptions.DataFilesException)
        {
            Assert.Ignore($"{game}'s data files aren't in {folder}");
            throw;
        }
        finally
        {
            Directory.SetCurrentDirectory(workingFolder);
        }
    }

    private static DefinitionsPage Unpaged(DefinitionsViewModel definitions, string title) => definitions.Pages.Single(page => page.File?.Title == title);

    [Test]
    public void Wolf3D_Lists_Its_Files_With_No_Page_And_Opens_Its_Own()
    {
        // Act
        var definitions = Load("wolf3d");

        // Assert
        Assert.That(definitions.Packs[0], Is.EqualTo("wolf3d"));
        Assert.That(Unpaged(definitions, "Menus").IsShown, Is.True);
        Assert.That(definitions.PageOf(DefinitionKind.Movies).IsShown, Is.False);
        Assert.That(definitions.FileOf(Unpaged(definitions, "Aliases").File!)?.EntryPath, Is.EqualTo("gamepacks/wolf3d/alias.yaml"));
    }

    [Test]
    public void Blake_Stone_Lists_Its_Movies_And_Elevator()
    {
        // Act
        var definitions = Load("blake");

        // Assert
        Assert.That(definitions.PageOf(DefinitionKind.Movies).IsShown, Is.True);
        Assert.That(definitions.PageOf(DefinitionKind.Elevator).IsShown, Is.True);
    }

    [Test]
    public void Go_To_Finds_A_Class_And_Shows_It()
    {
        // Arrange
        var definitions = Load("wolf3d");

        // Act: the first search reads every kind
        var clock = Stopwatch.StartNew();
        definitions.GoToText = "guard";
        clock.Stop();
        TestContext.Out.WriteLine($"First search: {clock.ElapsedMilliseconds} ms, {definitions.GoToCountText}");

        // Assert: the class of that name first
        Assert.That(definitions.GoToResults[0].Title, Is.EqualTo("Guard"));
        Assert.That(definitions.GoToResults[0].Page.Kind, Is.EqualTo(DefinitionKind.Actors));
        Assert.That(definitions.GoToResults.Select(result => result.Title), Does.Contain("DeadGuard"));
        Assert.That(clock.ElapsedMilliseconds, Is.LessThan(60_000), "reading every kind for the first search (only a hang should take this long, however busy the machine)");

        // Act
        definitions.GoToCommand.Execute(null);

        // Assert
        Assert.That(definitions.SelectedPage.Kind, Is.EqualTo(DefinitionKind.Actors));
        Assert.That(definitions.Actors.SelectedItem?.Name, Is.EqualTo("Guard"));
    }

    // The keys of the fields a definition's page shows
    private static List<string> RowKeys(EntryEditorViewModel editor) => editor.Rows.Select(row => row.Key).ToList();

    [Test]
    public void The_Status_Bar_Page_Lists_Wolf3Ds_Parts_Each_With_Its_Own_Fields()
    {
        // Arrange
        var definitions = Load("wolf3d");

        // Act
        definitions.ShowEntry(DefinitionKind.StatusBar, ["face"]);
        var editor = definitions.StatusBar;

        // Assert: Wolf3D's parts, from its file
        Assert.That(definitions.ShownEditor, Is.SameAs(editor));
        Assert.That(editor.Items.Select(item => item.Name), Is.SupersetOf(new[] { "background", "face", "health", "keys", "weapon" }));
        Assert.That(editor.SelectedItem?.Name, Is.EqualTo("face"));
        Assert.That(editor.Subheading, Does.Contain("statusbar.yaml"));
        // The face shows its faces, not the heart monitor's fields
        Assert.That(RowKeys(editor), Does.Contain("faces").And.Contain("grin").And.Contain("x"));
        Assert.That(RowKeys(editor), Does.Not.Contain("heart-good").And.Not.Contain("digits"));

        // Act: a number
        definitions.ShowEntry(DefinitionKind.StatusBar, ["health"]);

        // Assert
        Assert.That(RowKeys(editor), Does.Contain("digits").And.Contain("font"));
        Assert.That(RowKeys(editor), Does.Not.Contain("faces"));
    }

    [Test]
    public void The_Status_Bar_Page_Lists_Blake_Stones_Heart_Monitor()
    {
        // Arrange
        var definitions = Load("blake");

        // Act
        definitions.ShowEntry(DefinitionKind.StatusBar, ["heart-monitor"]);

        // Assert
        Assert.That(definitions.StatusBar.SelectedItem?.Name, Is.EqualTo("heart-monitor"));
        Assert.That(RowKeys(definitions.StatusBar), Does.Contain("heart-good").And.Contain("beat-sound"));
        Assert.That(RowKeys(definitions.StatusBar), Does.Not.Contain("faces"));
    }

    [Test]
    public void The_Hud_Messages_Page_Lists_The_Styles_And_What_Each_Has_From_Its_Parents()
    {
        // Arrange
        var definitions = Load("wolf3d");

        // Act
        definitions.ShowEntry(DefinitionKind.HudMessages, ["Obituary"]);
        var editor = definitions.HudMessages;

        // Assert: Wolf3D's styles, and Obituary's own fields over Center's and Default's
        Assert.That(editor.Items.Select(item => item.Name), Is.SupersetOf(new[] { "Default", "Center", "Obituary", "KillFeed" }));
        Assert.That(editor.SelectedItem?.Name, Is.EqualTo("Obituary"));
        Assert.That(editor.SelectedItem?.Detail, Does.StartWith("← Center"));
        Assert.That(editor.Description, Does.Contain("obituary-style"));
        Assert.That(RowKeys(editor), Is.EqualTo(new[] { "parent", "anchor", "x", "y", "margin", "font", "color", "duration", "max-lines", "priority" }));
        Assert.That(editor.Inherited, Does.Contain("Center: anchor = Center"));
        Assert.That(editor.Inherited, Does.Contain("Default: font = HudMessage"));
        Assert.That(editor.Inherited.Any(line => line.Contains(": color =")), Is.False, "Obituary sets its own color");
    }

    [Test]
    public void The_Intermission_Page_Lists_Its_Sections_Set_Or_Not()
    {
        // Arrange
        var definitions = Load("wolf3d");

        // Act
        definitions.ShowEntry(DefinitionKind.Intermission, ["bj"]);
        var editor = definitions.Intermission;

        // Assert: every section, Wolf3D's set and Midnight Assault's stars not; BJ's own fields
        Assert.That(definitions.PageOf(DefinitionKind.Intermission).IsShown, Is.True);
        Assert.That(editor.Items.Select(item => item.Key), Is.SupersetOf(new[] { "music", "bj", "labels", "values", "sounds", "scoring", "bonus-screen", "victory", "death-cam", "stars" }));
        Assert.That(editor.Items.Single(item => item.Key == "bj").IsSet, Is.True);
        Assert.That(editor.Items.Single(item => item.Key == "stars").IsSet, Is.False);
        Assert.That(editor.SelectedItem?.Key, Is.EqualTo("bj"));
        Assert.That(RowKeys(editor), Is.EqualTo(new[] { "x", "y", "pics", "breath-tics" }));
    }

    [Test]
    public void The_Colors_Page_Lists_The_Colors_With_What_The_Game_Draws_In_Them()
    {
        // Arrange
        var definitions = Load("wolf3d");

        // Act
        definitions.ShowEntry(DefinitionKind.Colors, ["BORDCOLOR"]);
        var editor = definitions.Colors;

        // Assert: Wolf3D's colors, each with its #RRGGBB and the palette index drawn (the swatch is
        // the window's art cache's, which a test has none of)
        Assert.That(editor.Items.Select(item => item.Name), Is.SupersetOf(new[] { "BORDCOLOR", "VIEWCOLOR", "AutomapWall", "Navy", "player-green" }));
        Assert.That(editor.SelectedItem?.Detail, Does.StartWith("#890000").And.Contains("palette"));
        Assert.That(editor.Description, Does.Contain("menus"));
        Assert.That(RowKeys(editor), Is.EqualTo(new[] { "BORDCOLOR" }));
        // and a color field anywhere offers them
        Assert.That(new DefinitionSuggestions(definitions.Content).For(FieldHint.Color), Does.Contain("BORDCOLOR").And.Contain("Navy"));
    }

    [Test]
    public void The_Color_Translations_Page_Says_What_Draws_Through_Each()
    {
        // Arrange
        var definitions = Load("wolf3d");
        var editor = definitions.Translations;

        // Act
        definitions.ShowEntry(DefinitionKind.Translations, ["allies"]);
        EntryItem Item(string name) => editor.Items.Single(item => item.Name == name);

        // Assert: what each recolors, and what uses it (factions.yaml, player-colors, a class)
        Assert.That(editor.Items.Select(item => item.Name), Is.SupersetOf(new[] { "allies", "allies-ss", "red", "green", "grayscale", "flag-blue" }));
        Assert.That(Item("allies").Detail, Is.EqualTo("2 ranges, 26 colors, some from a row down"));
        Assert.That(Item("red").Detail, Is.EqualTo("1 range, 16 colors"));
        Assert.That(Item("green").Detail, Is.EqualTo("its own colors"));
        Assert.That(editor.Description, Does.Contain("the allies faction's members"));
        Assert.That(Item("allies-ss").Description, Does.Contain("SS in the allies faction"));
        Assert.That(Item("red").Description, Does.Contain("a player color"));
        Assert.That(Item("grayscale").Description, Does.StartWith("No definition names it"));
        Assert.That(RowKeys(editor), Is.EqualTo(new[] { "allies" }), "its ranges, as a list");
    }

    [Test]
    public async Task The_Sounds_Page_Lists_Every_Sound_With_What_Plays_It_And_New_Adds_One()
    {
        // Arrange
        var definitions = Load("wolf3d");
        var editor = definitions.Sounds;
        definitions.AskText = (_, _, _, check) => Task.FromResult<string?>(check("doors/open") == null ? null : "ambience/drip");
        definitions.SelectedPage = definitions.PageOf(DefinitionKind.Sounds);
        editor.Activate();
        var doors = editor.Items.Single(item => item.Name == "doors/open");

        // Act
        await editor.NewEntryCommand.ExecuteAsync(null);

        // Assert: doors/open from the shared file, played by mapdefs' doors; a new name (an existing one is refused)
        Assert.That((doors.Detail, doors.Group), Is.EqualTo(("DSDROPN · ALDROPN · PCDROPN", "every game")));
        Assert.That(doors.Description, Does.StartWith("Played by Door").And.Contain("sounds/sound-seq.yaml"));
        Assert.That(editor.SelectedItem?.Name, Is.EqualTo("ambience/drip"));
        Assert.That(editor.SelectedItem!.Entry.Path, Is.EqualTo(new[] { PFWolf.Definitions.SoundSchema.SoundInfoKey, "ambience/drip" }));
        Assert.That(RowKeys(editor), Does.Contain("digitized").And.Contain("adlib").And.Contain("pc").And.Contain("random"));
    }

    [Test]
    public async Task The_Movies_Page_Lists_Blake_Stones_Movies_With_Where_Each_Plays_And_Play_Shows_It()
    {
        // Arrange
        var definitions = Load("blake");
        var editor = definitions.Movies;
        string? asked = null;
        definitions.AskText = (_, prompt, _, check) =>
        {
            asked = prompt;
            return Task.FromResult<string?>(check("IntroMovie") == null ? null : "MyMovie");
        };
        (ArtKind Kind, string Name)? shown = null;
        definitions.ShowInArtBrowser = (kind, name) => shown = (kind, name);
        definitions.SelectedPage = definitions.PageOf(DefinitionKind.Movies);
        editor.Activate();
        var shuttle = editor.Items.Single(item => item.Name == "ShuttleMovie");
        var end = editor.Items.Single(item => item.Name == "EndMovie");

        // Act
        editor.SelectedItem = shuttle;
        editor.PlayCommand.Execute(null);
        await editor.NewEntryCommand.ExecuteAsync(null);

        // Assert: the four movies, each with its frames and time, where game-info plays it; Play shows it in the art browser
        Assert.That(editor.Items.Select(item => item.Name), Is.EquivalentTo(new[] { "IntroMovie", "EndMovie", "ShuttleMovie", "GoldfireMovie", "MyMovie" }));
        Assert.That(shuttle.Detail, Does.Match(@"^\d+ frames, [\d.]+ s, 3 sounds$"));
        Assert.That(shuttle.Icon, Is.Null, "no art in this test");
        Assert.That(shuttle.Description, Does.StartWith("Played after Mission 1, Mission 2 and Mission 4 are won"));
        Assert.That(end.Description, Does.StartWith("Played after Mission 6 is won"));
        Assert.That(editor.Items.Single(item => item.Name == "IntroMovie").Description, Does.StartWith("Played in the title sequence's intro"));
        Assert.That(shown, Is.EqualTo(((ArtKind, string)?)(ArtKind.Movie, "ShuttleMovie")));
        Assert.That(editor.CanPlay, Is.True);
        Assert.That(asked, Does.StartWith("The movie's name"));
        Assert.That(editor.SelectedItem?.Name, Is.EqualTo("MyMovie"));
        Assert.That(definitions.Status, Does.Contain("no movie called MyMovie"));
        Assert.That(RowKeys(editor), Does.Contain("frame-tics").And.Contain("palette").And.Contain("sounds"));
    }

    [Test]
    public async Task The_Full_Screen_Bar_Starts_Empty_And_A_New_Part_Starts_As_The_Status_Bars()
    {
        // Arrange: no game ships a full-screen bar
        var definitions = Load("wolf3d");
        var editor = definitions.FullScreenBar;
        definitions.AskText = (_, _, _, _) => Task.FromResult<string?>(null);    // (no part here asks for a name)
        definitions.SelectedPage = definitions.PageOf(DefinitionKind.FullScreenBar);
        editor.Activate();
        Assert.That(definitions.PageOf(DefinitionKind.FullScreenBar).IsShown, Is.True);
        Assert.That(editor.Items, Is.Empty);
        Assert.That(editor.EmptyText, Does.StartWith("The game has no full-screen bar"));
        var barHealth = (YamlMappingNode)definitions.Set(DefinitionKind.StatusBar)!.ValueOf(["health"], baseOnly: false)!;

        // Act
        await editor.NewEntryCommand.ExecuteAsync("health");
        var healthKeys = RowKeys(editor).Where(key => editor.Rows.Single(row => row.Key == key).Text.Length > 0).ToList();
        await editor.NewEntryCommand.ExecuteAsync("background");

        // Assert: the health where the status bar has it; the background without what full screen doesn't read
        Assert.That(healthKeys, Is.SupersetOf(barHealth.Children.Keys.Select(key => key.ToString())));
        Assert.That(editor.SelectedItem?.Name, Is.EqualTo("background"));
        Assert.That(RowKeys(editor), Does.Contain("pic").And.Contain("height").And.Not.Contain("overlay").And.Not.Contain("side-color"));
        Assert.That(editor.Items.Select(item => item.Name), Is.EquivalentTo(new[] { "health", "background" }));
        Assert.That(editor.EmptyText, Is.Empty);
    }

    [Test]
    public void The_Language_Page_Lists_The_Shared_Strings_And_The_Packs_With_What_Names_Each()
    {
        // Arrange
        var definitions = Load("wolf3d");
        var editor = definitions.Language;

        // Act
        definitions.ShowEntry(DefinitionKind.Language, ["$ENDSTR2"]);
        EntryItem Item(string name) => editor.Items.Single(item => item.Name == name);

        // Assert: shared and Wolf3D's own, their text on one line, and the files naming them
        Assert.That(Item("$MENU_QUIT").Group, Is.EqualTo("every game"));
        Assert.That(Item("$ENDSTR2").Group, Is.EqualTo("wolf3d"));
        Assert.That(Item("$ENDSTR2").Detail, Is.EqualTo("Chickening out... ⏎ already?"));
        Assert.That(editor.Description, Does.Contain("gamepacks/wolf3d/game-info.yaml"));
        Assert.That(Item("$MENU_QUIT").Description, Does.Contain("menudefs/main-menu.yaml"));
        Assert.That(editor.Rows.Single().IsLines, Is.True);
        // pfwolf.pk3 holds every game's files: only Wolf3D's own (and the shared ones) are read
        Assert.That(definitions.LanguageUses.Values.SelectMany(files => files),
            Has.None.Contains("/blake/").And.None.Contains("/planetstrike/").And.None.Contains("/spear/"));
    }

    [Test]
    public void Go_To_Finds_A_Mapdefs_Entry_By_Its_Table()
    {
        // Arrange
        var definitions = Load("wolf3d");

        // Act
        definitions.GoToText = "walls 12";

        // Assert
        Assert.That(definitions.GoToResults.Select(result => (result.Title, result.Detail)), Does.Contain(("12", "Map definitions › walls")));
    }
}
