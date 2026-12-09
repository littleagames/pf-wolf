using PFWolf.Assets;
using PFWolf.Loaders;
using PFWolf.Ui;

namespace PFWolf.Tests;

/// <summary>
/// statusbar.yaml location loading-text and debug-text: Blake Stone's top bar says
/// "-- LOADING --" while a floor loads and "-- DEBUG MODE ENABLED --" in the floor name's place
/// with the debug keys on (bstone's ShadowPrintLocationText); Wolf3D's bar has no location.
/// </summary>
public class StatusBarLocationTextTests
{
    private static StatusBarAsset StatusBar(string pack, string release) =>
        new PfWolfPk3Loader([new DirectoryAssetSource(TestPaths.Pk3SourceFolder())], pack, release).Load<StatusBarAsset>($"{pack}/statusbar");

    [TestCase("blake", "blake-aog")]
    [TestCase("blake-shareware", "blake-shareware")]
    [TestCase("planetstrike", "blake-ps")]
    [Category("Content")]
    public void Blakes_Top_Bar_Has_Bstones_Texts(string pack, string release)
    {
        var location = StatusBar(pack, release).Get("location")!;

        Assert.That(location.LoadingText, Is.EqualTo("-- LOADING --"));
        Assert.That(location.DebugText, Is.EqualTo("-- DEBUG MODE ENABLED --"));
    }

    [TestCase("wolf3d", "wolf3d")]
    [TestCase("spear", "spear")]
    [Category("Content")]
    public void Wolf3Ds_Bar_Has_No_Location(string pack, string release) =>
        Assert.That(StatusBar(pack, release).Get("location"), Is.Null);

    [Test]
    public void The_Debug_Text_Takes_The_Names_Place_Only_With_The_Debug_Keys_On()
    {
        var location = new StatusBarElement { DebugText = "-- DEBUG MODE ENABLED --" };

        Assert.That(StatusBarDrawing.LocationShown(location, debugKeys: true), Is.EqualTo("-- DEBUG MODE ENABLED --"));
        Assert.That(StatusBarDrawing.LocationShown(location, debugKeys: false), Is.Null);
        Assert.That(StatusBarDrawing.LocationShown(new StatusBarElement(), debugKeys: true), Is.Null);
    }
}
