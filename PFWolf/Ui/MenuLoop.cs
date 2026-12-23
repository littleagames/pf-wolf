using PFWolf.Extensions;
using PFWolf.Menus;

namespace PFWolf.Ui;

/// <summary>
/// A menu being used: the gun (or a highlight bar) moved up and down its rows, an item picked
/// by its first letter, left and right adjusting a row, and picking or backing out; and the
/// Y/N question (Confirm)
/// </summary>
internal sealed class MenuLoop(MenuDrawing draw, MenuInput menuInput, GraphicManager graphics, VideoManager video,
    InputManager input, AudioManager audio, AssetManager assets)
{
    internal int RedrawItem = 1, LastItem = -1;

    /// <param name="adjust">
    /// Called with the highlighted item and -1 or +1 when left or right is pressed, for menus
    /// with rows that change in place (sliders, choices). Without it, left/right do nothing.
    /// </param>
    /// <param name="idle">
    /// Called again and again while the menu waits (a network game's screens take in what has
    /// arrived and redraw); returning true leaves the menu at once, with -2.
    /// </param>
    /// <param name="keys">
    /// Called with what's pressed each time round, for a screen's own keys (the Mods screen's
    /// Tab); returning true leaves the menu at once, with -2 and CurPos where the cursor is.
    /// </param>
    /// <remarks>
    /// A menu with VisibleRows scrolls when the cursor goes past what's shown: it returns -2 then
    /// too (CurPos and TopRow updated), for the caller to draw it again and come back.
    /// Page Up and Page Down move a screenful (the whole menu when it doesn't scroll), and Home
    /// and End to the first and last item.
    /// </remarks>
    internal int HandleMenu(ControlPanelMenuInfo item_i, ControlPanelItem[] items, Action<int>? routine, Action<int, int>? adjust = null,
        Func<bool>? idle = null, Func<ControlInfo, bool>? keys = null)
    {
        char key;
        int i, x, y, basey, exit, which;
        string shape;
        int lastBlinkTime, timer;
        ControlInfo ci;

        // A menu with a description-line shows the highlighted item's description there,
        // wherever the cursor goes (the menu's own routine after it)
        if (item_i.DescriptionLine != null)
        {
            var own = routine;
            routine = w =>
            {
                draw.DrawDescription(item_i, w >= 0 && w < items.Length ? items[w] : null);
                own?.Invoke(w);
            };
        }

        which = item_i.CurPos;
        x = item_i.X & -8;
        basey = item_i.Y - 2;
        item_i.ScrollTo(which);
        y = item_i.RowY(which) - 2;
        // A highlight bar (Blake Stone's) flashes on and off, where the gun blinks its shape
        bool bar = item_i.Cursor != null, barOn = true;

        if (bar)
            draw.DrawMenuBar(item_i, items, which, true);
        else
        {
            draw.DrawGunPic("c_cursor1", x, y);
            if (RedrawItem != 0)
                draw.PrintMenuItem(item_i, items, which, MenuDrawing.MenuItemColor(items[which], true));
        }
        //
        // CALL CUSTOM ROUTINE IF IT IS NEEDED
        //
        routine?.Invoke(which);

        video.Update();

        shape = "c_cursor1";
        timer = !bar ? 8 : item_i.Cursor!.FlashTics > 0 ? item_i.Cursor.FlashTics : int.MaxValue;
        exit = 0;
        lastBlinkTime = (int)GameEngineManager.GetTimeCount();
        input.ClearKeysDown();
        input.ClearTextInput();

        do
        {
            //
            // CHANGE GUN SHAPE
            //
            if ((int)GameEngineManager.GetTimeCount() - lastBlinkTime > timer)
            {
                lastBlinkTime = (int)GameEngineManager.GetTimeCount();
                if (bar)
                {
                    barOn = !barOn;
                    draw.DrawMenuBar(item_i, items, which, barOn);
                }
                else
                {
                    if (shape == "c_cursor1")
                    {
                        shape = "c_cursor2";
                        timer = 8;
                    }
                    else
                    {
                        shape = "c_cursor1";
                        timer = 70;
                    }

                    draw.DrawGunPic(shape, x, y);
                }
                routine?.Invoke(which);
                video.Update();
            }
            else
            {
                if (video.CycleColors())        // game-info palette-cycles, as bstone's HandleMenu
                    video.Update();
                GameEngineManager.DelayMs(5);
            }

            menuInput.CheckPause();

            if (idle?.Invoke() == true)
            {
                exit = 3;
                break;
            }

            //
            // SEE IF ANY KEYS ARE PRESSED FOR INITIAL CHAR FINDING
            //

            key = input.GetTextInput()[0];

            input.ClearTextInput();

            if (key != 0)
            {
                int ok = 0;

                if (key >= 'a')
                    key -= (char)('a' - 'A');

                for (i = which + 1; i < item_i.Amount; i++)
                {
                    if (items[i].Active != 0 && ItemKey(items[i]) == key)
                    {
                        EraseGun(item_i, items, x, y, which);
                        which = i;
                        if (item_i.ScrollTo(which)) { exit = 3; break; }
                        DrawGun(item_i, items, x, ref y, which, basey, routine);
                        ok = 1;
                        input.ClearKeysDown();
                        break;
                    }
                }

                //
                // DIDN'T FIND A MATCH FIRST TIME THRU. CHECK AGAIN.
                //
                if (ok == 0 && exit == 0)
                {
                    for (i = 0; i < which; i++)
                        if (items[i].Active != 0 && ItemKey(items[i]) == key)
                        {
                            EraseGun(item_i, items, x, y, which);
                            which = i;
                            if (item_i.ScrollTo(which)) { exit = 3; break; }
                            DrawGun(item_i, items, x, ref y, which, basey, routine);
                            input.ClearKeysDown();
                            break;
                        }
                }
            }

            //
            // GET INPUT
            //
            menuInput.ReadAnyControl(out ci);

            if (exit == 0 && keys?.Invoke(ci) == true)
            {
                exit = 3;
                break;
            }

            //
            // JUMP A SCREENFUL, OR TO THE FIRST OR LAST ITEM
            //
            if (exit == 0 && JumpKey() is { } jumpKey)
            {
                input.ClearKey(jumpKey);    // the key's auto-repeat brings it back while it's held
                int to = JumpTarget(item_i, items, which, jumpKey);
                if (to != which)
                {
                    EraseGun(item_i, items, x, y, which);
                    which = to;
                    if (item_i.ScrollTo(which)) { exit = 3; audio.Play("menu/move2"); break; }
                    DrawGun(item_i, items, x, ref y, which, basey, routine);
                }
                continue;
            }

            switch (ci.Dir)
            {
                ////////////////////////////////////////////////
                //
                // MOVE UP
                //
                case Direction.North:

                    EraseGun(item_i, items, x, y, which);

                    //
                    // ANIMATE HALF-STEP
                    //
                    if (!bar && which != 0 && items[which - 1].Active != 0 && item_i.IsRowVisible(which - 1))
                    {
                        y -= 6;
                        DrawHalfStep(x, y);
                    }

                    //
                    // MOVE TO NEXT AVAILABLE SPOT
                    //
                    do
                    {
                        if (which == 0)
                            which = item_i.Amount - 1;
                        else
                            which--;
                    }
                    while (items[which].Active == 0);

                    // Off the end of what's shown: the menu scrolls, and the caller draws it again (-2)
                    if (item_i.ScrollTo(which)) { exit = 3; menuInput.TicDelay(20); break; }
                    DrawGun(item_i, items, x, ref y, which, basey, routine);
                    //
                    // WAIT FOR BUTTON-UP OR DELAY NEXT MOVE
                    //
                    menuInput.TicDelay(20);
                    break;

                ////////////////////////////////////////////////
                //
                // MOVE DOWN
                //
                case Direction.South:

                    EraseGun(item_i, items, x, y, which);
                    //
                    // ANIMATE HALF-STEP
                    //
                    if (!bar && which != item_i.Amount - 1 && items[which + 1].Active != 0 && item_i.IsRowVisible(which + 1))
                    {
                        y += 6;
                        DrawHalfStep(x, y);
                    }

                    do
                    {
                        if (which == item_i.Amount - 1)
                            which = 0;
                        else
                            which++;
                    }
                    while (items[which].Active == 0);

                    // Off the end of what's shown: the menu scrolls, and the caller draws it again (-2)
                    if (item_i.ScrollTo(which)) { exit = 3; menuInput.TicDelay(20); break; }
                    DrawGun(item_i, items, x, ref y, which, basey, routine);

                    //
                    // WAIT FOR BUTTON-UP OR DELAY NEXT MOVE
                    //
                    menuInput.TicDelay(20);
                    break;

                ////////////////////////////////////////////////
                //
                // ADJUST THE HIGHLIGHTED ITEM
                //
                case Direction.West when adjust != null:
                    adjust(which, -1);
                    menuInput.TicDelay(20);
                    break;

                case Direction.East when adjust != null:
                    adjust(which, 1);
                    menuInput.TicDelay(20);
                    break;
            }

            if (ci.Button0 || input.IsKeyDown(ScanCodes.Space) || input.IsKeyDown(ScanCodes.Enter))
                exit = 1;

            if (ci.Button1 && !input.IsKeyDown(ScanCodes.Alt) || input.IsKeyDown(ScanCodes.Escape))
                exit = 2;

        }
        while (exit == 0);
        input.ClearKeysDown();
        menuInput.WaitKeyUp();        // or a held button picks in, or backs out of, the next menu too

        //
        // ERASE EVERYTHING
        //
        if (bar)
            draw.DrawMenuBar(item_i, items, which, false);
        else if (LastItem != which)
        {
            EraseGunArea(x, y);
            draw.PrintMenuItem(item_i, items, which, MenuDrawing.MenuItemColor(items[which], true));
            RedrawItem = 1;
        }
        else
            RedrawItem = 0;

        routine?.Invoke(which);
        video.Update();

        item_i.CurPos = (short)which;

        LastItem = which;
        switch (exit)
        {
            case 1:
                //
                // CALL THE ROUTINE
                //
                if (items[which].Routine != null)
                {
                    ShootSnd();
                    draw.MenuFadeOut();
                    items[which].Routine!.Invoke(0);
                }
                return which;

            case 2:
                audio.Play("menu/escape");
                return -1;

            case 3:
                return -2;      // idle asked to leave
        }

        return 0; // JUST TO SHUT UP THE ERROR MESSAGES!
    }

    static readonly ScanCodes[] JumpKeys = [ScanCodes.PgUp, ScanCodes.PgDn, ScanCodes.Home, ScanCodes.End];

    /// <summary>Page Up, Page Down, Home or End, when one is down</summary>
    private ScanCodes? JumpKey()
    {
        foreach (var key in JumpKeys)
            if (input.IsKeyDown(key))
                return key;
        return null;
    }

    /// <summary>
    /// Where Page Up, Page Down, Home or End takes the cursor from <paramref name="which"/>: a
    /// screenful less a row up or down (the whole menu when it doesn't scroll), or the first or last
    /// item, onto the nearest item that can be picked short of it; <paramref name="which"/> when
    /// there's none that way
    /// </summary>
    internal static int JumpTarget(ControlPanelMenuInfo item_i, ControlPanelItem[] items, int which, ScanCodes key)
    {
        int last = Math.Min(item_i.Amount, items.Length) - 1;
        int page = item_i.Scrolls ? Math.Max(item_i.VisibleRows - 1, 1) : last + 1;
        bool up = key is ScanCodes.PgUp or ScanCodes.Home;
        int target = key switch
        {
            ScanCodes.PgUp => Math.Max(which - page, 0),
            ScanCodes.PgDn => Math.Min(which + page, last),
            ScanCodes.Home => 0,
            _ => last,
        };

        // From the target back towards the cursor, the first that can be picked
        if (up)
        {
            for (int i = target; i < which; i++)
                if (items[i].Active != 0)
                    return i;
        }
        else
        {
            for (int i = target; i > which; i--)
                if (items[i].Active != 0)
                    return i;
        }
        return which;
    }

    internal static char ItemKey(ControlPanelItem item)
    {
        if (item.ShortKey != '\0')
            return char.ToUpperInvariant(item.ShortKey);

        return string.IsNullOrWhiteSpace(item.Text) ? '\0' : item.Text[0];
    }

    internal void EraseGun(ControlPanelMenuInfo item_i, ControlPanelItem[] items, int x, int y, int which)
    {
        if (item_i.Cursor != null)
            draw.DrawMenuBar(item_i, items, which, false);
        else
        {
            EraseGunArea(x, y);
            draw.PrintMenuItem(item_i, items, which, MenuDrawing.MenuItemColor(items[which], false));
        }
        video.Update();
    }

    /// <summary>
    /// Clears where the gun cursor was, in the window's color. With no gun (menu.cursor none)
    /// there's nothing to clear, and a menu with no window would show the bar, so it's left out
    /// (End of Destiny's HIDEMENUSTUFF)
    /// </summary>
    private void EraseGunArea(int x, int y)
    {
        if (draw.MenuGun)
            video.Bar(x - 1, y, 25, 16, "BKGDCOLOR");
    }

    //
    // DRAW HALF STEP OF GUN TO NEXT POSITION
    //
    internal void DrawHalfStep(int x, int y)
    {
        draw.DrawGunPic("c_cursor1", x, y);
        video.Update();
        audio.Play("menu/move1");
        GameEngineManager.DelayMs(8 * 100 / 7);
    }

    internal void DrawGun(ControlPanelMenuInfo item_i, ControlPanelItem[] items, int x, ref int y, int which, int basey, Action<int>? routine)
    {
        if (item_i.Cursor != null)
        {
            y = item_i.RowY(which) - 2;
            draw.DrawMenuBar(item_i, items, which, true);
        }
        else
        {
            EraseGunArea(x, y);
            y = item_i.RowY(which) - 2;
            draw.DrawGunPic("c_cursor1", x, y);
            draw.PrintMenuItem(item_i, items, which, MenuDrawing.MenuItemColor(items[which], true));
        }

        //
        // CALL CUSTOM ROUTINE IF IT IS NEEDED
        //
        routine?.Invoke(which);
        video.Update();
        audio.Play("menu/move2");
    }

    internal void ShootSnd()
    {
        audio.Play("menu/activate"); // TODO: "shoot" is something else now
    }

    /// <param name="areaHeight">Height of the screen area the question is centered in: the play view (MaxY) in a game</param>
    internal int Confirm(string text, int areaHeight = 200)
    {
        var language = assets.GetText("en-us");
        int xit = 0, x, y, tick = 0, lastBlinkTime;
        string[] whichsnd = ["menu/escape", "menu/activate"];
        ControlInfo ci;

        var message = draw.Message(text.ToLanguageText(language), areaHeight);
        input.ClearKeysDown();
        menuInput.WaitKeyUp();

        //
        // BLINK CURSOR
        //
        x = message.PrintX;
        y = message.PrintY;
        lastBlinkTime = (int)GameEngineManager.GetTimeCount();

        do
        {
            menuInput.ReadAnyControl(out ci);

            if (GameEngineManager.GetTimeCount() - lastBlinkTime >= 10)
            {
                switch (tick)
                {
                    case 0:
                        video.Bar(x, y, 8, 13, message.Style.Background);
                        break;
                    case 1:
                        graphics.DrawText(x, y, "_", message.Style);
                        break;
                }
                video.Update();
                tick ^= 1;
                lastBlinkTime = (int)GameEngineManager.GetTimeCount();
            }
            else GameEngineManager.DelayMs(5);
        }
        while (!input.IsKeyDown(ScanCodes.Y) && !input.IsKeyDown(ScanCodes.N) && !input.IsKeyDown(ScanCodes.Escape) && !ci.Button0 && !ci.Button1);

        if (input.IsKeyDown(ScanCodes.Y) || ci.Button0)
        {
            xit = 1;
            ShootSnd();
        }
        input.ClearKeysDown();
        menuInput.WaitKeyUp();

        audio.Play(whichsnd[xit]);

        return xit;
    }
}