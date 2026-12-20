namespace PFWolf.Assets;

public record DefaultMapInfo
{
    // Wolf3D's, for a game-info that doesn't say (a new stand-alone game's)

    /// <summary>#RRGGBB below the horizon, where no floor flat or floor sky is drawn</summary>
    public string FloorColor { get; init; } = "#717171";

    /// <summary>#RRGGBB above the horizon, where no ceiling flat or sky is drawn</summary>
    public string CeilingColor { get; init; } = "#383838";

    /// <summary>
    /// The story walls with no block of their own (plane 3) run up to, from story 1: how many 64
    /// unit stories tall they are
    /// </summary>
    public int WallHeight { get; init; } = 1;

    /// <summary>
    /// The player's story (1-8). A tile's block (plane 3: start and stop stories) that takes it in
    /// is a wall; one that ends below it is floor, stood on or looked down onto; one that starts
    /// above it is overhead.
    /// </summary>
    public int Story { get; init; } = 1;

    /// <summary>
    /// Which of a pushwall's stories move when it's pushed, for an A_PushWall or A_MoveWall that
    /// doesn't say: all (the whole column), above (the player's story and up; what's below stays
    /// as floor) or story (only the player's story; what's below and above stay)
    /// </summary>
    public string PushwallStories { get; init; } = "all";

    /// <summary>
    /// What a message's {floor-text} says, for a map without its own floor-text (Blake Stone's
    /// barrier switches' "ON FLOOR {floor}"); null for nothing
    /// </summary>
    public string? FloorText { get; init; } = null;

    /// <summary>
    /// Graphic (or wall texture) drawn in place of the ceiling color; null for none
    /// </summary>
    public string? Sky { get; init; } = null;

    /// <summary>A star sky above the horizon in place of a sky picture (and behind clouds); null for none</summary>
    public StarSkyInfo? StarSky { get; init; } = null;

    /// <summary>Clouds drifting over the sky (or the ceiling color); null for none</summary>
    public CloudSkyInfo? CloudSky { get; init; } = null;

    /// <summary>
    /// Graphic (or wall texture) drawn below the horizon in place of the floor color, showing
    /// where no floor flat is drawn (Midnight Assault's floor parallax); null for none
    /// </summary>
    public string? FloorSky { get; init; } = null;

    /// <summary>The floor sky drawn upside down, a reflection of a sky in water</summary>
    public bool FloorSkyMirror { get; init; }

    /// <summary>
    /// Texture on every floor tile the flat plane doesn't give one (see mapdefs flats); null
    /// leaves them the floor color
    /// </summary>
    public string? DefaultFloor { get; init; } = null;

    /// <summary>
    /// Texture on every ceiling tile the flat plane doesn't give one; null leaves them the
    /// ceiling color (or the sky). A sky is behind ceiling flats, so this covers it but for see-through pixels.
    /// </summary>
    public string? DefaultCeiling { get; init; } = null;

    /// <summary>
    /// Rain or snow falling on every level: a name in weather-types (or a built-in one: rain,
    /// heavy-rain, snow, blizzard); null or none for clear weather
    /// </summary>
    public string? Weather { get; init; } = null;

    /// <summary>
    /// Distance shading (night, fog) on every level; null leaves levels unshaded
    /// </summary>
    public ShadingInfo? Shading { get; init; } = null;

    /// <summary>
    /// Light zones every level has, by zone id (the zone plane's value); a map's own zones
    /// override these value by value
    /// </summary>
    public Dictionary<int, ZoneInfo> Zones { get; init; } = [];

    /// <summary>
    /// The reverb every level starts with, until the player steps into a zone with a reverb of its
    /// own (Gameplay/ZoneReverb.cs): one of Creative's presets by name (cave, sewer-pipe,
    /// stone-corridor...; the sound reference lists them), or none for dry (the default)
    /// </summary>
    public string? Reverb { get; init; }

    /// <summary>Tics (70 a second) a change of reverb crossfades over (default 35)</summary>
    public int? ReverbFade { get; init; }
}

/// <summary>
/// A night sky of stars, drawn above the horizon in place of a sky picture (Wolf4SDL's
/// wl_atmos DrawStarSky, End of Destiny's sky levels): stars all around, nearer ones brighter,
/// turning with the view, on black; and a moon in one direction
/// </summary>
public record StarSkyInfo
{
    /// <summary>How many stars</summary>
    public int Stars { get; init; } = 500;

