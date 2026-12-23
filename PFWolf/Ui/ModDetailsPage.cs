using PFWolf.Extensions;
using PFWolf.Fonts;
using PFWolf.Loaders;
using PFWolf.Menus;

namespace PFWolf.Ui;

/// <summary>
/// The Mods screen's page about one mod (menudefs/mod-details.yaml): its whole name, its version,
/// author and the mods it needs, and all of its description, which scrolls when it's longer than
/// the page. Enter switches the mod on and off, as in the list.
/// </summary>
internal sealed class ModDetailsPage(AssetManager assets, InputManager input, AudioManager audio, VideoManager video,
    MenuDrawing draw, MenuLoop loop, MenuInput menuInput, MenuDefs defs, UiText ui)
{
    private const string MenuName = "mod-details";

    // The components this page puts the mod's name, and its version, author and needs, in
    internal const string NameId = "name", InfoId = "info";

    private const int MaxNameLines = 2;

    /// <summary>Shows the page until it's backed out of; <paramref name="entry"/> may be switched on or off on it</summary>
    internal void Run(ModsMenu.ModMenuEntry entry)
    {
        var menu = assets.GetMenu(MenuName);
        if (menu?.DescriptionLine is not { } box)
            return;

        int top = 0;
        var (rows, count) = Draw(menu, box, entry, top);
        input.ClearKeysDown();
        menuInput.WaitKeyUp();

        while (true)
        {
            if (video.CycleColors())
                video.Update();
            GameEngineManager.DelayMs(5);
            menuInput.CheckPause();
            menuInput.ReadAnyControl(out var ci);

            if (ci.Button1 || input.IsKeyDown(ScanCodes.Escape) || input.IsKeyDown(ScanCodes.F1) || ci.Button3)
                break;

            if (ci.Button0 || input.IsKeyDown(ScanCodes.Enter) || input.IsKeyDown(ScanCodes.Space))
            {
                entry.On = !entry.On;
                Draw(menu, box, entry, top);
                loop.ShootSnd();
                input.ClearKeysDown();
                menuInput.WaitKeyUp();
                continue;
            }

            int to = ScrollTarget(top, rows, count, PressedKey(ci));
            if (to != top)
            {
                top = to;
                Draw(menu, box, entry, top);
            }
            if (ci.Dir != Direction.None)
                menuInput.TicDelay(8);
        }

        audio.Play("menu/escape");
        input.ClearKeysDown();
        menuInput.WaitKeyUp();
    }

    // The key that scrolls, the arrows standing for the mouse and controller too. Page Up and the
    // rest come first: ReadControl reads them as directions
    private ScanCodes? PressedKey(ControlInfo ci)
    {
        foreach (var key in new[] { ScanCodes.PgUp, ScanCodes.PgDn, ScanCodes.Home, ScanCodes.End })
            if (input.IsKeyDown(key))
                return key;
        return ci.Dir switch
        {
            Direction.North => ScanCodes.UpArrow,
            Direction.South => ScanCodes.DownArrow,
            _ => null,
        };
    }

    /// <summary>The first line shown after a key: a line or a page (less a line) up or down, or either end</summary>
    internal static int ScrollTarget(int top, int rows, int count, ScanCodes? key)
    {
        int page = Math.Max(rows - 1, 1);
        int to = key switch
        {
            ScanCodes.UpArrow => top - 1,
            ScanCodes.DownArrow => top + 1,
            ScanCodes.PgUp => top - page,
            ScanCodes.PgDn => top + page,
            ScanCodes.Home => 0,
            ScanCodes.End => count,
            _ => top,
        };
        return Math.Clamp(to, 0, Math.Max(count - rows, 0));
    }

    // Draws the page from the description's line top down; returns how many lines it shows, and has
    private (int Rows, int Count) Draw(MenuMetadata menu, Assets.MenuDescriptionLine box, ModsMenu.ModMenuEntry entry, int top)
    {
        var language = assets.GetText("en-us");
        defs.DrawMenuComponents(MenuName, NameId, InfoId);

        // The name, on two lines when it's long: what's under it moves down to make room
        int down = 0;
        defs.DrawComponent<Label>(MenuName, NameId, label =>
        {
            var lines = Wrap(entry.Mod?.DisplayName ?? Path.GetFileName(entry.FullPath), label);
            lines = TextWrap.Cut(lines, MaxNameLines, label.Width > 0 ? label.Width : 320 - label.X, Measure(label.Font));
            draw.DrawCheckbox(label.X + (menu.CheckboxOffset?.X ?? -24), label.Y + (menu.CheckboxOffset?.Y ?? 3), entry.On);
            down += (lines.Count - 1) * LineHeight(label.Font);
            return label with { Text = string.Join('\n', lines) };
        });
        defs.DrawComponent<Label>(MenuName, InfoId, label =>
        {
            var lines = InfoLines(entry.Mod?.Info, text => text.ToLanguageText(language)).SelectMany(line => Wrap(line, label)).ToList();
            var shown = label with { Text = string.Join('\n', lines), Y = label.Y + down };
            down += (lines.Count - 1) * LineHeight(label.Font);
            return shown;
        });

        var description = entry.Mod?.Info.Description;
        var text = draw.WrapDescription(box, menu.Font, string.IsNullOrWhiteSpace(description) ? "$STR_MODS_NODESCRIPTION".ToLanguageText(language) : description);
        int height = Math.Max(LineHeight(box.Font ?? menu.Font ?? UiFonts.MenuFont), 1);
        int rows = Math.Max((box.Height - down) / height, 1);
        draw.DrawDescriptionLines(box, menu.Font, text.Skip(top).Take(rows), down);

        int markX = menu.ScrollMarks?.X ?? box.X + box.Width + 5;
        if (top > 0)
            draw.DrawCustomArrow(markX, box.Y + down + 2, up: true);
        if (top + rows < text.Count)
            draw.DrawCustomArrow(markX, box.Y + down + rows * height - 6, up: false);
        video.Update();
        return (rows, text.Count);
    }

    /// <summary>What's under the name: "Version 1.0 by its author", and the mods it needs; whichever modinfo.yaml gives</summary>
    internal static List<string> InfoLines(ModInfo? info, Func<string, string> translate)
    {
        var lines = new List<string>();
        var parts = new List<string>();
        if (!string.IsNullOrWhiteSpace(info?.Version))
            parts.Add(translate("$STR_MODS_VERSION").Replace("{VERSION}", info.Version.Trim()));
        if (!string.IsNullOrWhiteSpace(info?.Author))
            parts.Add(translate("$STR_MODS_AUTHOR").Replace("{AUTHOR}", info.Author.Trim()));
        if (parts.Count > 0)
            lines.Add(string.Join(' ', parts));
        if (info?.Dependencies is { Count: > 0 } needs)
            lines.Add(translate("$STR_MODS_NEEDS").Replace("{MODS}", string.Join(", ", needs)));
        return lines;
    }

    private Func<string, int> Measure(string font) => text => ui.TextWidth(text, font);

    private List<string> Wrap(string text, Label label) => TextWrap.Lines(text, label.Width > 0 ? label.Width : 320 - label.X, Measure(label.Font));

    private int LineHeight(string font)
    {
        ui.MeasureText("A", font, out _, out int height);
        return height;
    }
}
