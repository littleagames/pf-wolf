using PFWolf.Assets;
using PFWolf.Extensions;
using PFWolf.Fonts;
using PFWolf.Managers;

namespace PFWolf.Ui;

////////////////////////////////////////////////////////////////////
//
// LOAD / SAVE GAME SCREENS
//
// A scrolling list of the saves in the save folder on the left and, on the right, the
// highlighted one's picture and progress. The save screen's first row makes a new save.
// The list can be sorted by date or name, and shows this game pack's saves or everyone's.
//
////////////////////////////////////////////////////////////////////

/// <summary>What the load/save screen needs from the game</summary>
/// <param name="CurrentSave">The header a save of the game as it stands would have (for the new save row)</param>
/// <param name="CurrentThumbnail">A picture of the game as it stands</param>
/// <param name="ListSaves">Every readable save in the save folder, newest first</param>
/// <param name="NewSavePath">A path for a new save</param>
/// <param name="NewSaveName">What a new save is first named: the level's name</param>
/// <param name="HasOtherMods">Whether a save was made with other mods than are loaded now</param>
/// <param name="Load">Loads a save, the disk animating at (x, y); false (having said why) if it couldn't</param>
/// <param name="Save">Saves the game to a path with a name, the disk animating at (x, y); false if it couldn't</param>
/// <param name="Loaded">After a game is loaded from the screen: the menu starts it</param>
/// <param name="SaveFailed">Says a save couldn't be written</param>
/// <param name="ShowProgress">
/// A load or save in progress shown Blake Stone's way: a presenter message box script over a
/// black screen, with text on the top bar (PlayScreen.ShowProgressScreen)
/// </param>
internal sealed record LoadSaveHooks(Func<SaveInfo> CurrentSave, Func<SaveThumbnail?> CurrentThumbnail, Func<List<SaveInfo>> ListSaves,
    Func<string> NewSavePath, Func<string> NewSaveName, Func<SaveInfo, bool> HasOtherMods,
    Func<string, int, int, bool> Load, Func<string, string, int, int, bool> Save, Action Loaded, Action SaveFailed,
    Action<string, string?>? ShowProgress = null);