    /// <summary>The brightest star's palette index; fainter ones are the next 15 (Wolf3D's white to dark grey)</summary>
    public int Color { get; init; } = 15;

    /// <summary>The moon, in the direction of moon-angle (degrees, 0 east, counterclockwise); false for none</summary>
    public bool Moon { get; init; } = true;

    /// <summary>The moon's direction, in degrees: 0 east, counterclockwise</summary>
    public double MoonAngle { get; init; } = 45;

    /// <summary>What's behind the stars: a color name, #RRGGBB or palette index</summary>
    public string Background { get; init; } = "0";
}

/// <summary>
/// Clouds drifting high over the level (Wolf4SDL's wl_cloudsky, End of Destiny's sky levels):
/// a cloud picture made from a seed, as wl_cloudsky makes it, on a plane four stories above the
/// eye, moving the way angle says at speed. Drawn over a star sky (or the ceiling color), which
/// shows through where its colors say none.
/// </summary>
public record CloudSkyInfo
{
    /// <summary>The cloud picture's seed (wl_cloudsky's: any number makes its own clouds)</summary>
    public uint Seed { get; init; } = 626;

    /// <summary>How fast they move, in global units a tic (65536 a tile)</summary>
    public int Speed { get; init; } = 100;

    /// <summary>Which way they move, in degrees</summary>
    public int Angle { get; init; } = 200;

    /// <summary>
    /// Palette indices the cloud picture's values map to, darkest cloud first in wl_cloudsky's
    /// order; "none" leaves that much of it see-through. End of Destiny's: 31, 30, 29, 28, then
    /// three see-through.
    /// </summary>
    public List<string> Colors { get; init; } = ["31", "30", "29", "28", "none", "none", "none"];
}

/// <summary>
/// Rain or snow: particles falling all around the view, but not under a ceiling flat or an
/// arch, nor inside walls. Speeds are in texels a tic (64 a story, 70 tics a second).
/// </summary>
public record WeatherInfo
{
    /// <summary>The kinds every game has, which game-info weather-types can add to or replace</summary>
    public static IReadOnlyDictionary<string, WeatherInfo> BuiltIn { get; } = new Dictionary<string, WeatherInfo>(StringComparer.OrdinalIgnoreCase)
    {
        ["rain"] = new() { Kind = "rain", Count = 500, FallSpeed = 7, Length = 12, Color = "#A0A8B8" },
        ["heavy-rain"] = new() { Kind = "rain", Count = 1500, FallSpeed = 9, WindX = 1.5, Gust = 0.6, Length = 20, Color = "#A8B0C0" },
        ["snow"] = new() { Kind = "snow", Count = 800, FallSpeed = 0.7, Size = 1.5, Drift = 6, Color = "#E8E8F0" },
        ["blizzard"] = new() { Kind = "snow", Count = 4000, FallSpeed = 1.4, WindX = 5, WindY = 1.5, Gust = 0.7, GustTics = 200, Size = 1.5, Drift = 4,
            Color = "#F0F0F8", Distance = 6 },
    };

    /// <summary>What "none" is called: no weather, in place of the default map's</summary>
    public const string None = "none";

    /// <summary>The kinds a game's levels can name: the built-in ones, with its game-info's weather-types over them</summary>
    public static Dictionary<string, WeatherInfo> TypesOf(GameInfoAsset? gameInfo)
    {
        var types = new Dictionary<string, WeatherInfo>(BuiltIn, StringComparer.OrdinalIgnoreCase);
        foreach (var (name, info) in gameInfo?.WeatherTypes ?? [])
            types[name] = info;
        return types;
    }

    /// <summary>rain (streaks) or snow (flakes)</summary>
    public string Kind { get; init; } = "rain";

    /// <summary>How many particles fall in the box around the view (2 x distance tiles across)</summary>
    public int Count { get; init; } = 600;

    /// <summary>How fast they fall</summary>
    public double FallSpeed { get; init; } = 6;

    /// <summary>How fast the wind carries them east (negative: west)</summary>
    public double WindX { get; init; }

    /// <summary>How fast the wind carries them south (negative: north)</summary>
    public double WindY { get; init; }

    /// <summary>How much the wind rises and falls, as a share of it: 0 steady, 1 from still to twice as strong</summary>
    public double Gust { get; init; }

