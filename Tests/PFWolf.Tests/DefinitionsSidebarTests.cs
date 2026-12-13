using PFWolf.Editor.Definitions;
using PFWolf.Editor.ViewModels;

namespace PFWolf.Tests;

/// <summary>The definitions window's sidebar: its groups and pages, the page shown, and the counts beside each</summary>
public class DefinitionsSidebarTests
{
    [Test]
    public void Every_Definitions_Kind_Has_One_Page()
    {
        // Arrange
        var definitions = new DefinitionsViewModel();

        // Act
        var kinds = definitions.Pages.Where(page => page.Kind != null).Select(page => page.Kind!.Value).ToList();

        // Assert
        Assert.That(kinds, Is.EquivalentTo(DefinitionKinds.All));
        Assert.That(definitions.Pages.Count(page => page.PageKind == DefinitionsPageKind.LevelOwn), Is.EqualTo(1));
        Assert.That(definitions.Pages.Count(page => page.PageKind == DefinitionsPageKind.Files), Is.EqualTo(1));
    }

    [Test]
    public void The_Sidebar_Starts_With_A_Heading_And_Every_Heading_Has_Pages_Under_It()
    {
        // Arrange
        var pages = new DefinitionsViewModel().Pages;

        // Assert
        Assert.That(pages[0].IsHeading, Is.True);
        for (int i = 0; i < pages.Count; i++)
        {
            if (pages[i].IsHeading)
                Assert.That(i + 1 < pages.Count && pages[i + 1].IsPage, Is.True, $"{pages[i].Title} has no pages");
        }
    }

    [Test]
    public void Game_Info_Is_Shown_First()
    {
        // Act
        var definitions = new DefinitionsViewModel();

        // Assert
        Assert.That(definitions.SelectedPage.Kind, Is.EqualTo(DefinitionKind.GameInfo));
        Assert.That(definitions.ShownEditor, Is.SameAs(definitions.GameInfo));
    }

    [Test]
    public void Picking_A_Heading_Keeps_The_Page_Shown()
    {
        // Arrange
        var definitions = new DefinitionsViewModel();
        definitions.SelectedPage = definitions.PageOf(DefinitionKind.SpriteScales);

        // Act
        definitions.SelectedPage = definitions.Pages.First(page => page.IsHeading);
        definitions.SelectedPage = null!;

        // Assert
        Assert.That(definitions.SelectedPage, Is.SameAs(definitions.PageOf(DefinitionKind.SpriteScales)));
        Assert.That(definitions.ShownEditor, Is.SameAs(definitions.SpriteScales));
    }

    [Test]
    public void Without_A_Game_Blake_Stones_Pages_Are_Not_Listed()
    {
        // Act
        var definitions = new DefinitionsViewModel();

        // Assert
        Assert.That(definitions.PageOf(DefinitionKind.Elevator).IsShown, Is.False);
        Assert.That(definitions.PageOf(DefinitionKind.Presenter).IsShown, Is.False);
        Assert.That(definitions.PageOf(DefinitionKind.Actors).IsShown, Is.True);
    }

    [Test]
    public void A_Kinds_Unsaved_Definitions_Are_Counted_On_Its_Page()
    {
        // Arrange
        var definitions = new DefinitionsViewModel();
        var page = definitions.PageOf(DefinitionKind.Actors);

        // Act
        definitions.Actors.UnsavedCount = 2;

        // Assert
        Assert.That(page.Unsaved, Is.EqualTo(2));
        Assert.That(page.HasUnsaved, Is.True);
        Assert.That(page.UnsavedToolTip, Does.Contain("2 definitions"));
        Assert.That(definitions.PageOf(DefinitionKind.MapDefs).Unsaved, Is.Zero);

        // Act: saved
        definitions.Actors.UnsavedCount = 0;

        // Assert
        Assert.That(page.HasUnsaved, Is.False);
    }

