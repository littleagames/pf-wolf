# A story for each player

The stories rework (docs/dev/story-level-plan.md) puts the player on one story per level, and the
things-on-stories plan (docs/dev/story-things-plan.md) lets everything else stand on any story.
In multiplayer every player still shares that one story, so nothing can move one player to another
story without moving them all. This plan gives each player a story of their own. It comes before
lifts (docs/dev/lifts-plan.md), which need it.

## Decisions (2026-11-11)

- **Each player has their own story**, in single player and multiplayer alike (the user picked
  this over lifts that wait for every player, or that pull the others along).
- **The level's story stays fixed.** `MapManager.Story` becomes the level's story: game-info's
  `story` for the level, set when it loads, and it doesn't change during play. TileMap, ActorAt[],
  doors and pushwalls stay on it, as now. A player is on it while their `Story` is 0, as every
  other actor is. A thing with a `Story` of 0 means "on the level's story", so lifts don't drag
  every thing on the old story along with the player.
- **Doors and pushwalls stay on the level's story** (assumed; doors on any story are under Later).
  Off it, a door's tile is its frame and lintel, so it's solid, and a pushwall won't move.
- **A player off the level's story** walks, sees and fights as phase 3 and 4 of the things plan
  have enemies do: what's solid comes from StorySolid and that story's grid, lines go through
  CheckLine3D, melee reaches the same story only, and pickups too.

## The model