    /// <summary>How long a gust takes to come and go, in tics</summary>
    public int GustTics { get; init; } = 280;

    /// <summary>Rain only: whether drops splash where they land on open floor</summary>
    public bool Splashes { get; init; } = true;

    /// <summary>Rain only: how long a streak is, in texels</summary>
    public double Length { get; init; } = 12;

    /// <summary>Snow only: how big a flake is, in texels</summary>
    public double Size { get; init; } = 1.5;

    /// <summary>Snow only: how far a flake sways from side to side, in texels</summary>
    public double Drift { get; init; }

    /// <summary>A color name, #RRGGBB or palette index; dimmed with distance</summary>
    public string Color { get; init; } = "#B0B8C8";

    /// <summary>How far away, in tiles, they're drawn</summary>
    public int Distance { get; init; } = 8;

    /// <summary>
    /// The amount falling changes as the level's played (End of Destiny's variable weather): it
    /// starts with none (40 in 100), some (20 in 100) or all of count (40 in 100); every
    /// vary-every seconds there's a vary-chance it starts to thicken or thin (whichever it can,
    /// else either), by vary-rate of count a second, until it's all or none
    /// </summary>
    public bool Vary { get; init; }

    /// <summary>Seconds between the chances for the amount to start changing</summary>
    public double VaryEvery { get; init; } = 20;

    /// <summary>The chance each time, 0 to 1</summary>
    public double VaryChance { get; init; } = 0.2;

    /// <summary>How fast it changes, as a share of count a second</summary>
    public double VaryRate { get; init; } = 0.02;
}

/// <summary>
/// How the tiles of a light zone (those with its id on the zone plane, plane 5; 0 is no zone,
/// the level's light) are lit, in place of the level's light. Walls take the light of the tile
/// they're seen from, floors and ceilings their own tile's, sprites the tile they're on.
/// Distance still fades them as the level's shading says. Switches and actor states change
/// zones as the level is played (A_SetZoneLight, A_ToggleZoneLight, A_SetZoneEffect), and saved
/// games keep the changes.
/// </summary>
public record ZoneInfo
{
    /// <summary>Light, 0 (black) to 255 (full, the default)</summary>
    public int? Light { get; init; }

    /// <summary>#RRGGBB the light is tinted with (default white: no tint), e.g. "#FF4040" for red emergency lighting</summary>
    public string? Color { get; init; }

    /// <summary>
    /// How the light moves by itself: none (the default), flicker (jumps between low and the
    /// light at random, up to tics apart), pulse (glows down to low and back every tics) or
    /// strobe (the light for bright-tics, then low, every tics)
    /// </summary>
    public string? Effect { get; init; }

    /// <summary>The effect's dark end, 0 to 255 (default half the light)</summary>
    public int? Low { get; init; }

    /// <summary>The effect's timing, 70 a second (default flicker 8, pulse 70, strobe 35)</summary>
    public int? Tics { get; init; }

    /// <summary>How long a strobe stays at the light each time (default 5)</summary>
    public int? BrightTics { get; init; }

    /// <summary>
    /// A sound (sound-seq name) looped, unplaced, while the player is in the zone: rain, crickets,
    /// a train (Gameplay/ZoneAmbience.cs). "none" is silence; a zone without one leaves whatever's
    /// playing as it is.
    /// </summary>
    public string? Ambient { get; init; }

    /// <summary>Played in place of ambient while the player's in disguise</summary>
    public string? AmbientDisguised { get; init; }

    /// <summary>
    /// Played in place of ambient while no enemy has noticed the player yet on the level
    /// (Gameplay/Stealth.cs: Midnight Assault's piano bar, its stealthActive); in disguise,
    /// ambient-disguised comes first
    /// </summary>
    public string? AmbientUndetected { get; init; }

    /// <summary>
    /// Tics (70 a second) the ambient sound takes to fade over as the player steps into the
    /// zone, the last zone's sound fading out as this one's fades in (default 0: at once). It's
    /// the zone stepped into that says
    /// </summary>
    public int? AmbientFade { get; init; }

    /// <summary>
    /// A second sound looped over ambient (rain on the roof over the wind), fading as ambient-fade
    /// says. A zone with any ambient sound sets both loops: without an ambient-2, the second stops
    /// as the player steps in. "none" is silence
    /// </summary>
    [YamlDotNet.Serialization.YamlMember(Alias = "ambient-2")]
    public string? Ambient2 { get; init; }