internal sealed class LoadSaveScreen(GameEngineManager engine, AssetManager assets, InputManager input, AudioManager audio, VideoManager video,
    GraphicManager graphics, MenuDrawing draw, MenuLoop loop, MenuInput menuInput, MenuDefs defs, UiText ui, LineInput lineInput, LoadSaveHooks hooks)
{
    // The layout, from menudefs/load-game or save-game's load-save (Wolf3D's when it has none),
    // inside the window there
    private MenuLoadSave layout = new();

    // The save last saved or loaded on these screens, which the load screen starts on
    internal SaveInfo? LastSaveGame;

    // How the list is shown; kept for the rest of the session
    private bool saveListByName;         // else newest first
    private bool saveListAllGames;       // else only this game pack's

    /// <summary>What the load/save screen is showing, redrawn whole after every change.</summary>
    internal sealed class LoadSaveState
    {
        public required bool Saving;
        // The rows; null is the save screen's "new save" row
        public List<SaveInfo?> Rows = [];
        public int Row, Top;
        // Pictures read so far, by path
        public readonly Dictionary<string, SaveThumbnail?> Thumbnails = [];
        // The game as it stands, for the new save row
        public SaveInfo? Current;
        public SaveThumbnail? CurrentThumbnail;

        public SaveInfo? Selected => Row < Rows.Count ? Rows[Row] : null;
    }

    /// <summary>Runs the load or save screen; 1 once a game has been loaded or saved.</summary>
    internal int Run(bool saving)
    {
        var language = assets.GetText("en-us");
        var state = new LoadSaveState { Saving = saving };
        layout = assets.GetMenu(MenuName(saving))?.LoadSave ?? new MenuLoadSave();
        if (saving)
        {
            state.Current = hooks.CurrentSave();
            state.CurrentThumbnail = hooks.CurrentThumbnail();
        }

        FillSaveRows(state, saving ? null : LastSaveGame?.Path);

        DrawLoadSaveScreen(state);
        draw.MenuFadeIn();
        menuInput.WaitKeyUp();

        int exit = 0;
        while (true)
        {
            menuInput.CheckPause();
            GameEngineManager.DelayMs(5);
            menuInput.ReadAnyControl(out var ci);

            //
            // MOVE AROUND
            //
            int moved = state.Row, last = state.Rows.Count - 1;
            if (input.IsKeyDown(ScanCodes.PgUp))
                moved = Math.Max(state.Row - (layout.Rows - 1), 0);
            else if (input.IsKeyDown(ScanCodes.PgDn))
                moved = Math.Min(state.Row + (layout.Rows - 1), last);
            else if (input.IsKeyDown(ScanCodes.Home))
                moved = 0;
            else if (input.IsKeyDown(ScanCodes.End))
                moved = last;
            else if (ci.Dir == Direction.North)
                moved = state.Row > 0 ? state.Row - 1 : last;
            else if (ci.Dir == Direction.South)
                moved = state.Row < last ? state.Row + 1 : 0;

            if (last >= 0 && moved != state.Row)
            {
                state.Row = moved;
                audio.Play("menu/move1");
                DrawLoadSaveScreen(state);
                menuInput.TicDelay(15);
                continue;
            }

            //
            // THIS GAME'S SAVES OR EVERYONE'S
            //
            if (ci.Dir is Direction.West or Direction.East)
            {
                saveListAllGames = !saveListAllGames;
                audio.Play("menu/move1");
                FillSaveRows(state, state.Selected?.Path);
                DrawLoadSaveScreen(state);
                while (ci.Dir != Direction.None)
                {
                    GameEngineManager.DelayMs(5);
                    menuInput.ReadAnyControl(out ci);
                }
                continue;
            }

            //
            // NEWEST FIRST OR BY NAME
            //
            if (ci.Button2 || input.IsKeyDown(ScanCodes.Tab))
            {
                saveListByName = !saveListByName;
                audio.Play("menu/move1");
                FillSaveRows(state, state.Selected?.Path);
                DrawLoadSaveScreen(state);
                while (input.IsKeyDown(ScanCodes.Tab))
                    input.ProcessEvents();
                menuInput.WaitKeyUp();
                continue;
            }

            //
            // DELETE A SAVE
            //
            if (state.Selected is { } doomed
                && (ci.Button3 || input.IsKeyDown(ScanCodes.Delete) || input.IsKeyDown(ScanCodes.BackSpace)))
            {
                if (loop.Confirm(string.Format("$STR_LS_DELETE".ToLanguageText(language), NameForConfirm(doomed.Name))) != 0)
                {
                    try
                    {
                        File.Delete(doomed.Path);
                        if (LastSaveGame?.Path == doomed.Path)
                            LastSaveGame = null;
                    }
                    catch (Exception e) when (e is IOException or UnauthorizedAccessException)
                    {
                        Console.WriteLine($"Couldn't delete {doomed.Path}: {e.Message}");
                        draw.Message("The saved game couldn't\nbe deleted.");
                        input.ClearKeysDown();
                        input.Ack();
                    }
                    FillSaveRows(state, null);
                }

                input.ClearKeysDown();
                DrawLoadSaveScreen(state);
                continue;
            }

            //
            // LOAD OR SAVE
            //
            if (ci.Button0 || input.IsKeyDown(ScanCodes.Space) || input.IsKeyDown(ScanCodes.Enter))
            {
                menuInput.WaitKeyUp();
                bool done = saving ? SaveFromScreen(state) : LoadFromScreen(state);
                if (done)
                {
                    exit = 1;
                    break;
                }

                DrawLoadSaveScreen(state);
                continue;
            }

            //
            // DONE
            //
            if (ci.Button1 && !input.IsKeyDown(ScanCodes.Alt) || input.IsKeyDown(ScanCodes.Escape))
            {
                audio.Play("menu/escape");
                break;
            }
        }

        input.ClearKeysDown();
        menuInput.WaitKeyUp();
        draw.MenuFadeOut();
        return exit;
    }

    private static string MenuName(bool saving) => saving ? "save-game" : "load-game";

    /// <summary>The screen's text is in the layout's font (the small font), on the window's color</summary>
    private TextStyle LoadSaveStyle(string color, string? background = null) => new(layout.Font, color, background ?? layout.Background);

    /// <summary>Lists the saves as the screen is set to show them, keeping the cursor on <paramref name="select"/> if it's there.</summary>
    private void FillSaveRows(LoadSaveState state, string? select)
    {
        var rows = SaveRows(hooks.ListSaves(), state.Saving, saveListAllGames, saveListByName, engine.GamePackId);

        int found = select == null ? -1 : rows.FindIndex(s => s?.Path == select);
        state.Rows = rows;
        state.Row = found >= 0 ? found : Math.Clamp(state.Row, 0, Math.Max(rows.Count - 1, 0));
    }

    /// <summary>
    /// The rows for <paramref name="saves"/> (newest first): only <paramref name="gamePack"/>'s
    /// unless <paramref name="allGames"/>, by name if <paramref name="byName"/>, after a null
    /// row for a new save when <paramref name="saving"/>
    /// </summary>
    internal static List<SaveInfo?> SaveRows(IEnumerable<SaveInfo> saves, bool saving, bool allGames, bool byName, string gamePack)
    {
        if (!allGames)
            saves = saves.Where(s => string.Equals(s.GamePack, gamePack, StringComparison.OrdinalIgnoreCase));
        if (byName)
            saves = saves.OrderBy(s => s.Name, NaturalNameComparer.Instance);    // stable, so newest first within a name

        var rows = new List<SaveInfo?>();
        if (saving)
            rows.Add(null);
        rows.AddRange(saves);
        return rows;
    }

    /// <summary>A save's name cut to fit a Confirm box, which is in the large font and can't be wider than the screen.</summary>
    private string NameForConfirm(string name) => ui.FitText(name, 280, UiFonts.LargeFont);

    /// <summary>Names in the order a person would put them: "test 2" before "test 10".</summary>
    internal sealed class NaturalNameComparer : IComparer<string>
    {
        public static readonly NaturalNameComparer Instance = new();

        public int Compare(string? a, string? b)
        {
            a ??= "";
            b ??= "";
            int i = 0, j = 0;
            while (i < a.Length && j < b.Length)
            {
                if (char.IsAsciiDigit(a[i]) && char.IsAsciiDigit(b[j]))
                {
                    int si = i, sj = j;
                    while (i < a.Length && char.IsAsciiDigit(a[i])) i++;
                    while (j < b.Length && char.IsAsciiDigit(b[j])) j++;
                    var da = a.AsSpan(si, i - si).TrimStart('0');
                    var db = b.AsSpan(sj, j - sj).TrimStart('0');
                    int byNumber = da.Length != db.Length ? da.Length.CompareTo(db.Length) : da.SequenceCompareTo(db);
                    if (byNumber != 0)
                        return byNumber;
                    continue;
                }

                int byChar = string.Compare(a, i, b, j, 1, StringComparison.CurrentCultureIgnoreCase);
                if (byChar != 0)
                    return byChar;
                i++;
                j++;
            }
            return (a.Length - i).CompareTo(b.Length - j);
        }
    }

    private bool LoadFromScreen(LoadSaveState state)
    {
        if (state.Selected is not { } save)
            return false;

        loop.ShootSnd();
        var (diskX, diskY) = DrawLSAction(0);

        if (!hooks.Load(save.Path, diskX, diskY))
            return false;

        LastSaveGame = save;
        hooks.Loaded();
        loop.ShootSnd();
        return true;
    }

    private bool SaveFromScreen(LoadSaveState state)
    {
        var language = assets.GetText("en-us");
        var existing = state.Selected;

        //
        // OVERWRITE EXISTING SAVEGAME?
        //
        if (existing != null && loop.Confirm(string.Format("$STR_LS_OVERWRITE".ToLanguageText(language), NameForConfirm(existing.Name))) == 0)
            return false;

        loop.ShootSnd();

        // A new save starts out named for the level
        var name = existing?.Name ?? hooks.NewSaveName();
        if (name.Length > GameConstants.MaxGameName - 1)
            name = name[..(GameConstants.MaxGameName - 1)];

        DrawLoadSaveScreen(state, editing: true);
        int y = LoadSaveRowY(state.Row, state.Top);
        if (!lineInput.Run(layout.ListX + layout.TextX, y + layout.TextY, ref name, name, true, GameConstants.MaxGameName - 1,
                layout.EditWidth - 2 * layout.TextX - 2, LoadSaveStyle(layout.EditColor, layout.EditFill)))
        {
            audio.Play("menu/escape");
            return false;
        }

        var path = existing?.Path ?? hooks.NewSavePath();
        var (diskX, diskY) = DrawLSAction(1);
        if (!hooks.Save(path, name, diskX, diskY))
        {
            hooks.SaveFailed();
            return false;
        }

        LastSaveGame = SaveFile.ReadInfo(path);
        loop.ShootSnd();
        return true;
    }

    internal const int LsaX = 96;
    internal const int LsaY = 80;
    internal const int LsaW = 130;
    internal const int LsaH = 42;

    /// <summary>
    /// The "Loading..." or "Saving..." box, with the disk the save code animates; where the disk
    /// goes, or (0, 0) for none: a game with no disk pictures gets a box round just the text. With
    /// the layout's progress-message, Blake Stone's screen instead.
    /// </summary>
    internal (int DiskX, int DiskY) DrawLSAction(int which)
    {
        if (layout.ProgressMessage is { Length: > 0 } message && hooks.ShowProgress != null)
        {
            hooks.ShowProgress(message, layout.ProgressTopText);
            return (0, 0);
        }

        bool disk = graphics.HasPicture("c_diskloading1");
        DrawLSActionBox(which, disk);
        return disk ? (LsaX + 8, LsaY + 5) : (0, 0);
    }

    private void DrawLSActionBox(int which, bool disk)
    {
        var text = (which == 0 ? "$STR_LOADING" : "$STR_SAVING").ToLanguageText(assets.GetText("en-us")) + "...";
        var style = new TextStyle(UiFonts.LargeFont, "Black", "TEXTCOLOR");
        var (x, y, w, h, textX, textY) = (LsaX, LsaY, LsaW, LsaH, LsaX + 46, LsaY + 13);
        if (!disk)
        {
            ui.MeasureText(text, style.Font, out int textWidth, out int textHeight);
            (x, y, w, h, textX, textY) = TextOnlyBox(textWidth, textHeight);
        }

        draw.DrawWindow(x, y, w, h, "TEXTCOLOR");
        draw.DrawOutline(x, y, w, h, "Black", "HIGHLIGHT");
        if (disk)
            graphics.DrawPic("c_diskloading1", LsaX + 8, LsaY + 5);
        ui.TextAt(textX, textY, style).Print(text);

        video.Update();
    }

    /// <summary>The box with no disk: fitted round the text, its middle where the disk's box has its</summary>
    internal static (int X, int Y, int W, int H, int TextX, int TextY) TextOnlyBox(int textWidth, int textHeight)
    {
        const int marginX = 7, marginY = 4;
        int w = textWidth + 2 * marginX, h = textHeight + 2 * marginY;
        int x = LsaX + (LsaW - w) / 2, y = LsaY + (LsaH - h) / 2;
        return (x, y, w, h, x + marginX, y + marginY);
    }

    ////////////////////////
    //
    // DRAW THE SCREEN
    //

    /// <summary>A row's top</summary>
    private int LoadSaveRowY(int row, int top) => layout.RowY + (row - top) * layout.RowHeight;

    // The bottom of the list: where the rule above the help line goes
    private int ListBottom => layout.RowY + layout.Rows * layout.RowHeight + 4;

    private void HorizontalRule(int y) => video.HorizontalLine(layout.RuleX, layout.RuleX + layout.RuleWidth - 1, y, layout.RuleColor);

    private void DrawLoadSaveScreen(LoadSaveState state, bool editing = false)
    {
        var language = assets.GetText("en-us");

        defs.DrawMenuComponents(MenuName(state.Saving));

        //
        // HOW THE LIST IS SORTED, AND WHOSE SAVES IT SHOWS
        //
        var status = LoadSaveStyle(layout.StatusColor);
        ui.TextAt(layout.ListX + layout.TextX, layout.StatusY, status).Print((saveListByName ? "$STR_LS_SORTNAME" : "$STR_LS_SORTDATE").ToLanguageText(language));
        var filter = $"< {(saveListAllGames ? "$STR_LS_FILTERALL" : "$STR_LS_FILTERGAME").ToLanguageText(language)} >";
        ui.TextAt(layout.PreviewX + layout.PreviewWidth - 2 - ui.TextWidth(filter, status.Font), layout.StatusY, status).Print(filter);
        if (layout.Rules)
            HorizontalRule(layout.RowY - 2);

        //
        // THE LIST, SCROLLED SO THE CURSOR SHOWS
        //
        int rows = Math.Max(layout.Rows, 1);
        if (state.Row < state.Top)
            state.Top = state.Row;
        if (state.Row >= state.Top + rows)
            state.Top = state.Row - rows + 1;
        state.Top = Math.Clamp(state.Top, 0, Math.Max(0, state.Rows.Count - rows));

        // The cursor's row last, so its box's edges go over those its neighbours' boxes share with it
        for (int i = 0; i < rows && state.Top + i < state.Rows.Count; i++)
        {
            int r = state.Top + i;
            if (r != state.Row)
                DrawLoadSaveRow(state.Rows[r], LoadSaveRowY(r, state.Top), selected: false, editing: false);
        }
        if (state.Row < state.Rows.Count)
            DrawLoadSaveRow(state.Rows[state.Row], LoadSaveRowY(state.Row, state.Top), selected: true, editing: false);

        // With nothing to list there's nothing to preview either, so it says so across the window
        if (state.Rows.Count == 0)
        {
            var empty = ui.CenteredText(layout.ListX, layout.PreviewX + layout.PreviewWidth - layout.ListX + 1,
                layout.RowY + 1 + 4 * layout.RowHeight, LoadSaveStyle(layout.RowColor));
            empty.CPrint(ui.FitText("$STR_LS_NOSAVES".ToLanguageText(language), empty.Width, layout.Font));
            if (!saveListAllGames)
                empty.CPrint(ui.FitText("$STR_LS_TRYALL".ToLanguageText(language), empty.Width, layout.Font), LoadSaveStyle(layout.NewRowColor));
        }

        if (state.Top > 0)
            draw.DrawCustomArrow(layout.ArrowX, layout.RowY + 1, up: true);
        if (state.Top + rows < state.Rows.Count)
            draw.DrawCustomArrow(layout.ArrowX, ListBottom - 7, up: false);

        if (layout.Rules && state.Rows.Count > 0)
            video.Bar(layout.DividerX, layout.RowY - 1, 1, ListBottom - layout.RowY, layout.RuleColor);

        //
        // THE HIGHLIGHTED SAVE: ITS PICTURE AND PROGRESS
        //
        var info = state.Selected ?? state.Current;
        SaveThumbnail? thumbnail = null;
        if (state.Selected is { } save)
        {
            if (!state.Thumbnails.TryGetValue(save.Path, out thumbnail))
                state.Thumbnails[save.Path] = thumbnail = SaveFile.ReadThumbnail(save);
        }
        else
            thumbnail = state.CurrentThumbnail;

        if (info != null)
        {
            DrawSaveThumbnail(thumbnail);
            DrawSaveDetails(info, isNew: state.Selected == null);
        }

        // The name being typed goes over the preview, so it's drawn after it
        if (editing)
            DrawLoadSaveRow(state.Selected, LoadSaveRowY(state.Row, state.Top), selected: true, editing: true);

        //
        // WHICH KEYS DO WHAT
        //
        if (layout.Rules)
            HorizontalRule(layout.HelpY - 3);
        var help = (layout.Help ?? (state.Saving ? "$STR_LS_HELPSAVE" : "$STR_LS_HELPLOAD")).ToLanguageText(language);
        help = ui.FitText(help, layout.HelpWidth - 20, layout.Font);
        if (layout.HelpShadow != null)
            ui.CenteredText(layout.HelpX + 1, layout.HelpWidth, layout.HelpY + 1, LoadSaveStyle(layout.HelpShadow)).CPrint(help);
        ui.CenteredText(layout.HelpX, layout.HelpWidth, layout.HelpY, LoadSaveStyle(layout.HelpColor)).CPrint(help);

        video.Update();
    }

    /// <summary>A row: the save's name, or the new save row; the cursor's row is a lit box, and an edited row an empty field.</summary>
    private void DrawLoadSaveRow(SaveInfo? save, int y, bool selected, bool editing)
    {
        var language = assets.GetText("en-us");

        if (editing)
        {
            // Across the window, over the preview, so the name has room for all its letters
            DrawRowBox(y, layout.EditWidth, layout.EditFill, layout.EditColor, layout.EditColor);
            return;     // US_LineInput draws the name
        }

        TextStyle style;
        if (selected)
        {
            DrawRowBox(y, layout.ListWidth, layout.SelectedFill, layout.SelectedOutline, layout.SelectedOutlineBottom);
            style = LoadSaveStyle(layout.SelectedColor, layout.SelectedFill);
        }
        else
        {
            if (layout.RowBox is { } box)
                DrawRowBox(y, layout.ListWidth, null, box, box);
            style = LoadSaveStyle(save == null ? layout.NewRowColor : layout.RowColor);
        }

        ui.TextAt(layout.ListX + layout.TextX, y + layout.TextY, style)
            .Print(ui.FitText(save?.Name ?? "$STR_LS_NEWSAVE".ToLanguageText(language), layout.ListWidth - 2 * layout.TextX, style.Font));
    }

    /// <summary>
    /// A row's box, <paramref name="width"/> wide from the rows' left edge, filled unless
    /// <paramref name="fill"/> is null. Boxed rows (row-box) are each a row-height apart with their
    /// edges inside the width, so a row's bottom edge is the next row's top. Wolf3D's lit row is a
    /// row-height bar with its outline a pixel past its right and bottom (as its menus' boxes are).
    /// </summary>
    private void DrawRowBox(int y, int width, string? fill, string topLeft, string bottomRight)
    {
        // DrawOutline draws its right and bottom edges at x + w and y + h, as Wolf3D's does
        bool boxed = layout.RowBox != null;
        if (fill != null)
            video.Bar(layout.ListX, y, width, layout.RowHeight + (boxed ? 1 : 0), fill);
        draw.DrawOutline(layout.ListX, y, boxed ? width - 1 : width, layout.RowHeight, bottomRight, topLeft);
    }

    /// <summary>The picture, fitted inside its box keeping its shape.</summary>
    private void DrawSaveThumbnail(SaveThumbnail? thumbnail)
    {
        int boxW = layout.ThumbWidth, boxH = layout.ThumbHeight, boxY = layout.ThumbY;
        int boxX = layout.PreviewX + (layout.PreviewWidth - boxW) / 2;
        video.Bar(boxX, boxY, boxW, boxH, "Black");
        draw.DrawOutline(boxX - 1, boxY - 1, boxW + 2, boxH + 2, layout.ThumbOutline, layout.ThumbOutline);

        if (thumbnail == null)
        {
            int fontHeight = ui.FindFont(layout.Font)?.Height ?? 10;
            ui.CenteredText(boxX, boxW, boxY + boxH / 2 - fontHeight / 2, LoadSaveStyle(layout.ThumbOutline, "Black"))
                .CPrint(ui.FitText("$STR_LS_NOPICTURE".ToLanguageText(assets.GetText("en-us")), boxW, layout.Font));
            return;
        }

        int w = boxW, h = w * thumbnail.Height / thumbnail.Width;
        if (h > boxH)
        {
            h = boxH;
            w = h * thumbnail.Width / thumbnail.Height;
        }
        video.DrawThumbnail(thumbnail, boxX + (boxW - w) / 2, boxY + (boxH - h) / 2, w, h);
    }

    /// <summary>When it was saved, where, on what skill, and how far along.</summary>
    private void DrawSaveDetails(SaveInfo info, bool isNew)
    {
        var language = assets.GetText("en-us");
        string L(string key) => key.ToLanguageText(language);
        int width = layout.PreviewWidth - 4;

        string when = isNew ? L("$STR_LS_NEWSAVE")
            : info.Kind == SaveKind.Quick ? $"{L("$STR_LS_QUICK")}  {info.SavedAt.ToLocalTime():MM-dd HH:mm}"
            : info.Kind == SaveKind.Auto ? $"{L("$STR_LS_AUTO")}  {info.SavedAt.ToLocalTime():MM-dd HH:mm}"
            : $"{info.SavedAt.ToLocalTime():yyyy-MM-dd  HH:mm}";

        // As the intermission shows them; a level with none of something shows a dash
        static string Ratio(int count, int total) => total > 0 ? $"{count * 100 / total}%" : "-";

        // The skill with a note after it, cut short so the note always shows
        string WithNote(string text, string note)
        {
            note = $" ({note})";
            return ui.FitText(text, width - ui.TextWidth(note, layout.Font), layout.Font) + note;
        }

        // A save from another game pack says whose it is (it won't load here); one made with
        // other mods says so (it loads, with a warning). Blake Stone's skills are two lines
        // ("Level 3:" over "Expert Agent"), which go on one here, or just the last when that's too long.
        string skillName = SkillOnOneLine(info.SkillName);
        if (ui.TextWidth(skillName, layout.Font) > width)
            skillName = SkillLastLine(info.SkillName);
        string skill = !string.Equals(info.GamePack, engine.GamePackId, StringComparison.OrdinalIgnoreCase)
            ? WithNote(skillName, info.GamePack)
            : !isNew && hooks.HasOtherMods(info)
                ? WithNote(skillName, L("$STR_LS_OTHERMODSTAG"))
                : skillName;

        string time = SaveFile.FormatPlayTime(info.LevelTime), total = SaveFile.FormatPlayTime(info.PlayTime);
        string kills = Ratio(info.Kills, info.KillTotal), secrets = Ratio(info.Secrets, info.SecretTotal);
        string treasure = Ratio(info.Treasure, info.TreasureTotal), score = info.Score.ToString();

        List<(string Text, string Color, bool Wrap)> lines;
        if (layout.Details is { } details)
        {
            lines = [.. details.Select(d => (DetailText(L(d.Text), new Dictionary<string, string>
            {
                ["when"] = when, ["map"] = info.MapName, ["skill"] = skill, ["time"] = time, ["total"] = total,
                ["kills"] = kills, ["secrets"] = secrets, ["treasure"] = treasure, ["score"] = score,
            }), d.Color, d.Wrap))];
        }
        else
        {
            lines =
            [
                (when, "READHCOLOR", false),
                (info.MapName, "HIGHLIGHT", false),
                (skill, "TEXTCOLOR", false),
                (string.Format(L("$STR_LS_TIME"), time, total), "TEXTCOLOR", false),
                (string.Format(L("$STR_LS_KILLS"), kills, secrets), "TEXTCOLOR", false),
                (string.Format(L("$STR_LS_TREASURE"), treasure, score), "TEXTCOLOR", false),
            ];
        }

        int y = layout.DetailsY ?? layout.ThumbY + layout.ThumbHeight + 3;
        foreach (var (text, color, wrap) in lines)
        {
            foreach (var part in wrap ? WrapInTwo(text, width) : [text])
            {
                ui.CenteredText(layout.PreviewX, layout.PreviewWidth, y, LoadSaveStyle(color))
                    .CPrint(ui.FitText(part, width, layout.Font));
                y += layout.DetailHeight;
            }
        }
    }

    /// <summary>A skill name's lines on one line</summary>
    internal static string SkillOnOneLine(string name)
        => string.Join(' ', name.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));

    /// <summary>A skill name's last line ("Expert Agent" of "Level 3:\nExpert Agent")</summary>
    internal static string SkillLastLine(string name)
        => name.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).LastOrDefault() ?? "";

    /// <summary>A detail line's {placeholders} filled in; one it doesn't know stays as it is</summary>
    internal static string DetailText(string text, IReadOnlyDictionary<string, string> values)
        => System.Text.RegularExpressions.Regex.Replace(text, @"\{([a-z]+)\}",
            m => values.TryGetValue(m.Groups[1].Value, out var value) ? value : m.Value);

    /// <summary>
    /// A line too wide for <paramref name="width"/> broken before the last word that doesn't fit,
    /// or left whole when it fits or has no break (the second line is cut short when drawn)
    /// </summary>
    private string[] WrapInTwo(string text, int width)
    {
        if (ui.TextWidth(text, layout.Font) <= width)
            return [text];
        for (int i = text.LastIndexOf(' '); i > 0; i = text.LastIndexOf(' ', i - 1))
        {
            if (ui.TextWidth(text[..i], layout.Font) <= width)
                return [text[..i], text[(i + 1)..].TrimStart()];
        }
        return [text];
    }
}

