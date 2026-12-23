using System.Numerics;
using PFWolf.Loaders;
using YamlDotNet.RepresentationModel;

namespace PFWolf.Assets;

public record MenuAsset : Asset
{
    /// <summary>
    /// Lays a mod's menudefs file over the menu of the same name (MENU HOOKS): its keys replace the
    /// menu's, except `menu-items` and `components`, merged entry by entry. An entry with the `id`
    /// (or, for a control row, the `control`) of one the menu has changes that one, key by key;
    /// with `remove: true` takes it out; one the menu hasn't is added at the end, or with
    /// `before:`/`after:` an entry's id, next to it (an existing one moves there too). A list
    /// tagged !replace replaces the menu's whole.
    /// </summary>
    public static void MergeYaml(YamlMappingNode target, YamlMappingNode overlay, bool deep)
    {
        foreach (var (key, value) in overlay.Children)
        {
            var name = (key as YamlScalarNode)?.Value;
            var existingKey = YamlTree.FindKey(target, key);
            if (name is "menu-items" or "components" && value is YamlSequenceNode incoming && !YamlTree.IsReplace(value)
                && existingKey != null && target.Children[existingKey] is YamlSequenceNode existing)
            {
                MergeEntries(existing, incoming);
                continue;
            }
            YamlTree.MergeLevels(target, new YamlMappingNode { { key, value } }, 1);
        }
    }

    // The keys an entry is matched by, and the merge's own keys (left out of what's kept)
    static readonly string[] MergeKeys = ["before", "after", "remove"];

    static string? Scalar(YamlMappingNode node, string key) =>
        YamlTree.FindKey(node, new YamlScalarNode(key), StringComparison.OrdinalIgnoreCase) is { } found
        && node.Children[found] is YamlScalarNode { Value: { Length: > 0 } value } ? value : null;

    static string? EntryKey(YamlMappingNode entry) => Scalar(entry, "id") ?? Scalar(entry, "control");

    static int IndexOf(YamlSequenceNode list, string? key)
    {
        if (key == null)
            return -1;
        for (int i = 0; i < list.Children.Count; i++)
            if (list.Children[i] is YamlMappingNode entry && string.Equals(EntryKey(entry), key, StringComparison.OrdinalIgnoreCase))
                return i;
        return -1;
    }

    static void MergeEntries(YamlSequenceNode existing, YamlSequenceNode incoming)
    {
        foreach (var node in incoming.Children)
        {
            if (node is not YamlMappingNode entry)
            {
                existing.Children.Add(node);
                continue;
            }

            int at = IndexOf(existing, EntryKey(entry));
            if (bool.TryParse(Scalar(entry, "remove"), out var remove) && remove)
            {
                if (at >= 0)
                    existing.Children.RemoveAt(at);
                continue;
            }

            string? before = Scalar(entry, "before"), after = Scalar(entry, "after");
            var clean = new YamlMappingNode(entry.Children.Where(c =>
                !MergeKeys.Contains((c.Key as YamlScalarNode)?.Value ?? "", StringComparer.OrdinalIgnoreCase)));

            YamlNode placed = clean;
            if (at >= 0)
            {
                var merged = (YamlMappingNode)existing.Children[at];
                YamlTree.MergeLevels(merged, clean, 1);
                placed = merged;
                if (before == null && after == null)
                    continue;
                existing.Children.RemoveAt(at);
            }

            int anchor = IndexOf(existing, before ?? after);
            if (anchor < 0)
                existing.Children.Add(placed);
            else
                existing.Children.Insert(before != null ? anchor : anchor + 1, placed);
        }
    }

    /// <summary>
    /// The music played on entering the menu; a track already playing carries on, and with none
    /// what's playing keeps on. game-info music.menu plays in its place when set.
    /// </summary>
    public string? Music { get; init; }

    /// <summary>A name for the kind of menu (wolf3d-menu, blake-menu); the game doesn't use it yet</summary>
    public string? Type { get; init; }

    /// <summary>Where the items start, in 320x200 pixels: Wolf3D's gun cursor at x, the text indent further right</summary>
    public Vector2? Position { get; init; }

    /// <summary>How far right of the position's x the items' text starts (Wolf3D's gun sits in between)</summary>
    public int Indent { get; init; } = 0;

    /// <summary>
    /// Builds the items from the game instead of menu-items (which are then ignored): episodes,
    /// skills, player-classes, loadout, mods or lan-games
    /// </summary>
    public string? ItemsSource { get; init; }