- **`PlayerPawn.Story`** is 0 on the level's story, else 1 to 8. It's saved with the actor, as every
  actor's `Story` already is. A player's start spot gives their story (MapManager.PlaneStory: its
  plane 6, else the level's story; not the floor under it, so a start on open floor above the
  street stays on the level's story, as before), and so do co-op respawns and deathmatch spawn spots.
- **Triggers** (walk-over and use triggers, floors triggers, colors codes) belong to their tile's
  PlaneStory too: plane 6, else the level's. Only a player on that story sets one off.
- **Moving.** Player movement (ClipMove, TryMove and the step aside) reads `ActorOn(x, y, story)`
  when the player's off the level's story, as Monster.TileEntry does. A player off the level's
  story marks their story's grid, so enemies there walk around them.
- **Using things.** Off the level's story, PlayerUse looks at the faced tile on the player's story:
  a wall switch (or a patch's) counts if its wall is solid there and on the level's story (TileMap
  holds a switch's state), a door doesn't, and a pushwall's use trigger only on its tile's story.
  An actor's Use state and talking reach the player's own story only.
- **Rendering from the viewer's story.** The renderer takes a view story, the viewing player's (or
  the camera's), in place of `map.Story` (WallPosts, SpriteDrawing, flats and sky, particles,
  weather, the automap). It reads walls from `StoryTiles(story)`: TileMap on the level's story,
  else a grid of wall ids built the way ApplyStory builds TileMap, cached per story and rebuilt
  when a block changes (pushwalls, destructible walls, lifts). Things on the level's story are
  drawn at its height, so seen from another story they sit above or below the viewer.
- **Fighting.** Enemies pick, see and shoot players on their own stories (CheckLine3D from the
  pawn's story). Projectiles hit a player where their flight story is that player's. Blasts reach
  players by story too. A player's auto-aim, hitscan and missiles start from the player's own story,
  and so do players shooting each other in deathmatch.
- **Sound** goes by area, as before. A player off the level's story keeps the area of the last tile
  they stood on that had one.

## Phases

1. **A story for each player.** `PlayerPawn.Story` set from the start spot, then moving, using
   things and pickups on the player's story. An audit of every `map.Story` and `OnPlayersStory`
   that means "the player's" rather than "the level's". The `story` cheat moves the console player
   (`levelstory` for the old behaviour). Tests; demos identical (every player's Story stays 0).
2. **Rendering from the viewer's story.** A view story through the renderer, and `StoryTiles` for
   RayTrace and WallHits. The weapon, HUD, automap and spectating camera follow the viewer.
   Headless screenshots identical on the level's story; E1M1 viewed from story 2 with
   `wallheight 2` matches today's `story 2`.
3. **Fighting across players' stories.** Enemies' sight, targets and shots; projectiles and blasts
   on players; the player's attacks from their story; deathmatch hits between players on different
   stories. Tests.
4. **Multiplayer.** Mid-game join carries each player's story (net version bump), co-op respawns and
   deathmatch spawns on their spot's story, the scoreboard and spectating unchanged, loopback tests
   with two players on different stories. Manual-testing items.

## Status

Phase 1 done 2026-11-11 (PlayerStoriesTests). `OnPlayersStory` is now `MapManager.OnLevelStory`;
`PlaneStory(x, y)` (plane 6, else the level's) and `OwnStory(story)` (0 for the level's) are new.
PlayerThink.SpawnPlayer sets the pawn's Story from its tile's PlaneStory. Off the level's story,
PlayerMovement.TryMove goes through TryMoveOnStory (MapManager.ActorOn on the player's story: its
blocks, doors' frames, moving pushwalls, the edge, its solid things and wall sprites' tiles) and
EnemyInTheWay reads that story's grid; blocktiles and docks only count on the level's story. Thrust
sets a tile's triggers off only on its PlaneStory. PlayerUse: triggers on their PlaneStory, switches
and patches on a wall solid on the player's story, doors on the level's only (a vehicle's too),
actors' Use states and LevelAI.TryTalk on the same story. Enemies are stopped by (MoveObj, a shove)
and wait for (a Spectre's return) players on their own story only; a door waits for players on the
level's story. Pickups (PlayerView.TouchItems) are on the player's story. Things spawned from a
player (SpawnAtActor) and hit puffs take the player's own story. `story N` moves the console player
(saying so when that's inside a block), `levelstory N` is the old cheat, and `where` shows both
stories.

Approximations: a player off the level's story keeps the area of their last tile with one, as an
enemy does; a wall sprite's panel check doesn't look at its story; a diagonal wall's tile is solid
whole off the level's story.

Phase 2 done 2026-11-11 (PlayerStoriesTests). FrameRefresh.ThreeDRefresh sets RenderState.ViewStory
(the camera target's story, else the level's) and RenderState.Tiles (MapManager.ViewTiles: TileMap
on the level's story, else a grid built each frame the way ApplyStory builds TileMap, a door's tile
as the wall it's set into). RayTrace, WallPosts, WallHits, SkyAndFlats, SpriteDrawing and Weather
read those in place of map.Story and TileMap; things are placed by their StoryOf against the view's
story (and need the depth buffer when any is off it); particles, kept up from the level's floor,
are raised by the difference. The automap draws the player's own story (ViewTiles, IsOverhead with
a story). Lighting, actor lights and particles' collisions stay the level's. Checked headless: 16
shots on the level's story pixel-identical to phase 1's but for the status bar's face; E1M1 with
`wallheight 2`: `story 2` matches the old `levelstory 2` but for the door (its frame's wall from
above) and a thing on story 1 under the floor; the Rooftops Demo's street with `story 1`: the roofs
as walls, the bridge overhead, both guards at eye height.

Approximations: from another story a door's tile is a solid wall all the way up (the door itself
isn't drawn below or above); lights and shading are worked out on the level's story.

Phase 3 done 2026-11-11 (PlayerStoriesTests, MissilesTests). Most of the fighting already went by
each actor's story (CheckLine, TileDistance, SameStory, AimAcrossStories), so a player's own Story
carried it: enemies see, aim and shoot at a player on their story or another along a 3D line. What
assumed players were on the level's story now goes by theirs: an enemy's projectile hits a player on
the story it's flying in (Projectiles.Projectile), and a player's missile a rival likewise
(Missiles.RivalHitBy's story); a blast spreads over the floor to players on its story and reaches
the rest along a clear 3D line (Explode); the knife and pellets reach the player's own story; a
missile fired at something on another story than the player's climbs to it. LineOfSight.TraceShot
takes the shooter's story (StorySolid there: puffs on the roofs' walls from the street, a door's
frame). Checked headless: on the Rooftops Demo's street (`story 1`) a guard closes in and shoots
the player (100 → 72); floating over the street on the level's story, nothing in the same time.

Approximations: a player's shot off the level's story doesn't break destructible walls (walls break
on the level's story only); floor damage goes by the tile's floor texture whatever the story (the
floor's drawn under whoever stands there).

Phase 4 done 2026-11-11 (PlayerStoriesTests). The mid-game join already carried each pawn's Story
(ActorSnapshot); NetProtocol.Version is 18 so a build without player stories can't play with one.
Co-op respawns (Players.Respawn) take their spot's PlaneStory as SpawnPlayer does (deathmatch
spawns and joins go through SpawnPlayer); Players.FreeTileNear keeps to the start's story (players
beside a start on the street start on the street too), and IsOpenFloor reads the floor's story
(MapManager.ActorOn off the level's). Cheats don't run with others, so the `story` cheat can't put
machines out of step; the per-story view tiles are drawing only. Checked headless with a second
local player (`addplayer`) on the Rooftops Demo: the first in the street (`story 1`) is shot (100 →
67), the second over it on the level's story isn't; spectating draws from the watched one's story.
A real two-machine loopback game hasn't been played: hosting and joining are menu-only.

## Later

- Doors and pushwalls on stories other than the level's (plane 6 on a door's tile).
- Switches on walls that aren't solid on the level's story (their state lives in TileMap).
