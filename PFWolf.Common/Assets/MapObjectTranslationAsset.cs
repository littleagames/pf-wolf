namespace PFWolf.Assets;

public record MapObjectTranslationAsset : Asset
{
    /// <summary>
    /// Things by object-plane (plane 1) value: the enemies, items and decorations placed on the
    /// tiles that have it. Several values in a row can be given as a range: `108-111: { class:
    /// Guard, angles: [0, 90, 180, 270] }` is 108 to 111, each a Guard, a list giving each value
    /// its own in turn (so it lists one for each) and anything else the same for all. A value
    /// also given on its own is the range's with that laid over it, and a mod's file changes the
    /// values one by one, whichever way either file gives them.
    /// </summary>
    public Dictionary<int, MapActorTranslation> Things { get; internal set; } = new();

    /// <summary>
    /// Walls by plane 0 value (1 to 255): every tile with one listed is a solid wall, with these
    /// textures. A plane 0 value that isn't a wall or a door is open floor (floors). A wall with
    /// nothing but its textures can be written short: `'1': [GSTONEA1, GSTONEA2]` for north and
    /// south, then east and west; `'3': GSTONEA1` for all four; or four going round from north,
    /// `[north, east, south, west]`. A mod's file changing a face or adding a switch is laid over
    /// it as over the four written out.
    /// </summary>
    public Dictionary<int, MapTextureTranslation> Walls { get; internal set; } = new();

    /// <summary>
    /// Doors by plane 0 value (every tile with one of these values is a door): the two faces
    /// across the doorway are the door (east and west for a vertical one, north and south
    /// otherwise), the other two the jambs on the walls beside it. A jamb texture from a pk3 with
    /// clear pixels is drawn over the wall's own face, which shows through them.
    /// </summary>
    public Dictionary<int, MapTextureTranslation> Doors { get; internal set; } = new();

    /// <summary>
    /// The object-plane values the player starts the level on, facing their angles. A range of
    /// values is given as things' are: `19-22: { angles: [90, 0, 270, 180] }`.
    /// </summary>
    public Dictionary<int, MapPlayerStartTranslation> PlayerStarts { get; internal set; } = new();

    /// <summary>Object-plane values the player sets off, by using or walking onto their tile (a pushwall, an exit)</summary>
    public Dictionary<int, MapTriggerTranslation> Triggers { get; internal set; } = new();

    /// <summary>Object-plane values that turn the wall tile under them into a 45 degree wall</summary>
    public Dictionary<int, MapDiagonalTranslation> Diagonals { get; internal set; } = new();

    /// <summary>Wall patches by id (1 to 255): the high byte of a wall tile's plane 0 value (MapConstants.PatchShift)</summary>
    public Dictionary<int, MapPatchTranslation> Patches { get; internal set; } = new();

    /// <summary>The floor and ceiling textures for the flat plane (plane 2), and the floors that hurt</summary>
    public MapFlatsTranslation Flats { get; internal set; } = new();

    /// <summary>What the plane 0 values that are open floor mean: the area codes, ambush and secret exit</summary>
    public MapFloorsTranslation Floors { get; internal set; } = new();

    /// <summary>
    /// Object-plane values that carry information about the map rather than a thing, keyed by
    /// the value's high byte (Blake Stone's 0xFE00 and 0xFB00): what each holds. See
    /// <see cref="MapInfoCodes"/>.
    /// </summary>
    public Dictionary<int, string> MapInfo { get; internal set; } = new();

    /// <summary>
    /// Object-plane values that lock the door they sit on, with the inventory item that opens it
    /// (Blake Stone puts an access card's number on a door tile). In place of the door's own lock.
    /// </summary>
    public Dictionary<int, string> DoorLocks { get; internal set; } = new();

    /// <summary>
    /// Object-plane values (things) that pass a map-info tag-link's tag on to each other: a link
    /// to one of them tags the whole group touching it (Blake Stone's barriers)
    /// </summary>
    public List<int> LinkedThings { get; internal set; } = [];

    /// <summary>How UWMF levels' names and numbers are read for this game (mapdefs uwmf.yaml)</summary>
    public MapUwmfTranslation Uwmf { get; internal set; } = new();

    /// <summary>
    /// These mapdefs with a level's own definitions laid over them (each entry replacing the one of
    /// its code), and its area count where it gives one
    /// </summary>
    public MapObjectTranslationAsset With(MapObjectTranslationAsset? local)
    {
        if (local == null)
            return this;

        static Dictionary<int, T> Merged<T>(Dictionary<int, T> under, Dictionary<int, T> over)
        {
            var merged = new Dictionary<int, T>(under);
            foreach (var (key, value) in over)
                merged[key] = value;
            return merged;
        }

        return this with
        {
            Things = Merged(Things, local.Things),
            Walls = Merged(Walls, local.Walls),
            Doors = Merged(Doors, local.Doors),
            PlayerStarts = Merged(PlayerStarts, local.PlayerStarts),
            Triggers = Merged(Triggers, local.Triggers),
            Diagonals = Merged(Diagonals, local.Diagonals),
            Patches = Merged(Patches, local.Patches),
            Flats = Flats with
            {
                Floor = Merged(Flats.Floor, local.Flats.Floor), Ceiling = Merged(Flats.Ceiling, local.Flats.Ceiling),
                Skies = Merged(Flats.Skies, local.Flats.Skies), FloorSkies = Merged(Flats.FloorSkies, local.Flats.FloorSkies),
                Sides = Merged(Flats.Sides, local.Flats.Sides),
                Ground = Merged(Flats.Ground, local.Flats.Ground),
            },
            Floors = local.Floors.AreaCount is { } count ? Floors with { AreaCount = count } : Floors,
        };
    }
}