    /// <summary>The item the cursor starts on, from 0 for the first (default the first)</summary>
    public int? DefaultSelection { get; init; }

    /// <summary>What's drawn behind the items, in order: backgrounds, windows, pictures, stripes and labels</summary>
    public List<ComponentEntry>? Components { get; init; }

    /// <summary>The items, top first</summary>
    public List<MenuItemEntry>? MenuItems { get; init; }

    /// <summary>Pixels from one item to the next (default 13)</summary>
    public int? RowHeight { get; init; }

    /// <summary>How many items are shown at once (visible-rows); the rest scroll into view with the cursor. Unset, all of them.</summary>
    public int? VisibleRows { get; init; }

    /// <summary>Where a scrolling menu's marks go, and whether they say how many items are out of view (the lobby has its own)</summary>
    public MenuScrollMarks? ScrollMarks { get; init; }

    /// <summary>The items' font (default the menu font, LargeFont)</summary>
    public string? Font { get; init; }

    /// <summary>A color the items get a shadow in, one pixel right and down; none when unset</summary>
    public string? ItemShadow { get; init; }

    /// <summary>A highlight bar in place of Wolf3D's gun cursor (Blake Stone's)</summary>
    public MenuCursorInfo? Cursor { get; init; }

    /// <summary>
    /// Whether an episodes items-source puts a blank row after each episode, for two-line names
    /// in 13 pixel rows (default true)
    /// </summary>
    public bool? SpacerRows { get; init; }

    /// <summary>
    /// Where the highlighted item's picture (its episode's, skill's or class's pic-name) is
    /// drawn, in place of each episode's beside its name, Wolf3D's skill face or the class
    /// picture's own place; with a width and height, that box is cleared first
    /// </summary>
    public MenuSelectionPic? SelectionPic { get; init; }

    /// <summary>
    /// Where the highlighted item's description (its menu item's `description`) is printed, and
    /// in what: a line cleared and written again as the cursor moves (Blake Stone's Game Switches,
    /// bstone's DrawSwitchDescription). None when unset.
    /// </summary>
    public MenuDescriptionLine? DescriptionLine { get; init; }

    /// <summary>Where a toggle item's checkbox goes from its text's left and top (default -24, 3)</summary>
    public MenuPoint? CheckboxOffset { get; init; }

    /// <summary>
    /// new-episode and new-level: the highlighted episode's or level's best (records.cfg) in a
    /// window beside the list, as Midnight Assault's DrawEpisodeStats and DrawLevelStats
    /// </summary>
    public MenuStatsPanel? StatsPanel { get; init; }

    /// <summary>
    /// A menu laid out for a set number of items (an items-source's skills or classes) that fits
    /// the number the game has: its window grows or shrinks and the items stay centered
    /// </summary>
    public MenuFitItems? FitItems { get; init; }

    /// <summary>
    /// load-game and save-game: where the screen's list, preview and help line go and what they're
    /// drawn in (Ui/LoadSaveScreen.cs); left out, Wolf3D's layout
    /// </summary>
    public MenuLoadSave? LoadSave { get; init; }
}

/// <summary>
/// "load-save": the load and save screens' layout, in 320x200 pixels. The status line (how the
/// list is sorted, whose saves it shows) runs across the top; the list of saves is on the left,
/// a row each; the highlighted save's picture and details are on the right; the help line is at
/// the bottom. Colors are color names, #RRGGBB or palette indices. Every field defaults to
/// Wolf3D's layout.
/// </summary>
public record MenuLoadSave
{
    /// <summary>The font everything on the screen is printed in</summary>
    public string Font { get; init; } = "SmallFont";

    /// <summary>The color behind the text: the window's</summary>
    public string Background { get; init; } = "BKGDCOLOR";

    /// <summary>The status line's top; it starts at the rows' text and ends at the preview's right edge</summary>
    public int StatusY { get; init; } = 49;

    /// <summary>The status line's color</summary>
    public string StatusColor { get; init; } = "READHCOLOR";

    /// <summary>The rows' left edge</summary>
    public int ListX { get; init; } = 8;

    /// <summary>The rows' width</summary>
    public int ListWidth { get; init; } = 128;

    /// <summary>The first row's top</summary>
    public int RowY { get; init; } = 60;

    /// <summary>Pixels from one row's top to the next</summary>
    public int RowHeight { get; init; } = 11;

    /// <summary>How many rows show at once; the rest scroll</summary>
    public int Rows { get; init; } = 10;

