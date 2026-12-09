using PFWolf.Assets;
using PFWolf.Loaders;
using PFWolf.Menus;

namespace PFWolf.Tests;

/// <summary>
/// Menu item descriptions (menudefs item `description`, menu `description-line`): Blake Stone's
/// Game Switches say what the highlighted switch does under the list (bstone's
/// DrawSwitchDescription), any pack's menus can; Wolf3D's have none.
/// </summary>
public class MenuDescriptionTests
{
    private static MenuMetadata Menu(string pack, string release, string name) =>
        MenuMetadata.BuildFromAsset(new PfWolfPk3Loader([new DirectoryAssetSource(TestPaths.Pk3SourceFolder())], pack, release)
            .Load<MenuAsset>(name), _ => { })!;

    [TestCase("blake", "blake-aog", "blake/game-options", 143)]
    [TestCase("planetstrike", "blake-ps", "planetstrike/game-options", 134)]
    [Category("Content")]
    public void Blakes_Switches_Each_Say_What_They_Do_Under_The_List(string pack, string release, string name, int lineY)
    {
        // Act
        var menu = Menu(pack, release, name);
        var rows = MenuRows.FromItems(menu, _ => true, text => text, _ => null);
        var (info, _) = MenuRows.Layout(name, menu, rows, 0, false, _ => { });

        // Assert: bstone's four as bstone words them, each switch one, and the line under the rows shown
        Assert.That(info.DescriptionLine, Is.Not.Null);
        Assert.That(info.DescriptionLine!.Y, Is.EqualTo(lineY));
        Assert.That(rows.Select(row => row.Description), Has.None.Null);
        Assert.That(rows.Take(4).Select(row => row.Description), Is.EqualTo(new[]
        {
            "TOGGLES LIGHT SOURCING IN HALLWAYS", "TOGGLES DETAILED ATTACKER INFO", "TOGGLES CEILING MAPPING", "TOGGLES FLOOR MAPPING",
        }));
        Assert.That(info.RowY(info.VisibleRows - 1) + info.RowHeight, Is.LessThanOrEqualTo(lineY), "the last row shown ends above the line");
    }

    [Test]
    [Category("Content")]
    public void Wolf3Ds_Game_Options_Have_No_Description_Line()
    {
        var menu = Menu("wolf3d", "wolf3d", "game-options");
        Assert.That(menu.DescriptionLine, Is.Null);
        Assert.That(menu.MenuItems.Select(item => item.Description), Has.All.Null);
    }

    [Test]
    public void A_Description_Is_Translated_And_Drawn_As_A_Centered_Label()
    {
        // Arrange
        var menu = new MenuMetadata
        {
            MenuItems = [new ToggleMenuItem { Id = "a", Text = "A", Description = "$DESC" }, new ToggleMenuItem { Id = "b", Text = "B" }],
        };
        var line = new MenuDescriptionLine { X = 47, Y = 143, Width = 236, Font = "BlakeSmall", Color = "83", ShadowColor = "1", Background = "MENUBACK" };

        // Act
        var rows = MenuRows.FromItems(menu, _ => true, text => text == "$DESC" ? "DOES A" : text, _ => null);
        var label = MenuPainter.DescriptionLabel(line, "SmallFont", rows[0].Description!);

        // Assert
        Assert.That(rows.Select(row => row.Description), Is.EqualTo(new[] { "DOES A", null }));
        Assert.That(label is { Text: "DOES A", X: 47, Y: 143, Width: 236, Font: "BlakeSmall", Color: "83", ShadowColor: "1", Shadow: true });
        Assert.That(label.HorizontalOrientation, Is.EqualTo(HorizontalOrientation.Center));
        Assert.That(MenuPainter.DescriptionLabel(line with { Font = null }, "SmallFont", "x").Font, Is.EqualTo("SmallFont"));
    }
}