/// <summary>
/// How a game reads UWMF levels (ECWolf's text format): the ECWolf class names its things use
/// that this game's actordefs call something else, and the classes Door_Open's lock numbers
/// stand for. A name not listed is the class's own.
/// </summary>
public record MapUwmfTranslation
{
    /// <summary>ECWolf class name to this game's (WolfensteinSS: SS)</summary>
    public Dictionary<string, string> Classes { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Door_Open's lock argument (arg3) to the inventory class that opens the door (1: GoldKey)</summary>
    public Dictionary<int, string> Locks { get; set; } = new();

    /// <summary>The game's class for a UWMF thing type</summary>
    public string ClassFor(string type) =>
        Classes.TryGetValue(type, out var name) ? name
        : Classes.FirstOrDefault(c => c.Key.Equals(type, StringComparison.OrdinalIgnoreCase)).Value ?? type;
}

/// <summary>
/// What a mapdefs map-info code holds. The code's own low byte is unused; the map's value is in
/// the object-plane tile after it (the next one east), which isn't a thing either.
/// </summary>
public static class MapInfoCodes
{
    /// <summary>
    /// The next tile's high byte is the ceiling's palette index and its low byte the floor's: the
    /// first one gives the level its colors, and the player stepping onto one on open floor (its
    /// own low byte 0) changes them to its
    /// </summary>
    public const string CeilingFloorColors = "ceiling-floor-colors";

    /// <summary>
    /// The next tile's high byte is the ceiling's index in the mapdefs flats table and its low byte
    /// the floor's: every tile the flat plane leaves at 0 gets them
    /// </summary>
    public const string CeilingFloorFlats = "ceiling-floor-flats";

    /// <summary>Just not a thing: the tile is skipped (and the one after it isn't)</summary>
    public const string None = "none";

    /// <summary>Not a thing, and nor is the tile after it, which holds a value for something else to read</summary>
    public const string Value = "value";

    /// <summary>
    /// The tile after it holds a tile's x (high byte) and y (low byte): the code's own tile (a
    /// switch) and that one share a new tag (plane 4), as do the mapdefs linked-things chained
    /// to it, so the switch's actions act on them. The code's low byte is the floor (game-info
    /// floor-number) the link is on; 255 is this one, and a link to another floor is left alone.
    /// </summary>
    public const string TagLink = "tag-link";

    /// <summary>
    /// "hint:Text": a hint (or saying) the map places: message (low byte, from 1) of the VGAGRAPH
    /// text Text, about the room whose floor it's on, for the actors that talk (BlakeMonster.TalkTo)
    /// </summary>
    public const string HintPrefix = "hint:";

    /// <summary>The text a hint code's messages come from, or null when the kind isn't a hint</summary>
    public static string? HintText(string kind) =>
        kind.StartsWith(HintPrefix, StringComparison.OrdinalIgnoreCase) && kind.Length > HintPrefix.Length
            ? kind[HintPrefix.Length..].Trim()
            : null;

    /// <summary>Whether the code's value is in the tile after it</summary>
    public static bool HasValue(string kind) =>
        kind.Equals(CeilingFloorColors, StringComparison.OrdinalIgnoreCase)
        || kind.Equals(CeilingFloorFlats, StringComparison.OrdinalIgnoreCase)
        || kind.Equals(Value, StringComparison.OrdinalIgnoreCase)
        || kind.Equals(TagLink, StringComparison.OrdinalIgnoreCase);
}

/// <summary>
/// The floor codes on plane 0: the values that mark open floor rather than a wall or door.
/// Each area code is a room, for sound and sight (areas connect through open doors); the
/// ambush code makes the enemy standing on it wait deaf until it sees the player, then takes
/// on a neighbouring area's code; standing on the secret exit code while flipping the
/// elevator switch goes to the secret level. Every value is optional, so a file that only
/// sets one merges over the rest.
/// </summary>
public record MapFloorsTranslation
{
    /// <summary>The first area code; area n is AreaStart + n.</summary>
    public int? AreaStart { get; set; }

    /// <summary>How many area codes there are (at most 255).</summary>
    public int? AreaCount { get; set; }

    /// <summary>The ambush code, or -1 for none.</summary>
    public int? Ambush { get; set; }

    /// <summary>The secret exit floor code, or -1 for none.</summary>
    public int? SecretExit { get; set; }

    /// <summary>
    /// The first hidden area code, or -1 for none: HiddenAreaStart + n is area n too, but kept
    /// off the automap (Blake Stone). The map loads with them turned into the plain area codes.
    /// </summary>
    public int? HiddenAreaStart { get; set; }

    /// <summary>
    /// Areas (counted from 0, as area-start is area 0) enemies never walk onto, and can't walk
    /// off once they're on one: Blake Stone's elevators, area 0 (bstone's ElevatorFloor)
    /// </summary>
    public List<int>? MonsterKeepOut { get; set; }

    /// <summary>
    /// Areas (counted from 0) whose tiles take the area of the first neighbouring tile that has
    /// another (straight neighbours first, then diagonals), or area 0 with none: Blake Stone's
    /// elevator floor, area 0 (bstone's GetAreaNumber, whose ValidAreaTile skips AREATILE). A door
    /// beside one joins the area past it, and a thing standing on one counts as in that area.
    /// </summary>
    public List<int>? AreasFromNeighbours { get; set; }

    /// <summary>
    /// Floor codes that set off a trigger action (MapTriggerRegistry, e.g. A_VictoryRun) when
    /// the player steps onto them: Blake Stone's way out
    /// </summary>
    public Dictionary<int, string>? Triggers { get; set; }

    /// <summary>
    /// Floor codes that do something to the enemy standing on them (Planet Strike's): it carries
    /// an item to drop, is cloaked, waits in ambush, or works a smart switch when it dies. The
    /// floor takes on a neighbouring area's code, as under an ambush.
    /// </summary>
    public Dictionary<int, MapActorCodeTranslation>? ActorCodes { get; set; }
}

/// <summary>What a floors actor-code does to the enemy standing on it. See <see cref="MapFloorsTranslation.ActorCodes"/>.</summary>
public record MapActorCodeTranslation
{
    /// <summary>An inventory item class it drops when it dies (a key, a weapon, the detonator). Empty: none.</summary>
    public string Drop { get; set; } = "";