    /// <summary>Played in place of ambient-2 while the player's in disguise</summary>
    [YamlDotNet.Serialization.YamlMember(Alias = "ambient-2-disguised")]
    public string? Ambient2Disguised { get; init; }

    /// <summary>Played in place of ambient-2 while no enemy has noticed the player yet on the level</summary>
    [YamlDotNet.Serialization.YamlMember(Alias = "ambient-2-undetected")]
    public string? Ambient2Undetected { get; init; }

    /// <summary>
    /// The reverb the player hears in the zone, as they step in (Gameplay/ZoneReverb.cs): a preset's
    /// name (cave, sewer-pipe, hallway...), or none for dry. A zone without one leaves the reverb as
    /// it is, so a doorway between two rooms doesn't flicker
    /// </summary>
    public string? Reverb { get; init; }

    /// <summary>Tics the reverb takes to crossfade as the player steps in; the map's reverb-fade when left out</summary>
    public int? ReverbFade { get; init; }

    /// <summary>
    /// Whether it says anything about light. A zone with only ambient sound isn't a light zone:
    /// its tiles keep the level's light.
    /// </summary>
    public bool HasLight => Light != null || Color != null || Effect != null || Low != null || Tics != null || BrightTics != null;
}

/// <summary>
/// How the textures of the tiles with its tag (the tag plane, plane 4) slide along, as Midnight
/// Assault's scrolling walls and flats: conveyor belts, waterfalls, moving water. Speeds are in
/// texels a tic (64 a tile, 70 tics a second; Midnight Assault's fast was 2, its medium 0.333);
/// negative goes the other way. Set per map only (maps: NAME: scrollers:). Switches and actor
/// states start, stop and re-speed it (A_StartScroll, A_StopScroll, A_ToggleScroll, A_SetScroll),
/// and saved games keep the changes.
/// </summary>
public record ScrollerInfo
{
    /// <summary>On a wall face, to the right as you look at it; on a floor or ceiling, east</summary>
    public double X { get; init; }

    /// <summary>On a wall face, down; on a floor or ceiling, south</summary>
    public double Y { get; init; }

    /// <summary>Whether the faces of tagged walls scroll (not door jambs, doors, lintels, arch undersides or wall patches)</summary>
    public bool Walls { get; init; } = true;

    /// <summary>Whether the floor flats of tagged tiles scroll</summary>
    public bool Floor { get; init; } = true;

    /// <summary>Whether the ceiling flats of tagged tiles scroll</summary>
    public bool Ceiling { get; init; } = true;

    /// <summary>Whether it's scrolling as the level starts; false waits for a switch</summary>
    public bool Active { get; init; } = true;
}

/// <summary>
/// How a level is shaded: everything is dimmed to its light, then fades toward the fade color
/// with distance. Each value left out comes from the default map's shading, else the default
/// here. A level with neither map nor default map shading isn't shaded. The sky is never shaded,
/// and a frame with the bright modifier (or an actor with the bright flag) is drawn at full light.
/// </summary>
public record ShadingInfo
{
    /// <summary>#RRGGBB distance fades toward: black for night, grey for fog (default black)</summary>
    public string? FadeColor { get; init; }

    /// <summary>Tiles away, along the view, the fade starts (default 0)</summary>
    public double? FadeStart { get; init; }

    /// <summary>Tiles away the fade reaches max-fade (default 16)</summary>
    public double? FadeEnd { get; init; }

    /// <summary>How far toward the fade color, in percent, the view fades at fade-end and beyond (default 100)</summary>
    public int? MaxFade { get; init; }

    /// <summary>Light everywhere, 0 (black) to 255 (full, the default)</summary>
    public int? Light { get; init; }

    /// <summary>
    /// How the fade grows past fade-start: linear (the default), reaching max-fade at fade-end;
    /// or inverse, as Blake Stone's, max-fade × (1 − fade-start / distance), nearing max-fade
    /// far away (fade-end isn't used)
    /// </summary>
    public string? FadeCurve { get; init; }
}

/// <summary>
/// A map's `loadout:` (Gameplay/MapLoadouts.cs), applied in this order: the weapons taken, the
/// items given, then the health set and capped
/// </summary>
public record MapLoadout
{
    /// <summary>
    /// Every weapon taken, with the ammo the weapons fire (but not what's loaded in a weapon's
    /// magazine, which waits for the weapon to be picked up again, nor an Ammo item no weapon
    /// fires, as Midnight Assault's medkits: the original's RemoveAllWeapons)
    /// </summary>
    public bool TakeWeapons { get; init; }

