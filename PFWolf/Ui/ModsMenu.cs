using PFWolf.Configuration;
using PFWolf.Extensions;
using PFWolf.Fonts;
using PFWolf.Loaders;
using PFWolf.Menus;

namespace PFWolf.Ui;

/// <summary>
/// The Mods screen: a CheckBox for each pk3, zip and folder in the mods folder, in a list that
/// scrolls (the menudef's visible-rows), with the highlighted one's description under it, and all
/// there is to say about it on a page of its own (F1 or Y, ModDetailsPage). The ones switched on
/// are saved to mods.cfg on the way out, and as they only load when the game starts, it offers to
/// restart. Tab (or X) opens the mod catalog (ModCatalog) in a browser, and with no mods to
/// switch on it offers to.
/// </summary>
internal sealed class ModsMenu(GameEngineManager engine, AssetManager assets, InputManager input, AudioManager audio, VideoManager video,
    MenuDrawing draw, MenuLoop loop, MenuInput menuInput, MenuDefs defs, UiText ui, GameSession session)
{
    /// <summary>A row of the Mods menu: a mod in mods.cfg or the mods folder</summary>
    internal sealed class ModMenuEntry(string fullPath, ModSource? mod, bool on, bool loadable)
    {
        public string FullPath { get; } = fullPath;

        /// <summary>Null when it can't be read</summary>
        public ModSource? Mod { get; } = mod;

        public bool On { get; set; } = on;

        /// <summary>Whether it can be switched on here: it's readable and made for the running game</summary>
        public bool Loadable { get; } = loadable;

        public string Text => Mod == null
            ? Path.GetFileName(FullPath)
            : string.IsNullOrWhiteSpace(Mod.Info.Version) ? Mod.DisplayName : $"{Mod.DisplayName} {Mod.Info.Version}";
    }

    // The menudef's component that says which key opens the catalog: left out when there's none
    internal const string CatalogHintId = "catalog-hint";

    // The one that says which key opens the details page: left out with no mods to show
    internal const string DetailsHintId = "details-hint";

    // The menudef's component that says which mod of how many the cursor's on ("4 of 52")
    internal const string PositionId = "position";

    // Where the scroll marks go, unless the menudef's scroll-marks says: the window's right edge,
    // or past a highlight bar's
    private const int ScrollMarkX = 300, BarScrollMarkGap = 38;
    // Room the scroll marks' "N more" takes, left of them, and what the arrows take without it
    private const int ScrollMarkRoom = 38, ScrollArrowRoom = 8;

    private readonly ModDetailsPage details = new(assets, input, audio, video, draw, loop, menuInput, defs, ui);

    private List<ModMenuEntry> modMenuEntries = [];
    internal ControlPanelItem[] Items = [];
    internal ControlPanelMenuInfo Info = null!;

    /// <summary>The Mods screen, from the menu's Mods item (CP_Mods)</summary>
    internal int Run()
    {
        var language = assets.GetText("en-us");
        var configPath = engine.GetConfigFilePath(ModsConfig.FileName);
        modMenuEntries = LoadModMenuEntries(configPath, out var missingConfigLines);
        var before = ModsSwitchedOn();

        // Nothing to switch on: say so, and offer the catalog
        if (!modMenuEntries.Any(entry => entry.Loadable))
        {
            var none = (modMenuEntries.Count == 0 ? "$STR_MODS_NONE" : "$STR_MODS_NONEFORGAME").ToLanguageText(language);
            defs.DrawMenuComponents("mods", CatalogHintId, PositionId, DetailsHintId);
            if (ModCatalog.Url == null)
            {
                draw.Message(none);
                draw.MenuFadeIn();
                input.ClearKeysDown();
                input.Ack();
            }
            else
            {
                draw.MenuFadeIn();
                if (loop.Confirm($"{none}\n\n{"$STR_MODS_FINDONLINE".ToLanguageText(language)}") != 0)
                    OpenCatalog();
            }
            draw.MenuFadeOut();
            return 0;
        }

        (Items, Info) = defs.LoadMenu("mods");
        Info.CurPos = (short)Math.Max(0, Array.FindIndex(Items, item => item.Active != 0));
        DrawModsMenu();
        draw.MenuFadeIn();
        menuInput.WaitKeyUp();

        // Tab, or the middle mouse button or X, opens the catalog (as Tab/X sorts the load and save lists)
        // and F1, or Y, the details page
        bool findOnline = false, showDetails = false;
        bool OwnKeys(ControlInfo ci)
        {
            findOnline = ModCatalog.Url != null && (ci.Button2 || input.IsKeyDown(ScanCodes.Tab));
            showDetails = !findOnline && (ci.Button3 || input.IsKeyDown(ScanCodes.F1));
            return findOnline || showDetails;
        }

        int which;
        do
        {
            which = loop.HandleMenu(Info, Items, MovedTo, keys: OwnKeys);
            if (which == -1)
                break;

            if (which == -2)    // scrolled, or one of its own keys
            {
                if (findOnline)
                {
                    findOnline = false;
                    loop.ShootSnd();
                    OpenCatalog();
                }
                else if (showDetails && Items[Info.CurPos].Data is ModMenuEntry about)
                {
                    showDetails = false;
                    loop.ShootSnd();
                    details.Run(about);
                }
                DrawModsMenu();
            }
            else if (Items[which].Data is ModMenuEntry entry)
            {
                entry.On = !entry.On;
                DrawModsMenu();
                loop.ShootSnd();
            }
        }
        while (true);

        var after = ModsSwitchedOn();
        if (!after.SequenceEqual(before, StringComparer.OrdinalIgnoreCase))
        {
            // Mods mods.cfg names that aren't there now are kept, for when they're put back
            if (!ModsConfig.Write(configPath, after.Concat(missingConfigLines)))
            {
                draw.Message("$STR_MODS_NOTSAVED".ToLanguageText(language));
                input.ClearKeysDown();
                input.Ack();
            }
            else if (loop.Confirm(session.InGame ? "$STR_MODS_RESTART_INGAME" : "$STR_MODS_RESTART") != 0)
            {
                audio.SetPaused(true);
                audio.StopAll();
                draw.MenuFadeOut();
                engine.Restart();
            }
        }

        draw.MenuFadeOut();
        return 0;
    }

    /// <summary>Whether a mod is readable and made for the running game</summary>
    private bool IsForGame(ModSource? mod) => mod != null && mod.IsForGamePack(engine.GamePackId, assets.BasePackIds);

    /// <summary>
    /// The mods mods.cfg switches on, in its order, then the rest of the mods folder by name.
    /// Lines naming mods that aren't there come back in <paramref name="missingConfigLines"/>.
    /// </summary>
    private List<ModMenuEntry> LoadModMenuEntries(string configPath, out List<string> missingConfigLines)
    {
        var entries = new List<ModMenuEntry>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var warnings = new List<string>(); // an unreadable mod shows as its file name, greyed out
        missingConfigLines = [];

        foreach (var line in ModsConfig.Read(configPath))
        {
            var fullPath = ModSource.ResolvePath(line);
            if (fullPath == null)
                missingConfigLines.Add(line);
            else if (seen.Add(fullPath))
            {
                var mod = ModSource.TryOpen(fullPath, warnings);
                entries.Add(new ModMenuEntry(fullPath, mod, on: true, IsForGame(mod)));
            }
        }

        foreach (var path in ModSource.FindInModsFolder())
        {
            var fullPath = Path.GetFullPath(path);
            if (seen.Add(fullPath))
            {
                var mod = ModSource.TryOpen(fullPath, warnings);
                entries.Add(new ModMenuEntry(fullPath, mod, on: false, IsForGame(mod)));
            }
        }

        return entries;
    }

    /// <summary>The switched-on mods as mods.cfg writes them, in order</summary>
    private List<string> ModsSwitchedOn()
        => modMenuEntries.Where(entry => entry.On).Select(entry => ModsConfig.ConfigName(entry.FullPath)).ToList();

    /// <summary>The Mods menu's rows, one per mod (its items-source); the menudef's visible-rows scrolls them</summary>
    internal ControlPanelItem[] BuildModsRows()
    {
        var menu = assets.GetMenu("mods");
        int nameWidth = menu == null ? 224 : ModNameWidth(menu, modMenuEntries.Count);
        var font = menu?.Font ?? UiFonts.MenuFont;
        var none = "$STR_MODS_NODESCRIPTION".ToLanguageText(assets.GetText("en-us"));
        return modMenuEntries
            .Select(entry => new ControlPanelItem((short)(entry.Loadable ? 1 : 0),
                TextWrap.Shorten(entry.Text, nameWidth, text => ui.TextWidth(text, font)), null, entry)
            {
                Description = string.IsNullOrWhiteSpace(entry.Mod?.Info.Description) ? none : entry.Mod.Info.Description,
            })
            .ToArray();
    }

    /// <summary>Where the scroll marks go: the window's right edge, or past a highlight bar's</summary>
    private static int MarkX(Assets.MenuCursorInfo? bar) => bar == null ? ScrollMarkX : bar.X + bar.Width + BarScrollMarkGap;

    /// <summary>
    /// How wide a mod's name can be: from the text's left edge to the window's right edge (less a
    /// margin) or a highlight bar's, and clear of the scroll marks when there are more mods than rows
    /// </summary>
    internal static int ModNameWidth(Menus.MenuMetadata menu, int count)
    {
        int left = (int)menu.Position.X + menu.Indent;
        int right = menu.Cursor is { } bar ? bar.X + bar.Width - 2 : ScrollMarkX - 4;
        if (menu.VisibleRows is int rows && count > rows)
            right = Math.Min(right, (menu.ScrollMarks?.X ?? MarkX(menu.Cursor)) - (menu.ScrollMarks?.Counts == false ? ScrollArrowRoom : ScrollMarkRoom));
        return Math.Max(right - left, 16);
    }

    /// <summary>
    /// Opens the mod catalog in the player's browser, and says so (in full screen it can open
    /// behind the game), or where it is when no browser could be started
    /// </summary>
    private void OpenCatalog()
    {
        var language = assets.GetText("en-us");
        var where = WebPage.ShortText(ModCatalog.Url!);
        draw.Message(WebPage.Open(ModCatalog.Url!)
            ? "$STR_MODS_CATALOG_OPENED".ToLanguageText(language)
            : $"{"$STR_MODS_CATALOG_NOBROWSER".ToLanguageText(language)}\n{where}");
        input.ClearKeysDown();
        input.Ack();
    }

    // The row the screen was last drawn for
    private int drawnFor = -1;

    // The cursor's on another mod: the whole screen again, as "4 of 52" has no box of its own to
    // clear and there may be a backdrop behind it
    private void MovedTo(int which)
    {
        if (which == drawnFor || which < 0 || which >= Items.Length)
            return;
        Info.CurPos = (short)which;
        DrawModsMenu(update: false);    // the menu loop shows it
    }

    private void DrawModsMenu(bool update = true)
    {
        drawnFor = Info.CurPos;
        string[] leaveOut = ModCatalog.Url == null ? [PositionId, CatalogHintId] : [PositionId];
        defs.DrawMenuComponents("mods", leaveOut);
        defs.DrawComponent<Label>("mods", PositionId, label => label with
        {
            Text = label.Text.ToLanguageText(assets.GetText("en-us"))
                .Replace("{NUMBER}", (Info.CurPos + 1).ToString()).Replace("{COUNT}", Items.Length.ToString()),
        });
        draw.DrawMenu(Info, Items);
        for (var i = 0; i < Items.Length; i++)
        {
            if (Items[i].Data is ModMenuEntry entry)
            {
                Items[i].CheckBox = entry.On;   // for a highlight bar to draw it again
                draw.DrawMenuCheckbox(Info, i, entry.On);
            }
        }
        draw.DrawMenuScrollMarks(Info, Items, Info.ScrollMarkX ?? MarkX(Info.Cursor));
        if (Info.Cursor != null)
            draw.DrawMenuBar(Info, Items, Info.CurPos, true);
        else
            draw.DrawMenuGun(Info);
        draw.DrawDescription(Info, Items[Info.CurPos]);
        if (update)
            video.Update();
    }
}