    /// <summary>Drawn shimmering, hard to see (bstone's FL2_CLOAKED)</summary>
    public bool Cloak { get; set; }

    /// <summary>Waits deaf until it sees the player, as on the ambush code</summary>
    public bool Ambush { get; set; }

    /// <summary>
    /// "east": the object-plane value on the tile east of it is a tile's x (high byte) and y
    /// (low byte), which its death works as a smart switch would (A_SmartSwitch("off")).
    /// Empty: none.
    /// </summary>
    public string Link { get; set; } = "";
}

/// <summary>
/// ECWolf's flats table: the texture for each index on the flat plane (plane 2). The low byte of
/// a tile's value is its floor's index and the high byte its ceiling's, 0 to 255 each. An index
/// with no entry here uses the map's default-floor or default-ceiling.
/// </summary>
public record MapFlatsTranslation
{
    /// <summary>The floor textures by index (a flat-plane value's low byte)</summary>
    public Dictionary<int, string> Floor { get; set; } = new();

    /// <summary>The ceiling textures by index (a flat-plane value's high byte)</summary>
    public Dictionary<int, string> Ceiling { get; set; } = new();

    /// <summary>
    /// Ceiling indices that open onto a sky of their own (a picture or wall texture), by index: a
    /// tile with one shows that sky through its ceiling, parallax as the level's sky is, in front
    /// of the level's sky and color. A <see cref="Ceiling"/> texture on the same index is drawn
    /// over it (its see-through pixels show this sky); otherwise the tile has no ceiling texture,
    /// not even the map's default-ceiling.
    /// </summary>
    public Dictionary<int, string> Skies { get; set; } = new();

    /// <summary>
    /// Floor indices that open onto a floor sky of their own, as <see cref="Skies"/> does for
    /// ceilings: the floor sky shows below the horizon there (a chasm, water), drawn the way the
    /// level's floor-sky-mirror says.
    /// </summary>
    public Dictionary<int, string> FloorSkies { get; set; } = new();

    /// <summary>
    /// The texture on the sides of a floor tile's block (plane 3), by the tile's floor index: a
    /// floor tile has no wall texture of its own. With none, its sides take the wall at the end
    /// of its run of blocks, as arches always have.
    /// </summary>
    public Dictionary<int, string> Sides { get; set; } = new();

    /// <summary>
    /// What the ground under a floor tile's raised block shows, by the tile's floor index, where
    /// the ground is below the player's floor (a bridge deck over a valley): a texture, or "sky"
    /// for the floor sky (the tile's own, else the level's). With none, the tile's floor texture,
    /// as the block's top has. On the player's own story the ground is their floor: untouched.
    /// </summary>
    public Dictionary<int, string> Ground { get; set; } = new();

    /// <summary>
    /// Floors that hurt whoever stands on them (Midnight Assault's electrified water), by the
    /// texture's name as the floor shows it (after any A_ChangeTexture; an animation by its own
    /// name): a switch that changes the texture turns them on or off.
    /// </summary>
    public Dictionary<string, MapFloorDamage> Damage { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>The damage a floor texture does, if any</summary>
    public MapFloorDamage? DamageFor(string? texture) =>
        texture == null || Damage.Count == 0 ? null
        : Damage.TryGetValue(texture, out var damage) ? damage
        : Damage.FirstOrDefault(d => d.Key.Equals(texture, StringComparison.OrdinalIgnoreCase)).Value;
}

/// <summary>A damaging floor (flats damage): <see cref="Amount"/> every <see cref="Tics"/> tics to each player and enemy on it</summary>
public record MapFloorDamage
{
    /// <summary>The health taken each time it hurts</summary>
    public int Amount { get; init; }

    /// <summary>How often it hurts, in tics (the original's DAMAGE_INTERVAL, 20)</summary>
    public int Tics { get; init; } = 20;

    /// <summary>Whether enemies standing on it are hurt too (the original's CheckObjDamagingFloors)</summary>
    public bool Enemies { get; init; } = true;
}

/// <summary>
/// An object-plane marker that turns the wall tile under it into a 45 degree wall. The wall
/// keeps its plane 0 texture id; this only gives it a shape (and optionally its diagonal face's
/// texture). A marker on anything but a wall tile is ignored.
/// </summary>
public record MapDiagonalTranslation
{
    /// <summary>
    /// The solid corner (SolidNW, SolidNE, SolidSW or SolidSE): its two tile edges stay square
    /// faces, and the diagonal between the other two corners is the angled face
    /// </summary>
    public Enums.WallShape Shape { get; set; }

    /// <summary>The diagonal face's texture. Empty means the wall's own North texture.</summary>
    public string Texture { get; set; } = "";
}

/// <summary>
/// A wall patch, by id (1 to 255): a picture with see-through pixels (palette index 0xFF, or a
/// PNG's transparent ones) drawn over a wall's face, such as a sign, a switch or a crack, so one
/// wall can carry any decoration. A wall tile gets one by the high byte of its plane 0 value
/// (wall id + patch id × 256); it moves with the wall when it's pushed. Patches on doors and open
/// floor are ignored. The `patch` console command shows or sets one.
/// </summary>
public record MapPatchTranslation
{
    /// <summary>
    /// The picture: a texture as wide as a wall's and any height (a textures/ PNG or a VSWAP
    /// texture), or an animdefs animation. It's lit and shaded as the wall's own texture is, but
    /// not mirrored on a flipped face. A story is as many rows as the picture is wide (64 for a
    /// 64-wide one, 128 for a sharper 128-wide one), from its floor up, so a 64x128 picture covers
    /// two; one shorter than a story sits at the bottom of its story. Not drawn on a door's jambs.
    /// </summary>
    public string Texture { get; init; } = "";