    /// <summary>
    /// Items taken, every one held (End of Destiny's secret levels take the medkits: `take: [Medkit]`),
    /// after the weapons and before what's given
    /// </summary>
    public List<string> Take { get; init; } = new();

    /// <summary>Items given (class: amount), weapons included</summary>
    public Dictionary<string, int> Give { get; init; } = new();

    /// <summary>The player's health set to this (P.O.W.'s 1); null leaves it</summary>
    public int? Health { get; init; }

    /// <summary>The player's health brought down to this if it's more (Hidden Tunnels' 50); null for no cap</summary>
    public int? HealthCap { get; init; }
}

public record MapInfo
{
    /// <summary>
    /// Name shown for the level (e.g. on saves), or a $language key; when unset it's
    /// "Episode X, Floor Y" (just "Floor Y" in a single-episode game)
    /// </summary>
    public string? Name { get; init; }

    /// <summary>"select-name": the level's row on an episode's level select menu; its name when unset</summary>
    public string? SelectName { get; init; }

    /// <summary>
    /// "starts-locked": on an episode's level select menu, the level is greyed out and can't be
    /// picked until its name is unlocked (A_Unlock, Lua game.unlock or the unlock command)
    /// </summary>
    public bool StartsLocked { get; init; }

    /// <summary>"locked-name": the level's row while it's locked (text or $LANGUAGE key)</summary>
    public string? LockedName { get; init; }

    /// <summary>
    /// Who made the level (or a $language key), for crediting a map pack's authors: the
    /// level-end screen shows it where intermission.yaml has an author value. Optional.
    /// </summary>
    public string? Author { get; init; }

    /// <summary>
    /// A deathmatch arena: picked by name in the multiplayer lobby. It's in no episode, so it's
    /// only played alone by warping to it (the map command), to try it out
    /// </summary>
    public bool Deathmatch { get; init; }

    /// <summary>
    /// The multiplayer modes the map is an arena for, by id (deathmatch, team-deathmatch, ctf,
    /// heist, domination, king-of-the-hill, horde, prop-hunt). Left out, a `deathmatch: true`
    /// arena is one for every mode but heist, which needs treasure placed for it: the others find
    /// their flags, points and spawns on any map when it has none placed.
    /// </summary>
    public List<string> Modes { get; init; } = [];

    /// <summary>
    /// The map's own Horde waves, in place of the game's (game-info's top-level `horde`) while a
    /// Horde game is played on it: a map pack's arena can send its own enemies without changing
    /// Horde on every other map. Left out, the map has the game's.
    /// </summary>
    public HordeInfo? Horde { get; init; }

    /// <summary>Whether the map is an arena for a multiplayer mode (its id)</summary>
    public bool IsArenaFor(string mode) =>
        Modes.Count > 0
            ? Modes.Contains(mode, StringComparer.OrdinalIgnoreCase)
            : Deathmatch && mode is "deathmatch" or "team-deathmatch" or "ctf" or "domination" or "king-of-the-hill" or "horde" or "prop-hunt";

    //public string Current { get; set; }

    /// <summary>
    /// The level the exit leads to. Left out, leaving this level wins its cluster (a boss floor),
    /// as the victory tile does, unless it ends the game (end-message, ends-game).
    /// </summary>
    public string Next { get; init; } = null!;

    /// <summary>The level the secret exit leads to; left out, the secret exit goes to next</summary>
    public string? SecretNext { get; init; } = null;

    /// <summary>
    /// The entrance the next level (or the secret one) is entered by: its mapdefs player start
    /// with that entrance, and its entrance-briefings' briefing (Midnight Assault's Laboratories
    /// leading into Base by its other way in). On a hub level kept as it was left, the player
    /// comes out at that start (back from one of the hub's levels, by its way in). Null: the
    /// level's own start (on a kept hub level, where the player left it).
    /// </summary>
    public string? NextEntrance { get; init; } = null;

    /// <summary>The entrance secret-next is entered by, as next-entrance is for next</summary>
    public string? SecretNextEntrance { get; init; } = null;