    /// <summary>Where a row's text starts, from the row's left edge (it ends as far in from the right)</summary>
    public int TextX { get; init; } = 3;

    /// <summary>Where a row's text starts, from the row's top</summary>
    public int TextY { get; init; } = 1;

    /// <summary>The saves' color</summary>
    public string RowColor { get; init; } = "TEXTCOLOR";

    /// <summary>The save screen's new save row's color</summary>
    public string NewRowColor { get; init; } = "READCOLOR";

    /// <summary>
    /// An outline round every row in this color, each row's bottom edge the next one's top (Blake Stone's);
    /// left out, only the cursor's row has a box
    /// </summary>
    public string? RowBox { get; init; }

    /// <summary>The cursor's row: its text's color</summary>
    public string SelectedColor { get; init; } = "Black";

    /// <summary>The cursor's row: its box's color</summary>
    public string SelectedFill { get; init; } = "TEXTCOLOR";

    /// <summary>The cursor's row: its box's top and left edges</summary>
    public string SelectedOutline { get; init; } = "HIGHLIGHT";

    /// <summary>The cursor's row: its box's bottom and right edges</summary>
    public string SelectedOutlineBottom { get; init; } = "Black";

    /// <summary>The name being typed: its box's width, from the rows' left edge (over the preview)</summary>
    public int EditWidth { get; init; } = 304;

    /// <summary>The name being typed: its box's color, behind the text</summary>
    public string EditFill { get; init; } = "BKGDCOLOR";

    /// <summary>The name being typed: its text's and box outline's color</summary>
    public string EditColor { get; init; } = "HIGHLIGHT";

    /// <summary>The middle of the arrows that show there are rows above or below</summary>
    public int ArrowX { get; init; } = 140;

    /// <summary>
    /// Lines between the status line, the list, the preview and the help line, in rule-color
    /// (the one between the list and the preview at divider-x)
    /// </summary>
    public bool Rules { get; init; } = true;

    /// <summary>The rules' color</summary>
    public string RuleColor { get; init; } = "DEACTIVE";

    /// <summary>The rules' left and right ends</summary>
    public int RuleX { get; init; } = 8;

    /// <summary>The rules' width</summary>
    public int RuleWidth { get; init; } = 305;

    /// <summary>The rule between the list and the preview</summary>
    public int DividerX { get; init; } = 145;

    /// <summary>The preview's left edge; the picture and details are centered in it</summary>
    public int PreviewX { get; init; } = 148;

    /// <summary>The preview's width</summary>
    public int PreviewWidth { get; init; } = 163;

    /// <summary>The picture's top</summary>
    public int ThumbY { get; init; } = 61;

    /// <summary>The picture's width; it's fitted inside, keeping its shape</summary>
    public int ThumbWidth { get; init; } = 112;

    /// <summary>The picture's height</summary>
    public int ThumbHeight { get; init; } = 56;

    /// <summary>The outline round the picture</summary>
    public string ThumbOutline { get; init; } = "DEACTIVE";

    /// <summary>The first detail line's top; left out, 3 pixels below the picture</summary>
    public int? DetailsY { get; init; }

    /// <summary>Pixels from one detail line to the next</summary>
    public int DetailHeight { get; init; } = 9;

    /// <summary>
    /// The detail lines under the picture, top first; left out, the date, level, skill, times,
    /// kills and secrets, and treasure and score, in the language's words
    /// </summary>
    public List<MenuLoadSaveDetail>? Details { get; init; }

    /// <summary>The help line's top</summary>
    public int HelpY { get; init; } = 177;

    /// <summary>The help line's left edge; it's centered across help-width</summary>
    public int HelpX { get; init; }

    /// <summary>The help line's width</summary>
    public int HelpWidth { get; init; } = 320;

    /// <summary>The help line, text or a $language key; left out, $STR_LS_HELPLOAD or $STR_LS_HELPSAVE</summary>
    public string? Help { get; init; }

    /// <summary>The help line's color</summary>
    public string HelpColor { get; init; } = "TEXTCOLOR";

    /// <summary>A shadow one pixel right and down under the help line in this color (bstone's instructions); none when unset</summary>
    public string? HelpShadow { get; init; }

    /// <summary>
    /// While the game loads or saves: a presenter.yaml message box script (^ codes, \r between
    /// lines) over a black screen with the status bar's top bar, as Blake Stone shows "Saving
    /// Game"; left out, Wolf3D's "Loading..." / "Saving..." box with its disk over the menu
    /// </summary>
    public string? ProgressMessage { get; init; }