    /// <summary>
    /// The picture on east and west faces, where that's another (as Wolf3D's walls have a darker
    /// east/west side; Midnight Assault's truck hood); empty: <see cref="Texture"/> on every face
    /// </summary>
    public string TextureEw { get; init; } = "";

    /// <summary>The picture on a face ("north", "south", "east" or "west")</summary>
    public string TextureFor(string face) =>
        TextureEw.Length > 0 && (face.Equals("east", StringComparison.OrdinalIgnoreCase) || face.Equals("west", StringComparison.OrdinalIgnoreCase))
            ? TextureEw
            : Texture;

    /// <summary>The wall faces it's on (north, south, east, west: the way the face looks out). Empty means all four.</summary>
    public List<string> Sides { get; init; } = [];

    /// <summary>
    /// The story of a tall wall it's on, 1 (the bottom one, the default) and up; 0 repeats it on
    /// every story, as the wall's own texture does
    /// </summary>
    public int Story { get; init; } = 1;

    /// <summary>
    /// Makes the patch a switch the player can use from a face it's on, before the wall's own
    /// switch, written as a wall's switch is. With neither to nor remove it stays as it is. It
    /// only changes when one of its actions went off (or it has none): A_GiveInventory to a
    /// player with no use for the item doesn't count, so a first aid kit stays on the wall until
    /// it's needed. Other patches with the same tag that are either way of the switch change
    /// with it.
    /// </summary>
    public MapSwitchTranslation? Switch { get; init; }

    /// <summary>
    /// The use hint shown while the player faces it (statusbar.yaml use-hint's hints, by name:
    /// Midnight Assault's switch and take icons); a switch's only from a side it can be used from
    /// </summary>
    public string Hint { get; init; } = "";

    /// <summary>Whether it's on the face ("north", "south", "east" or "west")</summary>
    public bool IsOn(string face) => Sides.Count == 0 || Sides.Contains(face, StringComparer.OrdinalIgnoreCase);
}

/// <summary>An object-plane tile the player starts the level on, facing <see cref="Angles"/>.</summary>
public record MapPlayerStartTranslation
{
    /// <summary>0=east, 90=north, 180=west, 270=south, as for <see cref="MapActorTranslation.Angles"/>.</summary>
    public int Angles { get; set; }

    /// <summary>A deathmatch start: where players come into a deathmatch, not the level's own start</summary>
    public bool Deathmatch { get; set; }

    /// <summary>
    /// A team start ("red" or "blue"): where that team's players come into a team game (and back
    /// after dying), a free one at random. Other games don't use it.
    /// </summary>
    public string Team { get; set; } = "";

    /// <summary>
    /// An entrance's start: used only when the level is entered by that entrance (the level
    /// before's game-info next-entrance, Midnight Assault's Base from Laboratories, or
    /// A_ChangeMap's entrance), and then in place of the level's own start, even on a hub level
    /// kept as it was left. Empty: the level's own start.
    /// </summary>
    public string Entrance { get; set; } = "";
}

/// <summary>
/// An object-plane tile the player sets off (e.g. a pushwall, the end-of-castle exit), running
/// <see cref="Action"/> through Entities.MapTriggerRegistry. One-shot: once the action goes off,
/// the tile is cleared, unless it's <see cref="Repeat"/>.
/// </summary>
public record MapTriggerTranslation
{
    /// <summary>The action call to run, e.g. `A_PushWall`.</summary>
    public string Action { get; set; } = "";

    /// <summary>
    /// How the player sets it off: "use" (pressing use while facing its tile, the default) or
    /// "walk" (stepping onto its tile).
    /// </summary>
    public string Activation { get; set; } = "use";

    public bool IsWalkOver => Activation.Equals("walk", StringComparison.OrdinalIgnoreCase);

    /// <summary>Counts toward the level's secret ratio (the total on load, found when the action goes off).</summary>
    public bool Secret { get; set; }

    /// <summary>
    /// Goes off every time it's set off (a teleport, a ladder) instead of once: its tile isn't
    /// cleared. (A use trigger goes off once a press of use.)
    /// </summary>
    public bool Repeat { get; set; }

    /// <summary>
    /// An actordefs class put on its tile as the level loads, as a thing would be: what shows
    /// there (a ladder, a teleport's marker), solid or not by its own flags.
    /// </summary>
    public string Class { get; set; } = "";

    /// <summary>A use trigger's use hint, shown while the player faces its tile (statusbar.yaml use-hint's hints, by name)</summary>
    public string Hint { get; set; } = "";

    /// <summary>
    /// "facing-message": a use trigger's message, kept up while the player faces its tile (a $NAME
    /// language key or the text: Midnight Assault's "Press Use to Exit Level"). For an exit
    /// (A_Exit, A_SecretExit) the objectives keep shut, their refused message shows instead.
    /// </summary>
    public string FacingMessage { get; set; } = "";

    /// <summary>"facing-style": the hud-messages.yaml style the facing message shows in; the locked-door one when unset</summary>
    public string FacingStyle { get; set; } = "";
}

public record MapActorTranslation
{
    /// <summary>The actordefs class placed</summary>
    public string Class { get; set; } = "";

    /// <summary>The way it faces: 0 east, 90 north, 180 west, 270 south</summary>
    public int Angles { get; set; }

    /// <summary>0: it starts in its Spawn state, standing; 1: in its Path state, patrolling (when its class has one)</summary>
    public int Patrol { get; set; }

    /// <summary>
    /// The easiest skill it's placed on, by the skill's place in game-info skills (0 the first:
    /// Wolf3D's 0 baby, 1 easy, 2 medium, 3 hard). On easier skills, else is placed instead.
    /// </summary>
    public int MinSkill { get; set; }

    /// <summary>
    /// What's placed instead below <see cref="MinSkill"/> (Blake Stone's canister aliens are
    /// plain canisters on easier skills); nothing when empty
    /// </summary>
    public string Else { get; set; } = "";

