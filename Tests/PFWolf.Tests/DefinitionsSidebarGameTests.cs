using System.Diagnostics;
using PFWolf.Editor.Data;
using PFWolf.Editor.Definitions;
using PFWolf.Editor.ViewModels;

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
        Assert.That(Unpaged(definitions, "Status bar").IsShown, Is.True);
        Assert.That(Unpaged(definitions, "Menus").IsShown, Is.True);
        Assert.That(Unpaged(definitions, "Movies").IsShown, Is.False);
        Assert.That(definitions.FileOf(Unpaged(definitions, "Status bar").File!)?.EntryPath, Is.EqualTo("gamepacks/wolf3d/statusbar.yaml"));
        Assert.That(definitions.FileOf(Unpaged(definitions, "Colors").File!)?.EntryPath, Is.EqualTo("gamepacks/wolf3d/colors.yaml"));
    }

    [Test]
    public void Blake_Stone_Lists_Its_Movies_And_Elevator()
    {
        // Act
        var definitions = Load("blake");

        // Assert
        Assert.That(Unpaged(definitions, "Movies").IsShown, Is.True);
        Assert.That(definitions.PageOf(DefinitionKind.Elevator).IsShown, Is.True);
        Assert.That(definitions.FileOf(Unpaged(definitions, "Movies").File!)?.EntryPath, Is.EqualTo("gamepacks/blake/movies.yaml"));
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
        Assert.That(clock.ElapsedMilliseconds, Is.LessThan(5000), "reading every kind for the first search");

        // Act
        definitions.GoToCommand.Execute(null);

        // Assert
        Assert.That(definitions.SelectedPage.Kind, Is.EqualTo(DefinitionKind.Actors));
        Assert.That(definitions.Actors.SelectedItem?.Name, Is.EqualTo("Guard"));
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
