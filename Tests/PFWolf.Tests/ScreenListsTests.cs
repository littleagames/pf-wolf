using Row = PFWolf.Ui.CustomizeControlsScreen.CustomRow;
using Kind = PFWolf.Ui.CustomizeControlsScreen.CustomRowKind;

namespace PFWolf.Tests;

public class CustomizeControlsTests
{
    // Header, two controls, a blank, a header, a control, and the reset row
    private static readonly List<Row> Rows =
    [
        new(Kind.Header, "Movement"),
        new(Kind.Control, "Forward"),
        new(Kind.Control, "Back"),
        new(Kind.Blank, ""),
        new(Kind.Header, "Weapons"),
        new(Kind.Control, "Fire"),
        new(Kind.Reset, "Reset to defaults"),
    ];

    [TestCase(-1, 1, 1)]        // the first that can be picked
    [TestCase(1, 1, 2)]
    [TestCase(2, 1, 5)]         // over the blank and the header
    [TestCase(5, -1, 2)]
    [TestCase(6, 1, 1)]         // round from the reset row to the top
    [TestCase(1, -1, 6)]        // and back
    public void NextCustomRow_Skips_What_Cant_Be_Picked(int from, int step, int expected)
    {
        Assert.That(CustomizeControlsScreen.NextCustomRow(Rows, from, step), Is.EqualTo(expected));
    }

    [TestCase(6, 1, 6)]         // a page down from the last stays
    [TestCase(1, -1, 1)]
    public void Without_Wrapping_It_Stops_At_The_Ends(int from, int step, int expected)
    {
        Assert.That(CustomizeControlsScreen.NextCustomRow(Rows, from, step, wrap: false), Is.EqualTo(expected));
    }

    [Test]
    public void With_Nothing_To_Pick_There_Is_No_Row()
    {
        Assert.That(CustomizeControlsScreen.NextCustomRow([new(Kind.Header, "Only a header")], -1, 1), Is.EqualTo(-1));
    }

    [Test]
    public void Rows_Are_Placed_From_The_Top_Of_The_Scroll()
    {
        Assert.That(CustomizeControlsScreen.CustomRowY(5, 3) - CustomizeControlsScreen.CustomRowY(3, 3), Is.EqualTo(22));
    }
}

public class LoadSaveListTests
{
    private static SaveInfo Save(string name, string gamePack = "wolf3d") => new() { Name = name, GamePack = gamePack, Path = name + ".dat" };

    [Test]
    public void Names_Sort_As_A_Person_Would()
    {
        // Arrange
        List<string> names = ["test 10", "Test 2", "boss", "test 2b", "test 02", "Alpha"];

        // Act
        names.Sort(LoadSaveScreen.NaturalNameComparer.Instance);

        // Assert
        Assert.That(names, Is.EqualTo(new[] { "Alpha", "boss", "Test 2", "test 02", "test 2b", "test 10" }));
    }

    [Test]
    public void Only_This_Game_Packs_Saves_Unless_All_Are_Asked_For()
    {
        // Arrange
        List<SaveInfo> saves = [Save("a"), Save("b", "spear"), Save("c")];

        // Act / Assert
        Assert.That(LoadSaveScreen.SaveRows(saves, saving: false, allGames: false, byName: false, "wolf3d").Select(s => s!.Name),
            Is.EqualTo(new[] { "a", "c" }));
        Assert.That(LoadSaveScreen.SaveRows(saves, saving: false, allGames: true, byName: false, "WOLF3D"), Has.Count.EqualTo(3));
    }

    [Test]
    public void By_Name_Keeps_Newest_First_Within_A_Name()
    {
        // Arrange: newest first, as SaveFile.List gives them
        var newer = Save("same") with { Path = "newer.dat" };
        var older = Save("same") with { Path = "older.dat" };
        List<SaveInfo> saves = [Save("zed"), newer, older];

        // Act
        var rows = LoadSaveScreen.SaveRows(saves, saving: false, allGames: true, byName: true, "wolf3d");

        // Assert
        Assert.That(rows.Select(s => s!.Path), Is.EqualTo(new[] { "newer.dat", "older.dat", "zed.dat" }));
    }