    /// <summary>
    /// Placed on a wall tile too (`in-wall: true`), not only on open floor: something that
    /// works from inside a wall, such as a trap shooting out of the face it looks out of (its
    /// <see cref="Angles"/>). Other things on walls are left out, since an object-plane value
    /// there is often something else (Blake Stone's door locks, switch and teleporter data).
    /// </summary>
    public bool InWall { get; set; }

    /// <summary>
    /// The side it's on (a factions.yaml faction), in place of its class's: a guard placed as
    /// one of the player's allies. Empty: its class's.
    /// </summary>
    public string Faction { get; set; } = "";

    /// <summary>
    /// The sprite color translation (translations.yaml) it's drawn with, in place of its class's
    /// or its faction's. Empty: theirs.
    /// </summary>
    public string Translation { get; set; } = "";
}

public record MapTextureTranslation
{
    /// <summary>
    /// The texture on the north face, seen from the tile north of it. On a wall, a face left out
    /// shows the opposite one (south falls back on north, west on east, and the other way round).
    /// </summary>
    public string North { get; init; } = "";

    /// <summary>The texture on the south face, seen from the tile south of it</summary>
    public string South { get; init; } = "";

    /// <summary>The texture on the east face, seen from the tile east of it (Wolf3D's darker side)</summary>
    public string East { get; init; } = "";

    /// <summary>The texture on the west face, seen from the tile west of it</summary>
    public string West { get; init; } = "";

    /// <summary>
    /// The texture on one face: "north", "south", "east" or "west", the way the face looks out
    /// (a wall's north face is seen from the tile north of it). Empty if it doesn't give one.
    /// </summary>
    public string Side(string face) => face switch
    {
        "north" => North,
        "south" => South,
        "east" => East,
        _ => West,
    };

    /// <summary>The face opposite <paramref name="face"/> ("north" for "south" and so on)</summary>
    public static string OppositeFace(string face) => face switch { "north" => "south", "south" => "north", "east" => "west", _ => "east" };

    /// <summary>
    /// A wall's texture on one face (<see cref="Side"/>): a face it doesn't give falls back to the
    /// one opposite, so a wall that only gives North and East shows them on all four faces.
    /// </summary>
    public string WallFace(string face)
    {
        var texture = Side(face);
        return texture.Length > 0 ? texture : Side(OppositeFace(face));
    }

    /// <summary>
    /// Walls only: the faces (north, south, east, west: the way the face looks out) whose texture
    /// is drawn mirrored left to right, such as the two sides of a truck from one texture. A
    /// patch on a flipped face isn't mirrored. Empty: none.
    /// </summary>
    public List<string> Flip { get; init; } = [];

    /// <summary>
    /// Walls only: false leaves no bullet puff where a player's shot strikes it (a weapon's
    /// `weapon.puff`): Midnight Assault's jungle, forest and horizon. Left out, it takes them.
    /// </summary>
    public bool? Puffs { get; init; }

    /// <summary>Whether the face ("north", "south", "east" or "west") is drawn mirrored (<see cref="Flip"/>)</summary>
    public bool IsFlipped(string face)
    {
        // A plain loop: the renderer asks for every wall column it draws
        foreach (var flipped in Flip)
            if (flipped.Equals(face, StringComparison.OrdinalIgnoreCase))
                return true;
        return false;
    }

    /// <summary>
    /// Doors only: the inventory item class (e.g. "GoldKey") the player must carry to open
    /// this door. Empty means unlocked.
    /// </summary>
    public string Lock { get; init; } = "";

    /// <summary>
    /// Doors only: several inventory items that lock this door together, such as two or all four
    /// of a level's keys. The player needs <see cref="LocksNeeded"/> of them (all of them when
    /// that's 0), on top of <see cref="Lock"/> if it has one too. Short of one, its key's
    /// `key.lockedmessage` is shown, unless locks-needed is less than all of them: then it's
    /// "This door is locked.", so give such a door a lock-message.
    /// </summary>
    public List<string> Locks { get; init; } = [];

    /// <summary>
    /// Doors only: how many of <see cref="Locks"/> the player must carry to open the door (any of
    /// them). 0, or more than there are, needs all of them.
    /// </summary>
    public int LocksNeeded { get; init; }

    /// <summary>
    /// Doors only: what's shown when the player tries this door without its <see cref="Lock"/>
    /// item (a $NAME language key or the text itself). Empty uses the lock item's
    /// `key.lockedmessage`.
    /// </summary>
    public string LockMessage { get; init; } = "";

    /// <summary>
    /// Doors only: the hud-messages.yaml style <see cref="LockMessage"/> is shown in. Empty uses
    /// the lock item's `key.lockedmessagestyle`.
    /// </summary>
    public string LockMessageStyle { get; init; } = "";

    /// <summary>
    /// Doors only: the door's color on the automap (a theme color name or #RRGGBB), e.g. its
    /// key's color on a locked door. Empty uses the theme's AutomapDoor. A theme color named
    /// "Automap" + <see cref="Lock"/> (e.g. AutomapGoldKey) wins over it.
    /// </summary>
    public string AutomapColor { get; init; } = "";

    /// <summary>
    /// Doors only: the name of the color the door shows in on an overhead map whose colors list
    /// that name (the elevator panel's and the TAB popup's, elevator.yaml and game-info
    /// stats-popup `colors`), open, shut or locked; a map that doesn't list it shows the door as
    /// any other. Blake Stone's elevator doors are `elevator-door`, which Aliens of Gold's maps
    /// draw in a palette-cycling color (bstone's ShowOverhead, 0xFD). Empty: none.
    /// </summary>
    public string OverheadColor { get; init; } = "";

    /// <summary>
    /// Doors only: the sound when the player tries this door without its <see cref="Lock"/>
    /// item. Empty uses the lock item's `key.lockedsound`.
    /// </summary>
    public string LockedSound { get; init; } = "";