    /// <summary>With progress-message: text in the top bar where the level's name goes (bstone's "-- SAVING --"), or a $language key</summary>
    public string? ProgressTopText { get; init; }
}

/// <summary>
/// A load-save detail line: text or a $language key, with the highlighted save's {when} (the
/// date, or new save, quicksave or autosave), {map}, {skill} (with a note when it's another
/// game's or was saved with other mods), {time} and {total} (the level's and the game's),
/// {kills}, {secrets} and {treasure} (percentages) and {score} put in
/// </summary>
public record MenuLoadSaveDetail
{
    /// <summary>The line, text or a $language key, with {placeholders}</summary>
    public string Text { get; init; } = "";

    /// <summary>Its color</summary>
    public string Color { get; init; } = "TEXTCOLOR";

    /// <summary>A line too long to fit carries on, cut short if need be, on the next line (a long level name)</summary>
    public bool Wrap { get; init; }
}

/// <summary>
/// "fit-items": the menu's position and components are laid out for `rows` items. With a
/// different number, each `grow` component (by id: a Window or Fill) gets a row-height taller or
/// shorter for each, from `min-rows` up to `max-rows`, and it and each `move` component (a title
/// above it, say) shift up or down by half that so the middle stays put. The items are centered
/// on the same middle. Past max-rows they scroll (visible-rows), with marks at the first grow
/// component's right edge. The menu's pictures (Wolf3D's skill face, the class picture) stay
/// where the layout puts them.
/// </summary>
public record MenuFitItems
{
    /// <summary>How many items the menu's position and components are laid out for</summary>
    public int Rows { get; init; }

    /// <summary>
    /// The fewest rows the grow components shrink to, keeping room for the picture beside them
    /// (skills' and classes' pic-name); without any pictures they shrink to the items. Default 1.
    /// </summary>
    public int? MinRows { get; init; }

    /// <summary>The most rows the grow components grow to; more items scroll. Unset, they grow for all of them.</summary>
    public int? MaxRows { get; init; }

    /// <summary>Ids of the components that grow and shrink with the items (and shift to stay centered)</summary>
    public List<string> Grow { get; init; } = [];

    /// <summary>Ids of the components that shift with the grow components, keeping their size</summary>
    public List<string> Move { get; init; } = [];
}

/// <summary>
/// "stats-panel": a window (x, y, width, height) with a title and lines of the highlighted
/// level's best, or the episode's levels' (their times added up, their percentages averaged with a
/// level never finished counting as nothing, their counts added up). Text starts at x + margin,
/// the title at title-x, each line line-height below the last, its value at value-x.
/// </summary>
public record MenuStatsPanel
{
    /// <summary>The window's left edge, in 320x200 pixels</summary>
    public int X { get; init; }

    /// <summary>The window's top edge</summary>
    public int Y { get; init; }

    /// <summary>The window's width</summary>
    public int Width { get; init; } = 104;

    /// <summary>The window's height with every line shown; it's a line-height shorter for each hidden one</summary>
    public int Height { get; init; } = 64;

    /// <summary>The window's color</summary>
    public string WindowColor { get; init; } = "BKGDCOLOR";

    /// <summary>Pixels from the window's left edge to the text</summary>
    public int Margin { get; init; } = 8;

    /// <summary>Pixels from the window's top edge to the title</summary>
    public int Top { get; init; } = 4;

    /// <summary>The text's font</summary>
    public string Font { get; init; } = "SmallFont";

    /// <summary>The lines' color</summary>
    public string Color { get; init; } = "TEXTCOLOR";

    /// <summary>The title (text or a $language key), at title-x, in title-color</summary>
    public string Title { get; init; } = "";

    /// <summary>Where the title starts, from the text's left</summary>
    public int TitleX { get; init; } = 32;

    /// <summary>The title's color</summary>
    public string TitleColor { get; init; } = "HIGHLIGHT";

    /// <summary>Pixels from the title to the first line, and from one line to the next</summary>
    public int LineHeight { get; init; } = 12;

    /// <summary>Where the values start, from the text's left</summary>
    public int ValueX { get; init; } = 64;

    /// <summary>The lines, top first</summary>
    public List<MenuStatsLine> Lines { get; init; } = [];
}