    [Test]
    public void The_Save_Screen_Starts_With_A_New_Save_Row()
    {
        // Act
        var rows = LoadSaveScreen.SaveRows([Save("a")], saving: true, allGames: false, byName: false, "wolf3d");

        // Assert
        Assert.That(rows[0], Is.Null);
        Assert.That(rows[1]!.Name, Is.EqualTo("a"));
    }

    [Test]
    public void A_Two_Line_Skill_Name_Goes_On_One_Line()
    {
        // Act / Assert: Blake Stone's skills are "Level n:" over the name
        Assert.That(LoadSaveScreen.SkillOnOneLine("Level 3:\nExpert Agent"), Is.EqualTo("Level 3: Expert Agent"));
        Assert.That(LoadSaveScreen.SkillLastLine("Level 3:\nExpert Agent"), Is.EqualTo("Expert Agent"));
        Assert.That(LoadSaveScreen.SkillOnOneLine("Bring 'em on!"), Is.EqualTo("Bring 'em on!"));
        Assert.That(LoadSaveScreen.SkillLastLine("Bring 'em on!"), Is.EqualTo("Bring 'em on!"));
    }

    [Test]
    public void Detail_Lines_Fill_In_Their_Placeholders()
    {
        // Arrange
        var values = new Dictionary<string, string> { ["time"] = "3:12", ["total"] = "41:05", ["score"] = "100" };

        // Act / Assert: an unknown one is left as it is
        Assert.That(LoadSaveScreen.DetailText("TIME {time} ({total}) {nope}", values), Is.EqualTo("TIME 3:12 (41:05) {nope}"));
    }
}

/// <summary>The menudefs' load-save layouts: Wolf3D has none (the code's defaults), Blake Stone's fits inside the LINC screen</summary>
public class LoadSaveLayoutTests
{
    [TestCase("load-game")]
    [TestCase("save-game")]
    public void Blakes_Layout_Fits_Inside_The_Linc_Screen(string menu)
    {
        // Arrange
        var root = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
        while (root != null && !Directory.Exists(Path.Combine(root.FullName, "pfwolf-pk3")))
            root = root.Parent;
        Assert.That(root, Is.Not.Null, "no pfwolf-pk3 folder above the tests");
        var yaml = File.ReadAllText(Path.Combine(root!.FullName, "pfwolf-pk3", "menudefs", "blake", menu + ".yaml"));
        var asset = PFWolf.Loaders.YamlDataEntryLoader.DeserializeQuietly<PFWolf.Assets.MenuAsset>(yaml);

        // Act
        var layout = asset!.LoadSave!;

        // Assert: the LINC screen's inside is x 34 to 287, y 28 to 171
        Assert.That(layout.Font, Is.EqualTo("BlakeLoadSave"));
        Assert.That(layout.ListX, Is.GreaterThanOrEqualTo(34));
        Assert.That(layout.PreviewX + layout.PreviewWidth, Is.LessThanOrEqualTo(288));
        Assert.That(layout.ListX + layout.EditWidth, Is.LessThanOrEqualTo(288));
        Assert.That(layout.RowY + layout.Rows * layout.RowHeight + 1, Is.LessThan(layout.HelpY));
        Assert.That(layout.HelpY + 7, Is.LessThanOrEqualTo(171));
        Assert.That(layout.Details, Has.Count.EqualTo(6));
    }

    // A game with no disk pictures: the Loading/Saving box fits its text, centred where the disk's box is
    [Test]
    public void ProgressBoxWithoutADiskFitsTheText()
    {
        var (x, y, w, h, textX, textY) = LoadSaveScreen.TextOnlyBox(80, 13);

        Assert.That((w, h), Is.EqualTo((94, 21)));
        Assert.That((textX - x, textY - y), Is.EqualTo((7, 4)));
        Assert.That(x + w / 2, Is.EqualTo(LoadSaveScreen.LsaX + LoadSaveScreen.LsaW / 2).Within(1));
        Assert.That(y + h / 2, Is.EqualTo(LoadSaveScreen.LsaY + LoadSaveScreen.LsaH / 2).Within(1));
    }
}