    [Test]
    public void Each_Kind_With_No_Page_Comes_After_Its_Groups_Pages_And_Starts_Hidden()
    {
        // Arrange
        var pages = new DefinitionsViewModel().Pages;

        // Assert
        foreach (var file in UnpagedFile.All)
        {
            int at = pages.ToList().FindIndex(page => page.File == file);
            var heading = pages.Take(at).Last(page => page.IsHeading);
            Assert.That(heading.Title, Is.EqualTo(file.Group), file.Title);
            Assert.That(pages.Skip(at + 1).TakeWhile(page => !page.IsHeading).All(page => page.PageKind == DefinitionsPageKind.UnpagedFile),
                Is.True, $"{file.Title} is before a page of its group");
            Assert.That(pages[at].IsShown, Is.False, "nothing's listed till the game has a file of it");
            Assert.That(pages[at].TitleOpacity, Is.LessThan(1));
        }
    }

    // The kinds with no page yet, by title
    private static UnpagedFile Unpaged(string title) => UnpagedFile.All.Single(file => file.Title == title);

    [TestCase("Status bar", "gamepacks/wolf3d/statusbar.yaml", true)]
    [TestCase("Status bar", "gamepacks/wolf3d/statusbar-fullscreen.yaml", true)]
    [TestCase("Status bar", "gamepacks/blake/statusbar.yaml", false)]
    [TestCase("Language strings", "language/en-us.yaml", true)]
    [TestCase("Language strings", "gamepacks/wolf3d/language/en-us.yaml", true)]
    [TestCase("Language strings", "gamepacks/planetstrike/language/en-us.yaml", false)]
    [TestCase("Menus", "menudefs/main-menu.yaml", true)]
    [TestCase("Sounds", "sounds/sound-seq.yaml", true)]
    [TestCase("Sounds", "gamepacks/wolf3d/sound-seq.yaml", true)]
    [TestCase("Colors", "gamepacks/wolf3d/colors.yaml", true)]
    [TestCase("Colors", "gamepacks/wolf3d/translations.yaml", false)]
    [TestCase("Movies", "gamepacks/blake/movies.yaml", false)]
    public void A_Kind_With_No_Page_Matches_The_Running_Games_Files(string title, string loadedPath, bool matches)
    {
        // Act / Assert (the game is Wolf3D: only its pack's files, and the shared ones, are its)
        Assert.That(Unpaged(title).Matches(loadedPath, ["wolf3d"]), Is.EqualTo(matches));
    }

    [Test]
    public void A_Kind_With_No_Page_Matches_The_Files_Of_The_Packs_A_Game_Is_Built_On()
    {
        // Act / Assert: the Spear demo reads Spear's and Wolf3D's
        Assert.That(Unpaged("HUD messages").Matches("gamepacks/wolf3d/hud-messages.yaml", ["spear-demo", "spear", "wolf3d"]), Is.True);
        Assert.That(Unpaged("HUD messages").Matches("gamepacks/blake/hud-messages.yaml", ["spear-demo", "spear", "wolf3d"]), Is.False);
    }

    [Test]
    public void A_Mods_File_Of_A_Kind_With_No_Page_Matches_As_It_Loads()
    {
        // Arrange: a mod keeps statusbar.yaml at its root, language/ beside it
        var statusBar = PFWolf.Editor.Definitions.YamlFileTypes.LoadedPath("statusbar.yaml", isMod: true, "wolf3d");
        var language = PFWolf.Editor.Definitions.YamlFileTypes.LoadedPath("language/en-us.yaml", isMod: true, "wolf3d");

        // Act / Assert
        Assert.That(Unpaged("Status bar").Matches(statusBar, ["wolf3d"]), Is.True);
        Assert.That(Unpaged("Language strings").Matches(language, ["wolf3d"]), Is.True);
    }

