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