    /// <summary>Doors only: played from the door as it starts to open, when the player can hear it (in an area connected to theirs)</summary>
    public string OpenSound { get; init; } = "";

    /// <summary>Doors only: played from the door as it starts to close, when the player can hear it (in an area connected to theirs)</summary>
    public string CloseSound { get; init; } = "";

    /// <summary>
    /// Doors only: the faces drawn while the door is locked (any left out are its usual ones),
    /// such as Blake Stone's doors with their lock lights on
    /// </summary>
    public MapTextureTranslation? Locked { get; init; }

    /// <summary>
    /// Doors only: opening the door with its lock item uses the item up and unlocks the door for
    /// good (Blake Stone's access cards), instead of the item opening it every time
    /// </summary>
    public bool TakesKey { get; init; }

    /// <summary>
    /// Doors only: a one-way door, opened only from this side (north, south, east or west); from
    /// the other side it won't open. Empty: either side. A side's face is what's seen from it,
    /// so a one-way door's two faces can differ.
    /// </summary>
    public string OpensFrom { get; init; } = "";

    /// <summary>
    /// Doors only: the door parts in the middle, its two halves sliding out to either side
    /// (Blake Stone's doors), instead of sliding as one into the wall
    /// </summary>
    public bool Split { get; init; }

    /// <summary>
    /// Doors only: shots go through the door while it's shut, as they do through an open one:
    /// the player's and enemies' hitscan (projectiles still stop at it). Only for a see-through
    /// door, one whose face textures have clear pixels: everyone sees through that one anyway,
    /// but without shoot-through nobody can shoot through it.
    /// </summary>
    public bool ShootThrough { get; init; }

    /// <summary>
    /// Doors only: "object-plane": the door's object-plane value (when it isn't a door-locks
    /// card) is the next door's tile, x in the high byte and y in the low one (Blake Stone's
    /// linked doors). Opening or closing this one opens or closes that one, unlocking it, and so
    /// on along the chain. Empty: none.
    /// </summary>
    public string Link { get; init; } = "";

    /// <summary>Doors only: shown when the player tries a one-way door from the wrong side (a $NAME language key or the text)</summary>
    public string WrongSideMessage { get; init; } = "";

    /// <summary>Doors only: played when the player tries a one-way door from the wrong side</summary>
    public string WrongSideSound { get; init; } = "";

    /// <summary>
    /// Doors only: shown each time the player uses the door when it isn't locked, whether that
    /// opens it, closes it or neither (a $NAME language key or the text), in the lock messages'
    /// style. Blake Stone's "OPERATING DOOR."
    /// </summary>
    public string UseMessage { get; init; } = "";

    /// <summary>
    /// Doors only: shown, in place of <see cref="UseMessage"/>, when the player uses the door
    /// while it's locked and has what opens it (a $NAME language key or the text), in the lock
    /// messages' style. Blake Stone's "ACCESS GRANTED / DOOR UNLOCKED." on a <see cref="TakesKey"/> door.
    /// </summary>
    public string UnlockMessage { get; init; } = "";

    /// <summary>
    /// Doors only: the door runs north-south, so it's passed through going east or west (its
    /// East/West faces are the door). False, it runs east-west (North/South are the door).
    /// </summary>
    public bool Vertical { get; init; }

    /// <summary>Walls only: makes this wall a switch the player can use.</summary>
    public MapSwitchTranslation? Switch { get; init; }

    /// <summary>Walls only: makes this wall one that hits of the right damage type break.</summary>
    public MapDestructibleTranslation? Destructible { get; init; }

    /// <summary>
    /// Walls only: the use hint shown while the player faces it (statusbar.yaml use-hint's
    /// hints, by name); a switch's only from a side it can be used from
    /// </summary>
    public string Hint { get; init; } = "";

    /// <summary>Walls only: makes this wall an outlet enemies come out of (Blake Stone's electro-aliens).</summary>
    public MapOutletTranslation? Outlet { get; init; }

    public static MapTextureTranslation None { get; } = new(); // TODO: Missing texture
}

/// <summary>
/// A wall that breaks (Gameplay/DestructibleWalls.cs): hits whose damage type it lists add up
/// their damage on its tile, and once they reach its <see cref="Health"/> (with none, at the first
/// such hit) it breaks, as A_BreakWall breaks it. Then it plays <see cref="Sound"/> and runs
/// <see cref="Actions"/> on its tile's tag; shows its <see cref="Animation"/> while it crumbles, if
/// it has one; then turns into wall <see cref="To"/> (a more cracked stage, itself destructible or
/// not) or with none is gone, leaving open floor with <see cref="Spawn"/> on it.
/// </summary>
public record MapDestructibleTranslation
{
    /// <summary>
    /// "damage-types": the damage types that hurt it; nothing else does. A missile's or a
    /// projectile's is its actordefs `damagetype`; a blast's is its source's, else Blast; a
    /// player's shot or blow is their weapon's `weapon.damagetype`, else Bullet for a gun and
    /// Melee for the knife. Any case. Empty: nothing in play breaks it (actions and scripts can).
    /// </summary>
    public List<string> DamageTypes { get; init; } = [];

    /// <summary>How much damage it takes to break; 0, the first hit of a type it lists breaks it</summary>
    public int Health { get; init; }

    /// <summary>
    /// The wall id (1 to 255) it turns into as it breaks, with its own health and damage types
    /// (the damage so far goes); 0: it's gone, leaving open floor
    /// </summary>
    public int To { get; init; }

    /// <summary>Played from the wall as it breaks. Empty: silent.</summary>
    public string Sound { get; init; } = "";

    /// <summary>
    /// An animdefs animation that plays once (ends in stop), shown on every face as it breaks: the
    /// wall stays solid until it's played, then turns into <see cref="To"/> or is gone. Its
    /// sound, secret, objective and actions go off as it starts. Empty: it breaks at once.
    /// </summary>
    public string Animation { get; init; } = "";

