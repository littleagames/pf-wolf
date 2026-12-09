using PFWolf.Assets;
using PFWolf.Loaders;
using PFWolf.Menus;
using PFWolf.Ui;

namespace PFWolf.Tests;

/// <summary>
/// Blake Stone's level flow and UI as data: the pause key's message box (game-info pause), the
/// main menu's help item F1 runs (menudefs `help`), and no Change View for F5. Wolf3D's stay as
/// they were.
/// </summary>
[Category("Content")]
public class BlakeLevelFlowContentTests
{
    private static PfWolfPk3Loader Load(string pack, string release) =>
        new([new DirectoryAssetSource(TestPaths.Pk3SourceFolder())], pack, release);

    [TestCase("blake", "blake-aog")]
    [TestCase("planetstrike", "blake-ps")]
    public void Blake_Pauses_With_bstones_Message_Box_And_Its_Sounds_Paused(string pack, string release)
    {
        var pause = Load(pack, release).Load<GameInfoAsset>($"{pack}/game-info").Pause;

        Assert.That(pause, Is.Not.Null);
        Assert.That(pause!.Message, Does.Contain("Game Paused").And.Contain("Press any key to resume."));
        Assert.That(pause.Font, Is.EqualTo(4));
        Assert.That(pause.Sounds, Is.True);
    }

    // bstone's MenuFadeOut: VGA 44,0,0 for Aliens of Gold, 40,44,44 for Planet Strike (6-bit x 255 / 63)
    [TestCase("blake", "blake-aog", "#B20000")]
    [TestCase("blake-shareware", "blake-shareware", "#B20000")]
    [TestCase("planetstrike", "blake-ps", "#A2B2B2")]
    [TestCase("wolf3d", "wolf3d", "#AE0000")]
    [TestCase("spear", "spear", "#0000CE")]
    public void The_Menu_Fades_To_The_Games_Own_Color(string pack, string release, string color) =>
        Assert.That(Load(pack, release).Load<GameInfoAsset>($"{pack}/game-info").MenuFadeColor, Is.EqualTo(color));

    [TestCase("wolf3d", "wolf3d")]
    [TestCase("spear", "spear")]
    public void Wolf3D_Keeps_Its_Paused_Picture(string pack, string release) =>
        Assert.That(Load(pack, release).Load<GameInfoAsset>($"{pack}/game-info").Pause, Is.Null);

    [TestCase("blake", "blake-aog", "blake/main-menu", "instructions")]
    [TestCase("wolf3d", "wolf3d-apogee", "main-menu", "readthis")]
    public void The_Main_Menus_Help_Item_Is_Marked(string pack, string release, string menu, string id)
    {
        var items = Load(pack, release).Load<MenuAsset>(menu).MenuItems!;

        Assert.That(items.Where(item => item.Help).Select(item => item.Id), Is.EqualTo(new[] { id }));
    }

    [Test]
    public void F1_Finds_The_Help_Item_Whatever_Its_Id()
    {
        // Arrange: a menu whose help item isn't called readthis
        var menu = new MenuMetadata
        {
            MenuItems = [new MenuSwitcher { Id = "newgame", Text = "New" }, new MenuSwitcher { Id = "instructions", Text = "Help", Help = true }],
        };

        // Act
        var rows = MenuRows.FromItems(menu, _ => true, text => text, _ => null);

        // Assert
        Assert.That(MenuDefs.FindHelpItem(rows)?.Id, Is.EqualTo("instructions"));
        Assert.That(MenuDefs.FindHelpItem(rows[..1]), Is.Null);
    }

    [TestCase("blake", "blake-aog", "blake/options", false)]
    [TestCase("wolf3d", "wolf3d", "options", true)]
    public void Only_Wolf3Ds_Options_Have_Change_View_For_F5(string pack, string release, string menu, bool changeView) =>
        Assert.That(Load(pack, release).Load<MenuAsset>(menu).MenuItems!.Any(item => item.Id == "changeview"), Is.EqualTo(changeView));
}
