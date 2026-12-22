using PFWolf.Extensions;
using PFWolf.Menus;

namespace PFWolf.Ui;

/// <summary>
/// Options' About PFWolf screen (menudefs/about): who makes the engine and which build it is, and
/// items that open their website and the page for reporting problems in the player's browser, and
/// whether the main menu says when a newer version is out (UpdateNotice)
/// </summary>
internal sealed class AboutScreen(AssetManager assets, InputManager input, VideoManager video, GraphicManager graphics,
    MenuDrawing draw, MenuLoop loop, MenuInput menuInput, MenuDefs defs, Func<UpdateNotice> updates)
{
    /// <summary>The menudef's Label that the running build's version is put after</summary>
    internal const string VersionId = "version";

    /// <summary>Each menu item's page, by its menudefs id: its address's name in PFWolf.csproj</summary>
    internal static readonly (string Id, string Page)[] ItemPages = [("website", "Website"), ("issues", "Issues")];

    /// <summary>The menudef's toggle for looking for a newer version</summary>
    internal const string UpdatesId = "updates";

    internal int Run()
    {
        var (items, info) = defs.LoadMenu("about");
        if (!updates().Applies)
            MenuDefs.FindMenuItem(items, UpdatesId)?.Active = 0;
        Draw(info, items);
        draw.MenuFadeIn();
        menuInput.WaitKeyUp();

        int which;
        while ((which = loop.HandleMenu(info, items, null)) != -1)
        {
            var id = MenuDefs.SelectedId(items, which);
            if (ItemPages.FirstOrDefault(item => item.Id == id).Page is { } page && WebPage.Address(page) is { } url)
            {
                loop.ShootSnd();
                Open(url);
            }
            else if (id == UpdatesId)
            {
                updates().Enabled = !updates().Enabled;
                Draw(info, items);
                loop.ShootSnd();
                continue;
            }
            // After a message, a scroll, or a mod's own item with a screen of its own
            Draw(info, items);
            draw.MenuFadeIn();
            menuInput.WaitKeyUp();
        }

        draw.MenuFadeOut();
        return 0;
    }

    // Opens the page and says so (in full screen it can open behind the game), or where it is
    // when no browser could be started
    internal void Open(string url)
    {
        var language = assets.GetText("en-us");
        draw.Message(WebPage.Open(url)
            ? "$STR_ABOUT_OPENED".ToLanguageText(language)
            : $"{"$STR_ABOUT_NOBROWSER".ToLanguageText(language)}\n{WebPage.ShortText(url)}");
        input.ClearKeysDown();
        input.Ack();
    }

    private void Draw(ControlPanelMenuInfo info, ControlPanelItem[] items)
    {
        defs.DrawMenuComponents("about", VersionId);
        var language = assets.GetText("en-us");
        if (assets.GetMenu("about")?.Components.OfType<Label>().FirstOrDefault(label => label.Id == VersionId) is { } version)
            graphics.Menus.DrawLabel(version with { Text = $"{version.Text.ToLanguageText(language)} v{GameEngineManager.EngineVersion}" }, text => text);
        draw.DrawMenu(info, items);
        draw.DrawMenuCheckbox(info, items, UpdatesId, updates().Applies && updates().Enabled);
        draw.DrawMenuGun(info);
        video.Update();
    }
}
