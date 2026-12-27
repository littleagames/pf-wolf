using PFWolf.Assets;

namespace PFWolf.Definitions;

/// <summary>
/// A statusbar.yaml part's fields: StatusBarElement's, each with its doc comment, with the
/// names that are pictures, fonts, colors and sounds marked so they're offered. Every part is
/// read as the same type, so which fields one reads goes by its name (<see cref="AppliesTo(string, string)"/>),
/// as the game draws it (Ui/StatusBarDrawing.cs, PlayScreen, Radar, PlayerWeapons).
/// </summary>
public static class StatusBarSchema
{
    /// <summary>A part the game draws: its name ("icon-" and "count-" start a name of the modder's own), and what it is</summary>
    public sealed record Part(string Name, string Description);

    // Every placed part reads these
    private static readonly string[] Placed = ["x", "y", "top", "pin"];

    // What a part's box is cleared with before it's drawn again
    private static readonly string[] Box = ["box", "box-color", "box-pic", "box-fill"];

    // A number, as LatchNumber draws it
    private static readonly string[] Number = [.. Placed, .. Box, "digits", "font", "color", "prefix", "suffix", "align", "behind"];

    // A line of text, as DrawStatusText draws it
    private static readonly string[] Text = [.. Placed, .. Box, "font", "color", "align"];

    private static readonly (Part Part, string[] Keys)[] Table =
    [
        (new("background", "The status bar itself: its picture across the bottom of the screen, how many lines it takes from the view, and how its parts line up on a wide screen"),
            ["pic", "height", "overlay", "side-color", "pin-edges"]),
        (new("top", "A bar across the top of the screen as well (Blake Stone's): its picture and height. A part with top: true goes on it"),
            ["pic", "height", "side-color"]),
        (new("border", "The border round a view smaller than the screen: the picture's own border-colored areas, painted over when the border is another color"),
            ["sides", "rects"]),
        (new("numbers", "The font and color the numbers use when a part doesn't name its own"),
            ["font", "color"]),
        (new("level", "The floor number (a map's level-label in its place)"), [.. Number, "add"]),
        (new("score", "The score (frags in a deathmatch, the team's score in a team game)"), [.. Number, "count-up"]),
        (new("lives", "The lives left"), [.. Number, "sound"]),
        (new("health", "The health"), Number),
        (new("armor", "The armor"), Number),
        (new("ammo", "The ammo of the weapon in hand"), [.. Number, "only-with-ammo", "item"]),
        (new("clip", "The rounds in the weapon in hand's magazine (weapon.magazine)"), Number),
        (new("face", "The player's face: by health, grinning, wincing, in god mode, bored, dead"),
            [.. Placed, .. Box, "faces", "dead", "killed-by", "grin", "ouch", "ouch-damage", "god", "waiting", "waiting-tics"]),
        (new("keys", "The keys: each key class's statusbarslot, as pictures or colored squares"),
            [.. Placed, "spacing", "spacing-x", "rows", "column-spacing", "size", "key-pics"]),
        (new("weapon", "The weapon in hand's picture (its inventory.icon)"), Placed),
        (new("weapon-corner", "Planet Strike's corner under the weapon picture, a picture for each weapon"), [.. Placed, "weapon-pics"]),
        (new("other-weapons", "The weapons carried besides the one in hand (not the uncounted ones: the knife), for a game with a weapon-limit"),
            [.. Placed, .. Box, "weapon-pics", "shrink", "count", "spacing", "spacing-x"]),
        (new("weapon-name", "The weapon in hand's name (its tag)"), Text),
        (new("weapon-slots", "The weapon slot numbers, colored for the weapon in hand, the ones held and the empty ones (Midnight Assault's)"),
            [.. Placed, .. Box, "slots", "font", "colors"]),
        (new("charge", "A charging weapon's light (weapon.chargetics): ready, or still charging"), [.. Placed, "ready", "wait"]),
        (new("ammo-gauge", "A strip of segments lit for how full the weapon in hand's ammo is (Blake Stone's)"),
            [.. Placed, "width", "segments", "segment-height", "levels"]),
        (new("radar-gauge", "A strip of segments lit for how much of an item is left: the radar's power (Planet Strike's)"),
            [.. Placed, "width", "segments", "segment-height", "levels", "item"]),
        (new("radar", "A map round the player (Planet Strike's radar, Midnight Assault's corner map)"),
            [.. Placed, "tiles", "zoom-pics", "zoom-x", "zoom-y", "rotate", "enemies", "maps-only", "colors", "item", "empty-message"]),
        (new("power-meter", "A throw cooking, a vehicle's throttle, or the suspicion meter, as a bar in its box (Midnight Assault's)"),
            [.. Placed, .. Box, "pic", "color", "levels"]),
        (new("level-timer", "The time left on a level against the clock (game-info time-limit)"), Number),
        (new("level-timer-label", "The level timer's label"), [.. Text, "text"]),
        (new("enemy-health", "Health bars for the enemies after the player that have healthbar: true (Midnight Assault's)"),
            [.. Placed, "height", "spacing", "box-color", "width", "levels", "color", "count"]),
        (new("enemy-health-label", "The enemy health bars' label, while any show"), [.. Text, "text"]),
        (new("use-hint", "A picture for what the use key would act on, by its hint name (Midnight Assault's)"), [.. Placed, "hints", "frame-tics"]),
        (new("location", "The level's name (Blake Stone's top bar), or text in its place while loading or with the debug keys on"),
            [.. Text, "loading-text", "debug-text"]),
        (new("info-area", "Blake Stone's message area: messages, else its idle text and what's left to do on the floor"),
            [.. Placed, "pic", "box", "box-color", "font", "color", "size", "idle-text", "ready-text", "idle-goals", "script-shadow", "script-background"]),
        (new("message-light", "Blake Stone's message light: lit while the info area shows a message"), [.. Placed, "lit", "dim"]),
        (new("heart-monitor", "Blake Stone's heart monitor: the scrolling trace and the beating heart"),
            [.. Placed, "segment-pic", "count", "segment-width", "scroll-tics", "pulse-tics", "heart-x", "heart-y", "heart-good", "heart-bad", "heart-off",
                "bad-below", "beat-sound"]),
        (new(IconPrefix, "A picture of the modder's own at x, y (icon-anything): a heart by the health, a divider by the clip"),
            [.. Placed, "pic", "only-with-magazine"]),
        (new(CountPrefix, "How many of an inventory item the player holds (count-anything): medkits, grenades"), [.. Number, "item"]),
    ];