/// <summary>
/// A stats-panel line: its label (text or a $language key) and value: time (h:mm:ss), kill,
/// secret (percentages), or objective.NAME, a percentage, or with count: true the number done.
/// With hide-empty, an objective line shows only where there's any of it (the campaign's Kilroys).
/// value-x moves the value from the panel's (the time's sits further left).
/// </summary>
public record MenuStatsLine
{
    /// <summary>The label, text or a $language key</summary>
    public string Label { get; init; } = "";

    /// <summary>What's shown: time, kill, secret or objective.NAME</summary>
    public string Value { get; init; } = "";

    /// <summary>An objective's number done rather than its percentage</summary>
    public bool Count { get; init; }

    /// <summary>An objective line shows only where there's any of that objective</summary>
    public bool HideEmpty { get; init; }

    /// <summary>Where this line's value starts, in place of the panel's value-x</summary>
    public int? ValueX { get; init; }
}

/// <summary>
/// A menu's highlight bar (Blake Stone's), in place of Wolf3D's gun: a bar behind the item the
/// cursor is on, flashing on and off. Colors are color names, #RRGGBB or palette indices.
/// </summary>
public record MenuCursorInfo
{
    /// <summary>The bar's left edge</summary>
    public int X { get; init; }

    /// <summary>How far below an item's top the bar starts</summary>
    public int YOffset { get; init; }

    /// <summary>The bar's width</summary>
    public int Width { get; init; } = 100;

    /// <summary>The bar's height</summary>
    public int Height { get; init; } = 9;

    /// <summary>The bar's color</summary>
    public string Color { get; init; } = "HIGHLIGHT";

    /// <summary>What the bar is erased to: the menu's background</summary>
    public string EraseColor { get; init; } = "BKGDCOLOR";

    /// <summary>Tics the bar stays on, and then off, as it flashes; 0 for one that stays on</summary>
    public int FlashTics { get; init; } = 40;
}

public record MenuPoint
{
    /// <summary>Across, in pixels</summary>
    public int X { get; init; }

    /// <summary>Down, in pixels</summary>
    public int Y { get; init; }
}

/// <summary>
/// "selection-pic": where the highlighted item's picture goes (x, y: its top left), and the box
/// cleared before it's drawn, so a smaller picture doesn't leave a bigger one's edges showing.
/// Without a width and height nothing is cleared, except on the class menu, which clears
/// 96x100 as it does without a selection-pic.
/// </summary>
public record MenuSelectionPic : MenuPoint
{
    /// <summary>The cleared box's width, from x</summary>
    public int? Width { get; init; }

    /// <summary>The cleared box's height, from y</summary>
    public int? Height { get; init; }

    /// <summary>What the box is cleared to: the menu's background (default BKGDCOLOR)</summary>
    public string? Color { get; init; }
}

/// <summary>
/// "scroll-marks": the arrows by the first and last items shown, saying there are more above or below
/// </summary>
public record MenuScrollMarks
{
    /// <summary>The arrows' middle, across (default the menu's own place for them)</summary>
    public int? X { get; init; }

    /// <summary>Whether each has how many items are that way ("4 more") to its left (default true)</summary>
    public bool Counts { get; init; } = true;
}

/// <summary>
/// "description-line": the line the highlighted item's description goes on, centered between x
/// and x + width with y its top; the box (width by height) is cleared first when it has a
/// background. With more than one of `lines`, the text is wrapped to the width and starts at x.
/// </summary>
public record MenuDescriptionLine : MenuPoint
{
    /// <summary>Its width, from x (default the screen's, 320)</summary>
    public int Width { get; init; } = 320;

    /// <summary>The cleared box's height, from y (default 8)</summary>
    public int Height { get; init; } = 8;

    /// <summary>How many lines it has room for (default 1, not wrapped); a longer description ends in "..."</summary>
    public int Lines { get; init; } = 1;

    /// <summary>The font (default the menu's own, or LargeFont)</summary>
    public string? Font { get; init; }

    /// <summary>The text's color (default TEXTCOLOR)</summary>
    public string Color { get; init; } = "TEXTCOLOR";

    /// <summary>A shadow one pixel right and down in this color; none when unset</summary>
    public string? ShadowColor { get; init; }

    /// <summary>What the box is cleared to before each description; not cleared when unset</summary>
    public string? Background { get; init; }
}

