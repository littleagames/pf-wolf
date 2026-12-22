using PFWolf.Configuration;
using PFWolf.Extensions;
using PFWolf.Fonts;
using static SDL2.SDL;
using PFWolf.Menus;

namespace PFWolf.Ui;

/// <param name="hidden">Whether a control has nothing to do in this game, so its row is left out (the drop weapon key with no weapon-limit)</param>
internal sealed class CustomizeControlsScreen(AssetManager assets, InputManager input, AudioManager audio, VideoManager video,
    MenuDrawing draw, MenuLoop loop, MenuInput menuInput, MenuDefs defs, UiText ui, ControlBindings controls,
    Func<string, bool>? hidden = null)
{
    ////////////////////////////////////////////////////////////////////
    //
    // CUSTOMIZE CONTROLS
    //
    // A scrolling list of the controls from menudefs/customize, grouped under headers, each
    // with two key/mouse slots and a controller slot (ControlBindings' slots, left to right).
    // Choosing a slot waits for the key or button to put in it; whatever else in the same group
    // had that key or button loses it.
    //
    ////////////////////////////////////////////////////////////////////

    internal enum CustomRowKind { Header, Blank, Control, Reset }

    internal sealed record CustomRow(CustomRowKind Kind, string Text, ControlAction Action = default)
    {
        public bool Selectable => Kind is CustomRowKind.Control or CustomRowKind.Reset;
    }

    // The rows, from menudefs/customize; loaded with the other menus in CheckForEpisodes
    internal List<CustomRow> Rows = [];

    // Layout, inside the window in menudefs/customize (the title graphic comes down to it)
    private const int CusTitleY = 48;          // the column titles
    private const int CusRowY = 61;            // the first row
    private const int CusRowH = 11;
    private const int CusRows = 9;             // rows showing at once
    private const int CusNameX = 12;
    private static readonly int[] CusColX = [124, 188, 252];   // a column per ControlBindings slot
    private const int CusColW = 62;
    private const int CusSepY = CusRowY + CusRows * CusRowH + 1;
    private const int CusInfoY = CusSepY + 2;     // what's going on: a prompt, a message, the controller
    private const int CusHelpY = CusInfoY + 10;   // which keys do what
    private const int CusArrowX = 309;

    // How long a slot waits for a key or button before giving up, in tics
    private const int CusCaptureTics = 6 * 70;

    internal List<CustomRow> LoadCustomizeRows()
    {
        var menu = assets.GetMenu("customize")
            ?? throw new InvalidOperationException("Menu 'customize' not found in menudefs");
        var language = assets.GetText("en-us");
        var rows = new List<CustomRow>();

        foreach (var item in menu.MenuItems.Where(mi => defs.InCurrentGamePack(mi.GamePacks)))
        {
            string text = (item.Text ?? "").ToLanguageText(language);
            switch (item)
            {
                case HeaderMenuItem:
                    rows.Add(new(CustomRowKind.Header, text));
                    break;
                case ControlMenuItem control when hidden?.Invoke(control.Control ?? "") == true:
                    break;
                case ControlMenuItem control when ControlAction.TryParse(control.Control ?? "", out var action):
                    rows.Add(new(CustomRowKind.Control, text, action));
                    break;
                case ControlMenuItem control:
                    Console.WriteLine($"Menu 'customize': unknown control '{control.Control}'");
                    break;
                case MenuSwitcher { Id: "reset" }:
                    rows.Add(new(CustomRowKind.Reset, text));
                    break;
                case BlankMenuItem:
                    rows.Add(new(CustomRowKind.Blank, ""));
                    break;
                default:
                    Console.WriteLine($"Menu 'customize': a {item.GetType().Name} has no use here, skipped");
                    break;
            }
        }

        return rows;
    }

    internal int Run()
    {
        var rows = Rows;
        int row = NextCustomRow(rows, -1, 1), col = 0, top = 0;
        string info = "";

        if (row < 0)
            return 0;

        DrawCustomizeScreen(rows, row, col, ref top, info);
        draw.MenuFadeIn();
        menuInput.WaitKeyUp();

        while (true)
        {
            menuInput.CheckPause();
            GameEngineManager.DelayMs(5);
            menuInput.ReadAnyControl(out var ci);

            //
            // MOVE AROUND
            //
            int moved = row, movedCol = col;
            if (input.IsKeyDown(ScanCodes.PgUp) || input.IsKeyDown(ScanCodes.PgDn))
            {
                int step = input.IsKeyDown(ScanCodes.PgUp) ? -1 : 1;
                for (int i = 0; i < CusRows - 1; i++)
                    moved = NextCustomRow(rows, moved, step, wrap: false);
            }
            else
            {
                switch (ci.Dir)
                {
                    case Direction.North: moved = NextCustomRow(rows, row, -1); break;
                    case Direction.South: moved = NextCustomRow(rows, row, 1); break;
                    case Direction.West: movedCol = Math.Max(col - 1, 0); break;
                    case Direction.East: movedCol = Math.Min(col + 1, ControlBindings.SlotCount - 1); break;
                }
            }

            if (moved != row || movedCol != col)
            {
                row = moved;
                col = movedCol;
                info = "";
                audio.Play("menu/move1");
                DrawCustomizeScreen(rows, row, col, ref top, info);
                menuInput.TicDelay(15);
                continue;
            }

            var current = rows[row];

            //
            // CHANGE A SLOT, OR RESET THEM ALL
            //
            if (ci.Button0 || input.IsKeyDown(ScanCodes.Space) || input.IsKeyDown(ScanCodes.Enter))
            {
                menuInput.WaitKeyUp();

                if (current.Kind == CustomRowKind.Reset)
                {
                    loop.ShootSnd();
                    if (loop.Confirm("$STR_CTL_RESETASK") != 0)
                        controls.SetDefaults();
                    info = "";
                }
                else
                    info = ChangeControl(rows, row, col, ref top);

                DrawCustomizeScreen(rows, row, col, ref top, info);
                continue;
            }

            //
            // CLEAR A SLOT
            //
            if (current.Kind == CustomRowKind.Control
                && (ci.Button3 || input.IsKeyDown(ScanCodes.Delete) || input.IsKeyDown(ScanCodes.BackSpace)))
            {
                if (!controls[current.Action, col].IsNone)
                {
                    controls[current.Action, col] = InputCode.None;
                    audio.Play("menu/escape");
                }

                input.ClearKeysDown();
                menuInput.WaitKeyUp();
                info = "";
                DrawCustomizeScreen(rows, row, col, ref top, info);
                continue;
            }

            //
            // DONE
            //
            if (ci.Button1 && !input.IsKeyDown(ScanCodes.Alt) || input.IsKeyDown(ScanCodes.Escape))
                break;
        }

        audio.Play("menu/escape");
        input.ClearKeysDown();
        menuInput.WaitKeyUp();
        draw.MenuFadeOut();

        return 0;
    }

    /// <summary>The screen's text is in the small font</summary>
    private static TextStyle CustomizeStyle(string color, string background = "BKGDCOLOR") => new(UiFonts.SmallFont, color, background);

    /// <summary>The next row that can be picked, going <paramref name="step"/> from <paramref name="from"/>; -1 with none.</summary>
    internal static int NextCustomRow(List<CustomRow> rows, int from, int step, bool wrap = true)
    {
        for (int i = 1; i <= rows.Count; i++)
        {
            int next = from + step * i;
            if (!wrap && (next < 0 || next >= rows.Count))
                return from;

            next = ((next % rows.Count) + rows.Count) % rows.Count;
            if (rows[next].Selectable)
                return next;
        }
        return rows.Any(r => r.Selectable) ? from : -1;
    }

    /// <summary>
    /// Waits for the key or button to go in a slot, and puts it there. Returns the line to show
    /// afterwards: what it was taken off, or why nothing changed.
    /// </summary>
    private string ChangeControl(List<CustomRow> rows, int row, int col, ref int top)
    {
        var language = assets.GetText("en-us");
        var action = rows[row].Action;
        bool controller = col == ControlBindings.ControllerSlot;

        if (controller && !input.JoyPresent())
        {
            audio.Play("menu/escape");
            return "$STR_CTL_NOPAD".ToLanguageText(language);
        }

        loop.ShootSnd();
        DrawCustomizeScreen(rows, row, col, ref top, "", capturing: true);

        var code = CaptureInput(controller, CusColX[col], CustomRowY(row, top));
        if (code.IsNone)
        {
            audio.Play("menu/escape");
            return "";
        }

        var takenFrom = controls.Set(action, col, code);
        loop.ShootSnd();

        // Let it go before carrying on, or a key or button the menu also uses (Enter, A, the
        // d-pad) is taken as a menu press too
        while (input.IsInputDown(code))
        {
            input.ProcessEvents();
            GameEngineManager.DelayMs(5);
        }
        input.ClearKeysDown();
        menuInput.WaitKeyUp();

        if (takenFrom.Count == 0)
            return "";

        var labels = takenFrom.Select(taken => rows.FirstOrDefault(r => r.Kind == CustomRowKind.Control && r.Action == taken)?.Text ?? taken.Name);
        return $"{"$STR_CTL_TAKEN".ToLanguageText(language)} {string.Join(", ", labels)}";
    }

    /// <summary>
    /// Waits for a fresh press: a key, mouse button or wheel turn, or for the controller slot a controller
    /// button, trigger or stick. The slot's cursor flashes a "?" meanwhile. Escape, or waiting
    /// too long, gives up and returns None. Grave is left for the console.
    /// </summary>
    private InputCode CaptureInput(bool controller, int x, int y)
    {
        IEnumerable<InputCode> candidates;
        if (!controller)
            candidates = Enumerable.Range(1, InputCode.MouseButtonCount).Select(InputCode.FromMouseButton);
        else if (input.HasGameController)
            candidates = Enum.GetValues<SDL_GameControllerButton>().Select(InputCode.FromPadButton)
                .Concat(Enum.GetValues<SDL_GameControllerAxis>().SelectMany(axis =>
                    new[] { InputCode.FromPadAxis(axis, false), InputCode.FromPadAxis(axis, true) }));
        else
            candidates = Enumerable.Range(0, input.JoyNumButtons).Select(InputCode.FromJoyButton);

        var watched = candidates.Where(code => !code.IsNone).Distinct().ToList();

        // Only a press that starts from here counts: not what's already held, nor a stick left pushed
        var held = watched.Where(input.IsInputDown).ToHashSet();

        input.ClearKeysDown();
        int start = (int)GameEngineManager.GetTimeCount();
        int lastFlash = start;
        bool showMark = true;

        while ((int)GameEngineManager.GetTimeCount() - start < CusCaptureTics)
        {
            input.ProcessEvents();

            while (input.TryTakePressedKey(out var key))
            {
                if (key == ScanCodes.Escape)
                    return InputCode.None;
                if (!controller && key != ScanCodes.Grave)
                    return InputCode.FromKey(key);
            }

            foreach (var code in watched)
            {
                if (!input.IsInputDown(code))
                    held.Remove(code);
                else if (!held.Contains(code))
                    return code;
            }

            int wheel = input.TakeWheelDelta();     // ClearKeysDown dropped any from before
            if (!controller && wheel != 0)
                return wheel > 0 ? InputCode.WheelUp : InputCode.WheelDown;

            if (GameEngineManager.GetTimeCount() - lastFlash > 10)
            {
                showMark = !showMark;
                DrawCustomCell(x, y, showMark ? "?" : "", selected: true, unbound: false);
                video.Update();
                lastFlash = (int)GameEngineManager.GetTimeCount();
            }

            GameEngineManager.DelayMs(5);
        }

        return InputCode.None;
    }

    ////////////////////////
    //
    // DRAW THE SCREEN
    //

    internal static int CustomRowY(int row, int top) => CusRowY + (row - top) * CusRowH;

    private void DrawCustomizeScreen(List<CustomRow> rows, int row, int col, ref int top, string info, bool capturing = false)
    {
        var language = assets.GetText("en-us");

        defs.DrawMenuComponents("customize");

        //
        // COLUMN TITLES
        //
        var titleStyle = CustomizeStyle("READHCOLOR", "BORDCOLOR");
        ui.TextAt(CusNameX, CusTitleY, titleStyle).Print("$STR_CTL_COLCONTROL".ToLanguageText(language));
        string[] titles = ["$STR_CTL_COLKEY1", "$STR_CTL_COLKEY2", "$STR_CTL_COLPAD"];
        for (int c = 0; c < titles.Length; c++)
            ui.TextAt(CusColX[c], CusTitleY, titleStyle).Print(titles[c].ToLanguageText(language));
        video.HorizontalLine(6, 314, CusRowY - 2, "DEACTIVE");

        //
        // SCROLL SO THE CURSOR SHOWS, WITH ITS SECTION'S HEADER WHEN IT'S THE FIRST ROW UNDER ONE
        //
        if (row < top)
            top = row;
        if (row >= top + CusRows)
            top = row - CusRows + 1;
        if (row > 0 && row - 1 < top && rows[row - 1].Kind == CustomRowKind.Header)
            top = row - 1;
        top = Math.Clamp(top, 0, Math.Max(0, rows.Count - CusRows));

        for (int i = 0; i < CusRows && top + i < rows.Count; i++)
        {
            int r = top + i;
            DrawCustomRow(rows[r], CustomRowY(r, top), r == row, col, capturing && r == row);
        }

        if (top > 0)
            draw.DrawCustomArrow(CusArrowX, CusRowY, up: true);
        if (top + CusRows < rows.Count)
            draw.DrawCustomArrow(CusArrowX, CusSepY - 6, up: false);

        //
        // WHAT'S GOING ON, AND WHICH KEYS DO WHAT
        //
        video.HorizontalLine(6, 314, CusSepY, "DEACTIVE");

        var current = rows[row];
        string help, infoColor = "HIGHLIGHT";
        if (capturing)
        {
            string prompt = col == ControlBindings.ControllerSlot ? "$STR_CTL_PRESSPAD" : "$STR_CTL_PRESSKEY";
            info = $"{prompt.ToLanguageText(language)} {current.Text}";
            help = "$STR_CTL_CANCEL".ToLanguageText(language);
        }
        else
        {
            if (info.Length == 0 && current.Kind == CustomRowKind.Control && col == ControlBindings.ControllerSlot)
            {
                info = input.ControllerName is string name
                    ? $"{"$STR_CTL_PAD".ToLanguageText(language)} {name}"
                    : "$STR_CTL_NOPAD".ToLanguageText(language);
                infoColor = "READCOLOR";
            }

            help = (current.Kind == CustomRowKind.Reset ? "$STR_CTL_HELPRESET" : "$STR_CTL_HELP").ToLanguageText(language);
        }

        ui.CenteredText(0, 320, CusInfoY, CustomizeStyle(infoColor)).CPrint(ui.FitText(info, 300, UiFonts.SmallFont));
        ui.CenteredText(0, 320, CusHelpY, CustomizeStyle("TEXTCOLOR")).CPrint(ui.FitText(help, 300, UiFonts.SmallFont));

        video.Update();
    }

    private void DrawCustomRow(CustomRow row, int y, bool selected, int col, bool capturing)
    {
        switch (row.Kind)
        {
            case CustomRowKind.Header:
                ui.TextAt(CusNameX - 4, y, CustomizeStyle("READCOLOR")).Print(row.Text);
                int w = ui.TextWidth(row.Text, UiFonts.SmallFont);
                video.HorizontalLine(CusNameX + w + 2, 302, y + 5, "DEACTIVE");
                break;

            case CustomRowKind.Reset:
                ui.TextAt(CusNameX, y, CustomizeStyle(selected ? "HIGHLIGHT" : "TEXTCOLOR")).Print(row.Text);
                break;

            case CustomRowKind.Control:
                ui.TextAt(CusNameX, y, CustomizeStyle(selected ? "HIGHLIGHT" : "TEXTCOLOR"))
                    .Print(ui.FitText(row.Text, CusColX[0] - CusNameX - 4, UiFonts.SmallFont));

                for (int c = 0; c < ControlBindings.SlotCount; c++)
                {
                    var code = controls[row.Action, c];
                    bool cursor = selected && c == col;
                    string label = cursor && capturing ? "?"
                        : code.IsNone ? "$STR_CTL_UNBOUND".ToLanguageText(assets.GetText("en-us"))
                        : BindingLabel(code);
                    DrawCustomCell(CusColX[c], y, label, cursor, unbound: code.IsNone);
                }
                break;
        }
    }

    /// <summary>One slot's key or button; the cursor's slot is a lit box, like the old screen's.</summary>
    private void DrawCustomCell(int x, int y, string label, bool selected, bool unbound)
    {
        TextStyle style;
        if (selected)
        {
            video.Bar(x - 3, y - 1, CusColW - 2, CusRowH, "TEXTCOLOR");
            draw.DrawOutline(x - 3, y - 1, CusColW - 2, CusRowH, "Black", "HIGHLIGHT");
            style = CustomizeStyle("Black", "TEXTCOLOR");
        }
        else
            style = CustomizeStyle(unbound ? "DEACTIVE" : "TEXTCOLOR");

        ui.TextAt(x, y, style).Print(ui.FitText(label, CusColW - 6, style.Font));
    }

    /// <summary>
    /// A key or button as the screen shows it: keys by their short names ("Ctrl", "KP 8"), and
    /// controller buttons without the "Pad " the controller column makes plain.
    /// </summary>
    private string BindingLabel(InputCode code) => code.Device switch
    {
        InputDevice.Key => input.GetScanName(code.Key) is var name && name != "?" ? name : code.ToString(),
        InputDevice.PadButton or InputDevice.PadAxis => code.ToString()["Pad ".Length..],
        InputDevice.MouseWheel => code == InputCode.WheelUp ? "Wheel Up" : "Wheel Dn",
        _ => code.ToString(),
    };
}