    /// <summary>
    /// The actordefs classes put on its tile once it's gone (rubble, an explosion, something that
    /// was behind it); none when it turns into another wall
    /// </summary>
    public List<string> Spawn { get; init; } = [];

    /// <summary>
    /// What's left once it's gone: "floor" (the default) or "arch", where a wall taller than a
    /// story only loses its bottom one and the rest stays up as an arch
    /// </summary>
    public string Leaves { get; init; } = "floor";

    /// <summary>"floor-flat": the floor flat index (mapdefs flats, plane 2's low byte) its tile gets once it's gone; left out, what plane 2 has</summary>
    public int? FloorFlat { get; init; }

    /// <summary>"ceiling-flat": the ceiling flat index (plane 2's high byte) its tile gets once it's gone; left out, what plane 2 has</summary>
    public int? CeilingFlat { get; init; }

    /// <summary>
    /// The action calls run as it breaks, as a switch's are (every switch action is in the
    /// actions reference), on whatever shares its tile's tag (its own tile isn't a target), as
    /// used by the player who broke it
    /// </summary>
    public List<string> Actions { get; init; } = [];

    /// <summary>Counts toward the level's secrets: its tile in the total as the level loads, found as it breaks</summary>
    public bool Secret { get; init; }

    /// <summary>A level objective (game-info objectives) it's one of: counted as the level starts, one done as it breaks. Empty: none.</summary>
    public string Objective { get; init; } = "";

    /// <summary>"players-only": only a player's shots, blows, missiles and blasts hurt it, not enemies'</summary>
    public bool PlayersOnly { get; init; }
}

/// <summary>
/// A wall that lets enemies out (Managers/LevelAI.cs): every so often, while the room beside
/// it joins the player's, one comes out onto open floor beside it.
/// </summary>
public record MapOutletTranslation
{
    /// <summary>The actordefs class that comes out</summary>
    public string Class { get; init; } = "";

    /// <summary>Seconds between them, [min, max] at random; a 0xFA value on the wall's object-plane tile sets it instead</summary>
    public List<int> Delay { get; init; } = [8, 30];

    /// <summary>How many from this outlet can be about at once, by skill (the last for any skill past the list)</summary>
    public List<int> Max { get; init; } = [1];

    /// <summary>Played where one appears</summary>
    public string Sound { get; init; } = "";
}

/// <summary>
/// A wall the player uses (like a door) to set things off. Using it turns it into wall
/// <see cref="To"/>, plays <see cref="Sound"/> and runs <see cref="Actions"/> through
/// Entities.MapTriggerRegistry, which act on whatever shares the switch tile's tag. If wall
/// <see cref="To"/> has a switch of its own (back to this one, say), it's a toggle; if not, the
/// switch is thrown once and stays that way. Other walls with the switch's tag that are this
/// wall or wall <see cref="To"/> turn into <see cref="To"/> with it, without running their
/// actions, so switches linked to the same things stay in step (Blake Stone's barrier switches).
/// </summary>
public record MapSwitchTranslation
{
    /// <summary>
    /// The wall id it turns into when used (1 to 255); 0 leaves the wall as it is. On a patch's
    /// switch, the patch id it turns into (1 to 255).
    /// </summary>
    public int To { get; init; }

    /// <summary>Patches only: once used, the patch comes off the wall (a switch that works once, say, or an item taken off a shelf)</summary>
    public bool Remove { get; init; }

    /// <summary>
    /// The faces it can be used from (north, south, east, west): using it while facing east
    /// presses its west face. Empty means any.
    /// </summary>
    public List<string> Sides { get; init; } = [];

    /// <summary>Played as it's thrown. Empty: silent.</summary>
    public string Sound { get; init; } = "";

    /// <summary>The inventory item class (e.g. "GoldKey") the player must carry to use it. Empty: none.</summary>
    public string Lock { get; init; } = "";

    /// <summary>
    /// Several inventory items that lock it together, as a door's `locks:` do: the player needs
    /// <see cref="LocksNeeded"/> of them (all of them when that's 0), on top of <see cref="Lock"/>
    /// if it has one too. Short of one, its key's `key.switchlockedmessage` is shown, unless
    /// locks-needed is less than all of them: then it's that the switch is locked, so give such a
    /// switch a lock-message.
    /// </summary>
    public List<string> Locks { get; init; } = [];

    /// <summary>How many of <see cref="Locks"/> the player must carry to use it (any of them). 0, or more than there are, needs all of them.</summary>
    public int LocksNeeded { get; init; }

    /// <summary>
    /// Throwing it uses up the items it needed (<see cref="Lock"/> and those of <see cref="Locks"/>
    /// it took). It's locked again whenever it's this wall or patch again, so a toggle's `to` (with
    /// no lock of its own) is best switched back to an unlocked copy of this one; a reset-tics
    /// switch comes back locked.
    /// </summary>
    public bool TakesKey { get; init; }

    /// <summary>
    /// Shown when it's used without its <see cref="Lock"/> item (a $NAME language key or the
    /// text itself). Empty uses the lock item's `key.switchlockedmessage`, else that it's locked.
    /// </summary>
    public string LockMessage { get; init; } = "";

    /// <summary>The hud-messages.yaml style for <see cref="LockMessage"/>. Empty uses the lock item's `key.lockedmessagestyle`.</summary>
    public string LockMessageStyle { get; init; } = "";

    /// <summary>Played when it's used without its <see cref="Lock"/> item. Empty uses the lock item's `key.lockedsound`.</summary>
    public string LockedSound { get; init; } = "";

    /// <summary>
    /// The action calls to run, in order (`A_Exit`; every switch action is in the actions
    /// reference). They act on whatever shares the switch tile's tag (map plane 4); tag 0 is no
    /// tag, so an untagged switch's find nothing. The switch's own tile is never a target, though
    /// it has the tag, except for A_ChangeTexture, which changes it tagged or not. Write a call
    /// with arguments as a block list item (`- A_SetScroll(7, 0, 4)`): in a [flow, list] its
    /// commas would split it.
    /// </summary>
    public List<string> Actions { get; init; } = [];