    /// <summary>The briefing shown in place of <see cref="Briefing"/> when the level is entered by an entrance, by its name</summary>
    public Dictionary<string, string> EntranceBriefings { get; init; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Text (or a $language key) that makes leaving this level end the game, as the Spear of
    /// Destiny demo's last floor does: the intermission, then this message, then the high scores.
    /// The game isn't won, so there's no victory.
    /// </summary>
    public string? EndMessage { get; init; } = null;

    /// <summary>
    /// Leaving this level ends the game, though it isn't won: its intermission and debriefing,
    /// then the high scores, with no victory (Midnight Assault's Dog Tag, Challenge and
    /// Completionist missions, each a game of its own). An end-message does too.
    /// </summary>
    public bool EndsGame { get; init; }

    /// <summary>
    /// An article (a text, in Wolf3D's help text format: ^P pages, ^C colors, ^G pictures) shown
    /// before the level, as Midnight Assault's mission briefings were: when it's entered afresh,
    /// not when it's loaded, returned to or restarted after dying, nor in a demo or a game with
    /// others
    /// </summary>
    public string? Briefing { get; init; } = null;

    /// <summary>An article shown once the level's won: after its level-end screen, or before the victory tally of a cluster it ends</summary>
    public string? Debriefing { get; init; } = null;

    /// <summary>
    /// The pictures the level-end screen's BJ (intermission.yaml bj) breathes through for this
    /// level, in place of his own, at his place and pace: Midnight Assault's three photos of each
    /// level (LevelPhotoAnimate)
    /// </summary>
    public List<string> IntermissionPics { get; init; } = [];

    /// <summary>
    /// "bonus-screen": the level's end screen is intermission.yaml's bonus-screen (a flat bonus,
    /// no tally) in place of the tally, when the pack has one: Wolf3D's secret floors, Spear's
    /// boss floors and secret areas
    /// </summary>
    public bool BonusScreen { get; init; }

    /// <summary>
    /// "bonus-screen-labels": the bonus screen's text on this level, in place of its own labels
    /// (Spear's "trans grosse defeated!", "secret tunnel area completed!")
    /// </summary>
    public List<IntermissionLabel> BonusScreenLabels { get; init; } = [];

    /// <summary>
    /// The level's floor number: the status bar and level-end screen show it, a level with no
    /// name is called "Episode X, Floor Y" (or "Floor Y") by it, and elevators find a cluster's
    /// floors by it. 0 or less: a level with no name is called by its map name.
    /// </summary>
    public int FloorNumber { get; init; }

    /// <summary>
    /// The status bar's level text in place of its prefix and number (Blake Stone's "SECRET 1"
    /// on a secret floor); the floor number when unset
    /// </summary>
    public string? LevelLabel { get; init; }

    /// <summary>
    /// What a message's {floor-text} says on this level, in place of default-map's (a $language
    /// key or the text, with {floor} its floor number): Blake Stone's "ON SECRET FLOOR 1"
    /// </summary>
    public string? FloorText { get; init; }

    /// <summary>The par time in seconds, shown on the level-end screen; finishing sooner earns a time bonus</summary>
    public int ParTime { get; init; } = 0;

    /// <summary>The music the level plays</summary>
    public string Music { get; init; } = null!;

    /// <summary>
    /// The cluster (a clusters key) the level is in: its levels' tallies are added up and its
    /// ending shown when it's won, and it's the episode number in the level's name when it has none
    /// </summary>
    public short Cluster { get; init; }

    /// <summary>#RRGGBB below the horizon, where no floor flat or floor sky is drawn; left out, default-map's</summary>
    public string? FloorColor { get; init; } = null;

    /// <summary>#RRGGBB above the horizon, where no ceiling flat or sky is drawn; left out, default-map's</summary>
    public string? CeilingColor { get; init; } = null;

    /// <summary>
    /// The second pair of colors, swapped with the first by A_Warp's "swapcolors" (End of
    /// Destiny's teleporters, levelinfo floor2/ceiling2): each warp swaps them back and forth.
    /// Left out, the swap keeps the first one.
    /// </summary>
    public string? AltFloorColor { get; init; } = null;

    /// <summary>The second ceiling color, swapped in with alt-floor-color by A_Warp's "swapcolors"</summary>
    public string? AltCeilingColor { get; init; } = null;

    /// <summary>
    /// How many 64 unit stories tall the walls are; null uses the default map's
    /// </summary>
    public int? WallHeight { get; init; } = null;

    /// <summary>The player's story (1-8); null uses the default map's</summary>
    public int? Story { get; init; } = null;

    /// <summary>Which of a pushwall's stories move (all, above or story); null uses the default map's</summary>
    public string? PushwallStories { get; init; } = null;

    /// <summary>
    /// Graphic (or wall texture) drawn in place of the ceiling color; null uses the default map's
    /// </summary>
    public string? Sky { get; init; } = null;

    /// <summary>A star sky above the horizon in place of a sky picture (and behind clouds); null for none</summary>
    public StarSkyInfo? StarSky { get; init; } = null;

    /// <summary>Clouds drifting over the sky (or the ceiling color); null for none</summary>
    public CloudSkyInfo? CloudSky { get; init; } = null;

    /// <summary>
    /// Graphic (or wall texture) drawn below the horizon in place of the floor color, showing
    /// where no floor flat is drawn: the land below a bridge, water under the shore (Midnight
    /// Assault's floor parallax). It runs down from the horizon, turning with the view as the sky
    /// does; with floor-sky-mirror it's drawn upside down from the horizon, a reflection. Null
    /// uses the default map's ("none" for none).
    /// </summary>
    public string? FloorSky { get; init; } = null;

    /// <summary>The floor sky drawn upside down from the horizon (a sky reflected in water)</summary>
    public bool FloorSkyMirror { get; init; }

    /// <summary>
    /// Texture for floor tiles the flat plane doesn't give one; null uses the default map's
    /// </summary>
    public string? DefaultFloor { get; init; } = null;

    /// <summary>
    /// Texture for ceiling tiles the flat plane doesn't give one; null uses the default map's
    /// </summary>
    public string? DefaultCeiling { get; init; } = null;

    /// <summary>
    /// Rain or snow (a weather-types name); null uses the default map's, none for clear weather
    /// </summary>
    public string? Weather { get; init; } = null;

    /// <summary>
    /// The view rumbles through the level, as Midnight Assault's train chase did: a quake of up to
    /// this power (0-200; the original's was 10) every 20 to 140 tics. 0 (the default) for none.
    /// </summary>
    public int Shake { get; init; }

    /// <summary>
    /// The level has to be got through unseen (Midnight Assault's Stealth Challenge): the first
    /// enemy to notice the player ends it, as a death, with game-info stealth's caught message
    /// </summary>
    public bool StealthOnly { get; init; }

    /// <summary>
    /// Seconds the level gives the player (Midnight Assault's Timed Challenge: 600), counted on
    /// the level's own clock, so it starts again with the level (after a death too) and a saved
    /// game keeps what's left. When it's up the player dies. statusbar.yaml's level-timer shows
    /// what's left. 0 (the default) for no limit.
    /// </summary>
    public int TimeLimit { get; init; }

    /// <summary>
    /// With a time-limit: the time running out, or the player dying before it does, completes the
    /// level instead (End of Destiny's timed levels): they go on to the next with their health
    /// back to full and no life lost
    /// </summary>
    public bool TimeLimitCompletes { get; init; }

    /// <summary>
    /// The status bar's radar shows on this map, where statusbar.yaml's radar is maps-only
    /// (Midnight Assault's Stealth Challenge, whose map of what's been seen stays on screen)
    /// </summary>
    public bool Radar { get; init; }

    /// <summary>
    /// What the player has as the level starts afresh (a new game, the level before, a death),
    /// not a saved game loaded: Midnight Assault's SetupMapSpecialFeatures. Null: what they had.
    /// </summary>
    public MapLoadout? Loadout { get; init; }

    /// <summary>
    /// Distance shading; each value left out uses the default map's
    /// </summary>
    public ShadingInfo? Shading { get; init; } = null;

    /// <summary>
    /// Light zones by zone id; each value left out uses the default map's zone of that id
    /// </summary>
    public Dictionary<int, ZoneInfo>? Zones { get; init; } = null;

    /// <summary>
    /// The reverb the level starts with, until the player steps into a zone with one of its own
    /// (a preset's name, or none for dry); the default map's when left out
    /// </summary>
    public string? Reverb { get; init; }

    /// <summary>Tics a change of reverb crossfades over; the default map's when left out (35)</summary>
    public int? ReverbFade { get; init; }

    /// <summary>Scrolling walls and flats by tag (the tag plane's value)</summary>
    public Dictionary<int, ScrollerInfo>? Scrollers { get; init; } = null;
}