public record ComponentEntry
{
    /// <summary>
    /// What's drawn: Background (the screen filled with color, or game-info's menu.backdrop with
    /// the color round it on a wide screen), Window (a rectangle with an
    /// outline), Fill (a plain rectangle), Graphic (a picture), Stripe (the band across the top,
    /// game-info menu.stripe) or Label (a line of text). Its params set what it has.
    /// </summary>
    public string? Type { get; init; }
    /// <summary>
    /// What the component has: one mapping (`params: { x: 68, y: 52 }`) or a list of one-key
    /// mappings (`- x: 68`), read either way as that list (MenuParamsNodeDeserializer)
    /// </summary>
    public List<Dictionary<string, string>> Params { get; init; } = [];
    /// <summary>
    /// Only draw this in these game packs ("wolf3d", "spear"); unset means every pack
    /// </summary>
    public List<string>? GamePacks { get; init; }

    /// <summary>A name a mod's menudefs can change or remove this by ("title", say: MergeYaml)</summary>
    public string? Id { get; init; }

    /// <summary>MergeYaml's own (a mod's menudefs placing or removing an entry); nothing at run time</summary>
    public string? Before { get; init; }

    /// <summary>A mod's menudefs: places this entry after the one with this id</summary>
    public string? After { get; init; }

    /// <summary>A mod's menudefs: true takes out the entry with this one's id</summary>
    public bool Remove { get; init; }
}

public record MenuItemEntry
{
    /// <summary>
    /// Stable name code uses to find this item, so the YAML can be reordered safely
    /// </summary>
    public string? Id { get; init; } = null;

    /// <summary>
    /// What kind of row it is: MenuSwitcher (runs its action), ToggleMenuItem (on or off, with a
    /// checkbox), ChoiceMenuItem (one of a list, stepped with left and right), SliderMenuItem (a
    /// level, as the volumes), MusicMenuItem (plays its music), ControlMenuItem (a Customize
    /// Controls row), HeaderMenuItem (a title over rows) or BlankMenuItem (an empty row)
    /// </summary>
    public string Type { get; init; } = null!;

    /// <summary>The item's text, or a $language key</summary>
    public string Text { get; init; } = null!;

    /// <summary>A letter that jumps the cursor to the item</summary>
    public string? ShortKey { get; init; } = null;

    /// <summary>false greys the item out, and it can't be picked</summary>
    public bool Enabled { get; init; } = true;

    /// <summary>
    /// What a MenuSwitcher runs when picked: one of the game's CP_ actions, or CP_Menu (menu:),
    /// CP_Article (article:), CP_Lua (function:) or CP_TextScreen (script:)
    /// </summary>
    public string? Action { get; init; } = null;

    /// <summary>The music a MusicMenuItem plays when picked (the jukebox)</summary>
    public string? Music { get; init; } = null;
    /// <summary>
    /// The control a row of the Customize Controls screen binds, by its controls.cfg name ("attack", "am_zoomin")
    /// </summary>
    public string? Control { get; init; } = null;
    /// <summary>
    /// Only include this item in these game packs ("wolf3d", "spear"); unset means every pack
    /// </summary>
    public List<string>? GamePacks { get; init; } = null;
    /// <summary>The presenter text a CP_TextScreen item shows (a VGAGRAPH text)</summary>
    public string? Script { get; init; } = null;
    /// <summary>Drawn in the read-it colors (READCOLOR, READHCOLOR), like Wolf3D's "Read This!"</summary>
    public bool Highlighted { get; init; } = false;

    /// <summary>
    /// The main menu's help item (Wolf3D's "Read This!", Blake Stone's "Instructions"): F1 in
    /// play runs it, and starting or loading a game draws it plainly again, no longer highlighted
    /// </summary>
    public bool Help { get; init; } = false;

    /// <summary>
    /// What the item does, printed on the menu's description-line while it's highlighted
    /// (Blake Stone's Game Switches: "TOGGLES LIGHT SOURCING IN HALLWAYS"); text or a $language key
    /// </summary>
    public string? Description { get; init; }

    /// <summary>The menudefs menu a CP_Menu item opens</summary>
    public string? Menu { get; init; } = null;

    /// <summary>The text (texts/) a CP_Article item shows, as an article (a level's briefing's reader)</summary>
    public string? Article { get; init; } = null;

    /// <summary>The script function (a Lua global) a CP_Lua item calls</summary>
    public string? Function { get; init; } = null;

    /// <summary>MergeYaml's own (a mod's menudefs placing or removing an entry); nothing at run time</summary>
    public string? Before { get; init; }

    /// <summary>A mod's menudefs: places this entry after the one with this id</summary>
    public string? After { get; init; }

    /// <summary>A mod's menudefs: true takes out the entry with this one's id</summary>
    public bool Remove { get; init; }
}