    /// <summary>
    /// A switch that turns back by itself (Midnight Assault's timed switches): this many tics
    /// after it's thrown, it and the linked ones thrown with it go back to what they were, and
    /// <see cref="ResetActions"/> run. Make its `to` a wall or patch that isn't a switch, so it
    /// can't be used meanwhile. 0: it stays thrown.
    /// </summary>
    public int ResetTics { get; init; }

    /// <summary>The action calls run as a <see cref="ResetTics"/> switch turns back (A_CloseDoor, say)</summary>
    public List<string> ResetActions { get; init; } = [];

    /// <summary>
    /// A level objective (game-info objectives) this switch is one of: each wall or patch with it
    /// counts toward the level's total as the level starts, and one is done as it's thrown
    /// (Midnight Assault's sabotage targets). Empty: none.
    /// </summary>
    public string Objective { get; init; } = "";

    /// <summary>
    /// A name unlocked for good when the switch is thrown (Gameplay/Unlocks.cs: progress.cfg),
    /// {map} and {tag} filled in with the level's map and the switch tile's tag, e.g.
    /// "{map}-kilroy-{tag}": Midnight Assault's Kilroys, remembered from game to game. Empty: none.
    /// </summary>
    public string Unlock { get; init; } = "";

    /// <summary>
    /// "unlocked-to": as the level starts afresh, a switch whose <see cref="Unlock"/> name is
    /// unlocked already is shown as this wall or patch id instead, its objective counted done (a
    /// Kilroy drawn in an earlier game, "Kilroy was here"). 0: it's left as it is.
    /// </summary>
    public int UnlockedTo { get; init; }

    /// <summary>
    /// How the switch finds what it works besides its tag. "object-plane": the switch tile's
    /// object-plane value is a tile's x (high byte) and y (low byte) on this floor, and the
    /// switch shares that tile's tag, as a map-info tag-link would give it (Planet Strike's
    /// barrier switches). Empty: its tag only.
    /// </summary>
    public string Link { get; init; } = "";

    /// <summary>
    /// "needs-link": the switch works only where it's linked to something: its tile has a tag
    /// (map plane 4) or a map-info tag-link code on the object plane, even one to another floor.
    /// Used anywhere else, it's refused with <see cref="UnlinkedMessage"/> and
    /// <see cref="UnlinkedSound"/> and doesn't flip (Aliens of Gold's barrier switch with no F8
    /// code: "WALL SWITCH NOT OPERATIONAL!!"). False: it's thrown linked or not.
    /// </summary>
    public bool NeedsLink { get; init; }

    /// <summary>Shown when a <see cref="NeedsLink"/> switch is used with nothing linked (a $NAME language key or the text). Empty: nothing's shown.</summary>
    public string UnlinkedMessage { get; init; } = "";

    /// <summary>Played when a <see cref="NeedsLink"/> switch is used with nothing linked. Empty: silent.</summary>
    public string UnlinkedSound { get; init; } = "";

    /// <summary>
    /// "on" or "off": which way the switch is thrown, for a smart switch told to turn things
    /// on or off (A_SmartSwitch), which leaves it be if it's already that way. Empty: a smart
    /// switch always throws it.
    /// </summary>
    public string State { get; init; } = "";

    /// <summary>
    /// A script's puzzle (game.puzzle) the player works first: using the switch opens it, and only
    /// a success throws the switch (its `to`, sound, `actions`, keys taken). A fail runs
    /// <see cref="Fail"/>, backing out runs <see cref="Cancel"/>; a result of the script's own does
    /// nothing here (game.onpuzzle hears of it). Empty: no puzzle.
    /// </summary>
    public string Puzzle { get; init; } = "";

    /// <summary>What the puzzle's start gets as its args table, by key (`{ size: 6 }`)</summary>
    public Dictionary<string, string> PuzzleArgs { get; init; } = [];

    /// <summary>The action calls run when its <see cref="Puzzle"/> is failed (A_Alarm, A_HurtPlayer(10), say)</summary>
    public List<string> Fail { get; init; } = [];

    /// <summary>The action calls run when its <see cref="Puzzle"/> is backed out of (none, usually)</summary>
    public List<string> Cancel { get; init; } = [];

    /// <summary>Tics after a failed <see cref="Puzzle"/> before the switch can be tried again. 0: at once.</summary>
    public int Retry { get; init; }

    /// <summary>Shown when it's used before <see cref="Retry"/> is up (a $NAME language key or the text). Empty: nothing's shown.</summary>
    public string RetryMessage { get; init; } = "";

    /// <summary>
    /// Fails of its <see cref="Puzzle"/> before the switch is broken for good: it becomes wall (or
    /// patch) <see cref="Broken"/>, or with none it just never works again. 0: it can be failed
    /// any number of times.
    /// </summary>
    public int Tries { get; init; }

    /// <summary>The wall (or, on a patch's switch, the patch) the switch becomes once its <see cref="Tries"/> are used up; 0 leaves it as it is</summary>
    public int Broken { get; init; }

    /// <summary>
    /// An inventory item that throws it with no puzzle, one used up each time (BioShock's
    /// auto-hack tool). Empty: none.
    /// </summary>
    public string SkipItem { get; init; } = "";

    /// <summary>Whether the player can use it while facing <paramref name="dir"/>.</summary>
    public bool UsableFrom(ControlDir dir)
    {
        if (Sides.Count == 0)
            return true;

        var face = dir switch
        {
            ControlDir.East => "west",
            ControlDir.West => "east",
            ControlDir.North => "south",
            _ => "north",
        };
        return Sides.Contains(face, StringComparer.OrdinalIgnoreCase);
    }
}