    [Test]
    public void Every_File_The_Game_Reads_With_No_Page_Has_A_Row()
    {
        // Arrange: what YAML files describes each pfwolf.pk3 file as, for those with no definitions kind
        string[] paths =
        [
            "gamepacks/wolf3d/alias.yaml", "gamepacks/wolf3d/raw-data-map.yaml", "gamepacks/wolf3d/colors.yaml",
            "gamepacks/wolf3d/hud-messages.yaml", "gamepacks/wolf3d/translations.yaml", "gamepacks/wolf3d/statusbar.yaml",
            "gamepacks/wolf3d/statusbar-fullscreen.yaml", "gamepacks/wolf3d/sound-seq.yaml", "gamepacks/wolf3d/intermission.yaml",
            "gamepacks/wolf3d/movies.yaml", "gamepacks/wolf3d/language/en-us.yaml", "language/en-us.yaml", "menudefs/main-menu.yaml",
            "sounds/sound-seq.yaml",
        ];

        // Assert
        foreach (var path in paths)
        {
            Assert.That(PFWolf.Editor.Definitions.YamlFileTypes.Describe(path, isMod: false), Is.Not.Null, path);
            Assert.That(PFWolf.Editor.Definitions.YamlFileTypes.KindOf(path, isMod: false), Is.Null, path);
            Assert.That(UnpagedFile.All.Count(file => file.Matches(path, ["wolf3d"])), Is.EqualTo(1), path);
        }
    }

    [Test]
    public void Go_To_Finds_Pages_By_Name_Best_First()
    {
        // Arrange
        var definitions = new DefinitionsViewModel();

        // Act
        definitions.GoToText = "sca";

        // Assert (no game: no entries)
        Assert.That(definitions.IsGoingTo, Is.True);
        Assert.That(definitions.GoToResults.Select(result => result.Title), Is.EqualTo(new[] { "Sprite scales" }));
        Assert.That(definitions.GoToResults[0].Detail, Is.EqualTo("Pictures"));
        Assert.That(definitions.SelectedResult, Is.SameAs(definitions.GoToResults[0]));
        Assert.That(definitions.GoToCountText, Is.EqualTo("1 found"));

        // Act
        definitions.GoToText = "a";

        // Assert
        var titles = definitions.GoToResults.Select(result => result.Title).ToList();
        Assert.That(titles.IndexOf("Actors"), Is.LessThan(titles.IndexOf("Game packs")));
    }

    [Test]
    public void Go_To_Leaves_Out_Pages_The_Game_Does_Not_List()
    {
        // Arrange (no game: no elevator, and no files of the kinds with no page)
        var definitions = new DefinitionsViewModel();

        // Act
        definitions.GoToText = "elevator";

        // Assert
        Assert.That(definitions.GoToResults, Is.Empty);
        Assert.That(definitions.GoToCountText, Is.EqualTo("Nothing found"));
    }

    [Test]
    public void Every_Word_Typed_Has_To_Be_There()
    {
        // Arrange
        var definitions = new DefinitionsViewModel();

        // Act
        definitions.GoToText = "map  defin";

        // Assert
        Assert.That(definitions.GoToResults.Select(result => result.Title), Is.EqualTo(new[] { "Map definitions" }));
    }

    [Test]
    public void Going_To_A_Page_Shows_It_And_Empties_Go_To()
    {
        // Arrange
        var definitions = new DefinitionsViewModel();
        definitions.GoToText = "a";
        definitions.MoveGoToSelection(1);
        var picked = definitions.SelectedResult!;

        // Act
        definitions.GoToCommand.Execute(null);

        // Assert
        Assert.That(definitions.SelectedPage, Is.SameAs(picked.Page));
        Assert.That(definitions.GoToText, Is.Empty);
        Assert.That(definitions.IsGoingTo, Is.False);
        Assert.That(definitions.GoToResults, Is.Empty);
    }

    [Test]
    public void The_Arrows_Stop_At_The_Ends_Of_What_Is_Found()
    {
        // Arrange
        var definitions = new DefinitionsViewModel();
        definitions.GoToText = "a";

        // Act / Assert
        definitions.MoveGoToSelection(-1);
        Assert.That(definitions.SelectedResult, Is.SameAs(definitions.GoToResults[0]));
        definitions.MoveGoToSelection(1000);
        Assert.That(definitions.SelectedResult, Is.SameAs(definitions.GoToResults[^1]));
    }

    [Test]
    public void Showing_An_Entry_Shows_Its_Kinds_Page()
    {
        // Arrange
        var definitions = new DefinitionsViewModel();

        // Act (no game is loaded, so there's no entry: the page is shown all the same)
        definitions.ShowEntry(DefinitionKind.Graphics, ["FACE1"]);

        // Assert
        Assert.That(definitions.SelectedPage, Is.SameAs(definitions.PageOf(DefinitionKind.Graphics)));
    }
}
