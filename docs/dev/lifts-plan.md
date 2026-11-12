# Lifts, stairs and A_SetStory: changing story during play

A level's player starts on one story and, until now, stays there: only the `story` cheat moves
them. This plan adds the ways to change story during play: an instant action, platform lifts and
stairs, for players and for enemies. It needs a story for each player first
(docs/dev/player-stories-plan.md), so one player riding a lift in multiplayer doesn't move the rest.

## Decisions (2026-11-11)

- **All four:** an instant `A_SetStory`, platform lifts, stairs (ramps), and enemies using them.
- **Smooth for the rider.** A rider's view rises or sinks smoothly, and so do the sprites of
  things riding with them (their `Z`). Seen from anywhere else, the platform's block steps a whole
  story at a time, so the renderer needs no sub-story blocks for lifts.
- **Each player has their own story** (the player-stories plan). A lift carries whoever stands on
  it, and nobody else.

## A_SetStory

`A_SetStory(story, fade, x, y)` for triggers, switches, actordefs states and Lua (`game.setstory`):

- `story` is 1 to 8, or `+N` / `-N` from the activator's story.
- `fade` is a screen transition name, or empty for none.
- `x y` is an optional tile to put them on; empty keeps their tile.

It moves the activator: a player, or an enemy from its own states. It's refused when the tile is
solid on the new story. Things carried (a latched biter, a vehicle's driver) go with it. Ladders and
hatches are a trigger tile with A_SetStory on it.

## Platform lifts

- **A lift is its tag's tiles** (plane 4). Each one is a floor tile whose block's top is the
  platform. A tile with no block is a platform at the ground: a lift's top is the stop of its
  tile's lower block, 0 for the ground.
- **`A_Lift(tag, mode, stories, speed, wait, start sound, stop sound, monsters)`** on switches and
  triggers, and `game.lift` in Lua:
  - `mode` is `up`, `down`, `toggle` or `to`. `up` and `down` go there and back after `wait` tics
    (a negative `wait` means one way).
  - `stories` counts for `up` and `down`, or is the story for `to`.
  - `speed` is in texels a tic.
  - `monsters` lets enemies set it off by stepping on it.
- **The top moves, and the bottom stays**, so a lift is a column that grows and shrinks, as a Doom
  lift is a sector's floor: nothing fits under it. It stops below the tile's upper block (an
  overhead) or the level's ceiling.
- **Moving.** Each MovingLift (a list, as MovingPushWall's) adds `speed` to its height each tic.
  As the top crosses a story, the tiles' blocks change (SetBlocks), ApplyStory runs for those
  tiles, and the story tiles cache and story grids are rebuilt. Saved with the level (save version
  bump), along with plane 3 as now.
- **Riders** are whoever and whatever stands on the lift's tiles on the story over its top:
  players, enemies, items and decorations. Each rider's `Z` follows the top between stories. At a
  story it crosses, the rider's `Story` changes and its `Z` goes back by a story. Riders can walk
  about on the lift's tiles while it moves but not off them, as if a wall stood around it.
- **The rider's view.** A riding player's eye is their eye height plus their `Z`, so it runs over a
  story while they ride. The renderer swaps to the next story when the eye passes a story's top,
  which keeps it within one story (0 to 64). The eye-height clamp (4 to 60) is widened for riders;
  check what eye 0 and 63 do to flats near the horizon.

## Stairs (ramps)

- **A ramp is a floor tile with a direction** in floors.yaml (or flats.yaml), by its plane-2 floor
  index: `ramp: north` and the like. Its floor goes up one story across the tile toward that side,
  starting from its block's top.
- **Walking it.** The floor's height under a player or enemy follows where they stand on the tile.
  Their `Z` is that height, and their story changes at the tile's middle. From the low side it's
  walkable, and from the high side you walk down it. The two sides it doesn't face are walls: the
  ramp's side faces, drawn with the floor index's `sides:`.
- **Drawing it** is new renderer work. A ramp's floor is a sloped plane over one tile, cast pixel
  by pixel where a ray crosses it (the plane's height at each point), with its two side faces as
  triangles. The editor's 3D view gets the same slope. Ramps are their own phase, and they can be
  dropped or moved later without holding up lifts.

## Enemies

- **Riding.** An enemy standing on a lift rides it, as every rider does.
- **Reaching a player on another story.** Chasing and A* (CanPassTile) gain links between stories:
  a ramp's two ends, a lift's tiles to the story it goes to (only for lifts with `monsters`), and an
  A_SetStory trigger tile. An enemy heads for the nearest link toward the player's story. On a
  `monsters` lift it sets it off, rides, and steps off at the top.
- **A_SetStory** in an enemy's states moves it, so a mod's climber or jumper can take it.

## Phases

0. **Per-player stories first** (docs/dev/player-stories-plan.md, all four phases).
1. **A_SetStory.** The action, `game.setstory`, its checks and fade. Tests; a trigger in the
   Rooftops Demo (a ladder from the street to the roofs and back).
2. **Platform lifts.** A_Lift and `game.lift`, MovingLift, blocks changing story by story, riders
   carried, held on and changing story, sounds, save version bump. Tests; headless checks of a lift
   going up and back down on E1M1 with `wallheight 3`.
3. **The smooth ride.** The rider's view and riding sprites following the top, and the widened eye
   clamp. Headless shots through a ride.
4. **Enemies on lifts and links.** Links between stories in chasing and A*, `monsters` lifts,
   A_SetStory for enemies. Tests.
5. **Ramps.** floors.yaml `ramp:`, the floor's height and story change along it, side faces as walls,
   the sloped floor in the game's renderer and the editor's 3D view, ramp links for enemies. Tests;
   headless shots.
6. **Editor and examples.** Lift tags and ramps shown in the 2D view (arrows for ramps), level checks
   (a lift tag with no blocks, a ramp whose high side is solid), a Lifts Demo mod (or the Rooftops
   Demo with a lift, a ramp and a ladder), docs, manual-testing items.

## Status

Phase 0 done 2026-11-11: docs/dev/player-stories-plan.md, all four phases (08f385ae..64c55920).

Phase 1 done 2026-11-11 (PlayerStoriesTests). Gameplay/StoryActions.cs: A_SetStory(story[, fade[,
x, y]]) for triggers and switches (the activator) and actordefs states (the actor), ParseStory
(1 to 8, or +N / -N from the actor's own), SetStory (refused where the tile's solid on that story,
by StorySolid or a solid thing on its grid; a player is put in the middle of their tile, a latched
biter goes along, and PlayerMovement.Thrust(0, 0) catches their tile and area up; an enemy's
unmarked and goes to its new story's grid by MoveToStory). A fade style fades the local player's
view out and back in, as game.fade. Lua: game.setstory(story[, fade[, x, y]]) for the acting
player, actor:setstory(...), and the actor field `story`; ScriptApi and GameActions list them.
The Rooftops Demo has a ladder: use the parapet at 26,29 from the street (trigger 451, its plane 6
on story 1) to climb onto the roof at 25,29, and the one at 26,30 from the roof (trigger 452) to
climb down to 27,30. Checked headless: game.setstory down to the street and back up by "+2" with
fades, refused onto a roof's wall from the street and for story 9.

The `story` cheat stays as it was (it puts you on a story even inside a block, saying so) rather
than going through SetStory, which would refuse that.

Phase 2 done 2026-11-11 (PlayerStoriesTests). Gameplay/Lifts.cs, made by MapManager as its
Scrollers are (`map.Lifts`): A_Lift(mode, stories[, speed[, wait[, start sound[, stop sound[,
"monsters"]]]]]) on switches and triggers works the switch's tag (an actor's A_Lift names the tag
first), and game.lift(tag, ...) for scripts. Modes up, down (by stories) and to (the riders'
story); `toggle` was left out (a wait brings it back; two switches do the rest). A lift tile's
column (Lifts.Column) is its block from the ground (a wall's default block too), a tile whose
only block starts higher keeping it over the column. MovingLift (Tag, Top, Target, Home, Offset,
Speed, Wait, Waiting, Monsters, sounds) moves Speed texels a tic (2: 32 tics a story); each story
it crosses sets the tiles' blocks (SetColumn), runs ApplyStory, and moves whoever's on the
platform's story with it (players' Story; things and enemies by MoveToStory). It stops a story
under the lowest block over its tiles and under story 8, waits (105 tics, or none for a negative
wait, one way) and goes back to Home. A player riding a moving lift (PlayerMovement.TryMove) can't
put their middle off its tiles. Saved at the end of the level body (save v47), sent with a
mid-game join (net protocol 19), in the game checksum. Ticked after pushwalls (LevelLoop), cleared
as a level's set up. Fixed on the way: a loaded game's moving pushwall lost its stories
(LevelBodies.ApplyLevelBody copied only its position). Checked headless: E1M1 with `wallheight 3`,
the player's tile and the next tagged 9 and `game.lift(9, 'up', 2, 2, 140, ...)`: story 2 at 40
tics, 3 at 80, still 3 while it waits, back on story 1 after.

Approximations until phase 3: riders change story a whole story at a time (the view jumps), and
enemies riding it can walk off it.

Phase 3 done 2026-11-11 (PlayerStoriesTests). MovingLift keeps its platform's height in texels
(Level, replacing phase 2's Offset; save v47 wasn't released between) and moves it Speed texels a
tic; its blocks and its riders' story follow the nearest whole story (Top), changing half way
between two, so a rider's never more than half a story off their story's floor. Lifts.RideRise
(MovingLift.Rise: Level - Top × 64, -32 to 32) is how far: FrameRefresh.Setup3DView adds it to the
camera's eye height (clamped to 1-63 while riding, in place of 4-60), and SpriteDrawing.PlaceOnStory
to a riding thing's Z, so the ride looks smooth to the rider and riders look smooth to others;
weather and particles, placed from the view's floor and eye, follow. The plan's swap of the view's
story at the eye's story top comes to the same: the rider's own story changes half way. Checked
headless: E1M1 with `wallheight 3` and a lift at a texel a tic, shots through the ride, the walls
and the door sinking smoothly.

Approximations: the platform's tiles step a story at a time seen from elsewhere (the decision);
open floor with no block under it is drawn at the viewer's story, so a lift up a shaft of it shows a
floor appearing under the eye half way (a level built for lifts has real floors to rise to); a door
off the rider's story is its frame's wall (the player-stories plan's door approximation), so one
seen while riding turns into a wall half way; the eye's rise isn't smoothed between tics (it moves
per tic: 2 texels at the default speed).

Phase 4 done 2026-11-11 (PlayerStoriesTests). Gameplay/StoryLinks.cs (`map.Links`, made with the
lifts, built as a level's set up): the level's lifts for enemies (a trigger's or switch wall's
A_Lift with "monsters", by the tag of its tile, with its arguments) and its ladders (A_SetStory
triggers that name a tile: from their tile's PlaneStory to their story). Monster.SeekDelta (and
BlakeMonster's, falling back to it): after something on another story, an enemy heads for the
nearest link from its own story going the target's way (LiftGoesTo works out where a lift would
take it from where it is), instead of the target's tile; on a lift's tile, with the lift at rest
on its story, it sets the lift off with its arguments and stays on; on a walk-over ladder's tile,
or beside a use one's, it takes it (as A_SetStory, through the StoryActions hook). Monster.Blocked
keeps an enemy riding a moving lift on its tiles. A lift's tiles are now only its tag's floor tiles
(Lifts.Tiles, OnLift: not a wall, door or trigger tile): the switch that sets a lift off shares
its tag, and phase 2 would have moved the switch's wall too. Checked headless: on the Rooftops
Demo, the player on the roof (`tp 24 31 0`) and an alarm raised, both street guards walk to the
ladder at 26,29, climb it and come at the player on the roof.

Approximations: links are straight-line nearest (not by path); a ladder's use side is any tile
beside it; an enemy only takes a link that goes the target's way directly (no lift to a middle
story and a ladder on); A_SetStory in enemies' states is phase 1's, unchanged.

Phase 5 done 2026-11-11 (PlayerStoriesTests, EditorThingStoriesTests). mapdefs flats `ramps:`
(MapFlatsTranslation.Ramps, by floor index: north, east, south or west, the side it rises toward;
merged like sides:). MapManager RAMPS: RampAt (a floor tile's way and the top of its column from
the ground), RampFraction, RampAllows (onto a ramp from its low side on its low story or its high
side on its high one, off it across those edges, as any tile over or under it), StoryAfterRamp
(its low story on its low half, its high one on its high half), RampRise and FloorRise (a lift's
rise plus a ramp's: the view's eye and sprites' Z, as phase 3's). Players: PlayerMovement.TryMove
checks RampAllows by the tile their middle's going to, FollowRamp sets their story as they move
(and each tic). Enemies: Monster.TryWalk's RampStep (onto one: its high story, its middle's; off its
low edge: its low story), and StoryLinks takes ramps as ways up or down (to the low side's tile,
onto it, off the side the target's way). The renderer: WallPosts.OpenTile marks a ramp's tile
(never a plain one) and drops its column's top floor; CloseTile's QueueRamp queues the side of its
wedge the trace came in across (a face from its column's top up to the slope there, DrawWedge) and,
seen from over its plane, its slope (DrawSlope: the floor's height along the ray is A + B ×
distance, so each row's distance comes straight from it; the ramp tile's floor flat, its light and
depth per row). On a level with ramps every sprite's hidden pixel by pixel (the depth buffer), as
a wedge or slope can be in front of part of it. WallHits gives a ramp's tile its floor index's
sides: texture. The editor's 3D view (LevelMesh.AddRamp) has the sloped floor, its two sides and
its high end; MapTiles.Ramp. Checked headless with a scratch mod (floor indices 9 and 10 ramps
east and north) on E1M1 with `wallheight 3`: a run of three rising to the east wall, one from the
side (its wedge a triangle, the corpse behind it hidden), standing on one, and from a story up.

Approximations: the game's renderer didn't draw a ramp's high end (drawn since the play-test
fixes below); a wedge's side shows only where the trace came in
across it, so a side seen through the tile's far edge doesn't; the side walls of a ramp go by the
tile under the player's middle (the box can lean over them); an enemy changes story as its step
onto or off a ramp starts.

Phase 6 done 2026-11-11 (EditorThingStoriesTests). The editor's 2D view draws a ramp's arrow the
way it rises (with walls showing) and an "L" badge on a lift's tiles (MapTiles.LiftTags: the tags
a trigger's or switch wall's A_Lift works; IsLiftTile: its tag's floor tiles that aren't
triggers); the switch's line to its lift is the tags view's switch links. The tile info says
"Ramp: rises north from story 1 to 2" and that a tile's tag is a lift's. Level checks
(LevelChecks.CheckStoryWays): a lift switch whose tag has no floor tiles, a ramp floor index on a
wall or door, a ramp whose low side is solid on its low story or whose high side is solid on its
high story, and a ladder (MapTiles.Ladders: A_SetStory naming a tile) landing somewhere solid or
on a story that isn't one. The Rooftops Demo has a lift from the street to the bridge (tile
27,29, tag 9; its switch the street tile south of it, trigger 453 with "monsters") and stairs of
two ramps at 31,30 and 31,29 (floor index 4, `ramps: 4: north`) up to the bridge. Checked headless:
the stairs from the street (their slopes and wooden sides), and with an alarm a street guard
taking the lift up to the player on the bridge.

All six phases (and phase 0, the player-stories plan) are done.

Fixes after play-testing the Rooftops Demo (2026-11-11):

- The stairs' first ramp drew as a floating tile: a tile open all the way down took the ground
  as its floor, but a ramp with no block left CellFloor at 0. WallPosts.OpenTile now gives such
  a ramp `int.MinValue`, so its slope draws from the ground.
- The lift was hard to find (its switch an invisible street tile beside the ladder, so using the
  ladder faded you to the roof instead). It's moved to the bridge's east end (32,29, tag 9), with
  an elevator panel on the blue building's wall beside it (patch 1, `mapdefs/patches.yaml`, a
  switch running A_Lift; the wall shares the tag). StoryLinks.Build and the editor's
  MapTiles.ActionsAt now read patch switches' actions too. The ladders have facing messages.
- Walking on open air: **falling** (Gameplay/Falling.cs). After its think, a player or an enemy
  above story 1 with nothing under it (MapManager.FloorStoryUnder: the top of the highest solid
  block under it, a ramp, or the ground) falls, at 0.5 texels a tic faster each tic up to 16. The
  drop is Actor.FallZ, added into FloorRise for the view and the sprite; the story goes down a
  story half way through one. Landing does game-info `fall-damage` × (stories fallen − 1).
  Someone a lift carries doesn't fall. Saved with the actor (save v48, net v20).
- A ramp on a block disappeared from below: seen from a story its block takes in, the tile is
  BlockWall in the view's tiles, a wall hit, and OpenTile only took a ramp on an open tile, so its
  wedge and slope over the block were never queued (the stairs' second ramp from the street; any
  ramp 2 stories up from the ground). OpenTile now takes a ramp on a BlockWall tile too, and draws
  its **high end** (a full story's face, RampT 1) when the trace comes in across it, so the game's
  renderer has it now as the editor does.

## Later

- Platforms that move without anyone standing on them, or that move sideways.
- Crushing ceilings, and lifts that reverse when blocked overhead.
- Doors on lifts' stories (see the player-stories plan's Later).