    /// <summary>The start of a picture part's name, and of an item count's</summary>
    public const string IconPrefix = "icon-", CountPrefix = "count-";

    /// <summary>The parts the game draws, in the order a status bar's usually written</summary>
    public static IReadOnlyList<Part> Parts { get; } = [.. Table.Select(row => row.Part)];

    private static readonly Dictionary<string, HashSet<string>> KeysByPart =
        Table.ToDictionary(row => row.Part.Name, row => row.Keys.ToHashSet(StringComparer.OrdinalIgnoreCase), StringComparer.OrdinalIgnoreCase);

    /// <summary>The part a name is (icon-heart is an icon-), or null for one the game doesn't draw</summary>
    public static Part? PartOf(string name)
    {
        if (name.StartsWith("icon", StringComparison.OrdinalIgnoreCase))
            return Parts.First(part => part.Name == IconPrefix);
        if (name.StartsWith("count", StringComparison.OrdinalIgnoreCase))
            return Parts.First(part => part.Name == CountPrefix);
        return Parts.FirstOrDefault(part => part.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>Whether the part named <paramref name="part"/> reads the key <paramref name="key"/>; a part the game doesn't draw reads them all, as far as anyone knows</summary>
    public static bool AppliesTo(string key, string part)
        => PartOf(part) is not { } known || KeysByPart[known.Name].Contains(key);

    //
    // statusbar-fullscreen.yaml: the same parts, drawn over the view while it's full screen
    // (StatusBarDrawing.FullScreenLayout, PlayScreen.DrawStatusOverlay). Its background is always
    // drawn over the view, with no sides filled; the border is always the bar's own.
    //

    private static readonly Part FullScreenBackground = new("background",
        "The full-screen bar's picture, drawn over the bottom of the view (none: just its parts); its height is how far up from "
        + "the bottom its parts' y counts (none: from the bottom itself, so they need a y above 0 to show, or top: true); "
        + "and how its parts line up on a wide screen");

    // What the full-screen background reads
    private static readonly HashSet<string> FullScreenBackgroundKeys = new(["pic", "height", "pin-edges"], StringComparer.OrdinalIgnoreCase);

    /// <summary>The parts the game draws with the view full screen: all but the border</summary>
    public static IReadOnlyList<Part> FullScreenParts { get; } =
        [.. Parts.Where(part => part.Name != "border").Select(part => part.Name == "background" ? FullScreenBackground : part)];

    /// <summary>The part a name is in the status bar, or (<paramref name="fullScreen"/>) the full-screen bar; null for one the game doesn't draw there</summary>
    public static Part? PartOf(string name, bool fullScreen)
        => !fullScreen ? PartOf(name)
           : name.Equals("background", StringComparison.OrdinalIgnoreCase) ? FullScreenBackground
           : name.Equals("border", StringComparison.OrdinalIgnoreCase) ? null
           : PartOf(name);

    /// <summary><see cref="AppliesTo(string, string)"/> in the status bar, or (<paramref name="fullScreen"/>) the full-screen bar</summary>
    public static bool AppliesTo(string key, string part, bool fullScreen)
        => fullScreen && part.Equals("background", StringComparison.OrdinalIgnoreCase)
            ? FullScreenBackgroundKeys.Contains(key)
            : AppliesTo(key, part);

    public static FieldSchema Build()
    {
        var fields = FieldSchema.For(typeof(StatusBarElement)).Fields.Select(field => field.Key switch
        {
            "pin" => Choice(field, ["left", "right", "center"]),
            "align" => Choice(field, ["left", "right", "center"]),
            "box-fill" => Choice(field, ["bar"]),
            "dead" or "grin" or "ouch" or "ready" or "wait" or "lit" or "dim" or "heart-good" or "heart-bad" or "heart-off"
                => FieldSchema.Value(field.Key, FieldType.Text, field.Description, hint: FieldHint.Picture),
            "god" or "waiting"
                => FieldSchema.List(field.Key, field.Description, FieldSchema.Value("", FieldType.Text, "A picture", hint: FieldHint.Picture)),
            "killed-by" => FieldSchema.Entries("killed-by", field.Description,
                FieldSchema.Value("", FieldType.Text, "The face, for this class", hint: FieldHint.Picture)),
            "weapon-pics" => FieldSchema.Entries("weapon-pics", field.Description,
                FieldSchema.Value("", FieldType.Text, "The picture, for this weapon class", hint: FieldHint.Picture)),
            "key-pics" => FieldSchema.Entries("key-pics", field.Description,
                FieldSchema.Value("", FieldType.Text, "The picture, for this key class", hint: FieldHint.Picture)),
            "hints" => FieldSchema.Entries("hints", field.Description,
                FieldSchema.List("", "The hint's pictures, back and forth", FieldSchema.Value("", FieldType.Text, "A picture", hint: FieldHint.Picture))),
            "colors" => FieldSchema.Entries("colors", field.Description,
                FieldSchema.Value("", FieldType.Text, "A color name, #RRGGBB or palette index", hint: FieldHint.Color)),
            _ => field,
        }).ToList();
        return FieldSchema.Record("part", "A part of the status bar, by its name: what the game draws there and where", fields);
    }

    // A choice that's left out says nothing (the game's own default), so it's offered as text with those names
    private static FieldSchema Choice(FieldSchema field, IReadOnlyList<string> choices)
        => FieldSchema.Value(field.Key, FieldType.Choice, field.Description, field.Default, choices: choices);
}
