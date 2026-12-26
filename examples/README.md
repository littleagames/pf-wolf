# Examples

## Switch Demo (`mods/switch-demo`)

A small level that replaces Floor 1 (Wolfenstein 3D only) to show off wall switches: walls
you use, like doors, that act on whatever shares their **tag** on the map's tag plane (plane 4).

Building the game copies it to the `mods` folder next to `Wolf3D.exe`. To play it, switch it
on in **Options → Mods** (the game restarts) and start a new game, or run:

```
Wolf3D.exe --file switch-demo
```

The hall has seven switch stations, and the scroll room south of it two more (the elevator's lever panels):

1. **North wall, left:** opens the door next to it and holds it open; use it again to close
   it. The door is gold-locked and the level has no gold key, so only the switch opens it.
2. **North wall, right:** turns the hall's lights on and off (`A_Activate` / `A_Deactivate` on
   `SwitchLightOff` actors).
3. **West wall, top:** pushes the brick wall below it into a secret room, once
   (`A_MoveWall`). The silver key is in there. Its lever sticks for a moment before it goes
   up: the thrown switch's texture is an animation that plays once.
4. **West wall, bottom:** hangs flags on the south wall and takes them down (`A_SetWall`).
5. **East wall:** locked until you have the silver key; then it opens the way to the exit.
6. **North wall, right of station 2:** fades the lights in the dark room behind the archway
   next to it up and down (`A_SetZoneLight` on light zone 1).
7. **Inside that room, on its far wall:** sets off the hall's alarm, red light strobing across
   the hall (`A_SetZoneLight` with a tint, then `A_SetZoneEffect` on light zone 2), and turns
   it off again. While the alarm is on, its lever flicks up and down (`A_ChangeTexture` swaps
   the lever's texture for a looping animation).

Stations 6 and 7 work on **light zones**: each tile's zone is its value on the zone plane
(plane 5), and the mod's `game-info.yaml` says how each zone is lit. Unlike the other
stations, they name the zone they change rather than acting on a tag.

While the room's lights are off, its floor lamp gives off a warm, flickering glow of its own:
an **actor light** (`light.*` properties in the mod's `actordefs/demo-lights.yaml`). Fire your
gun in there too: the weapons' muzzle flashes light up the dark around you.

Through the archway in the hall's south wall is the **scroll room**, whose textures slide
along: a conveyor floor running east (tag 6) and a two-story waterfall on the far wall, with
its diagonal corners (tag 7). The mod's `game-info.yaml` lists each **scroller** by tag, with
its speed and which surfaces it moves. Two more stations work them:

8. **Scroll room, west wall:** stops the conveyor, and starts it again (`A_ToggleScroll` on
   its own tag).
9. **Scroll room, east wall:** turns the waterfall from a trickle to a torrent and back
   (`A_SetScroll(7, 0, 4)`, naming the tag, as this switch has none).

The exit room has the usual elevator switch, now just a switch whose action is `A_Exit`.

### What's in it

- `mapdefs/walls.yaml`: the switch walls (ids 50-67), each with its `switch:` block. Every
  field is in the docs' [mapdefs reference](https://www.littleagames.com/pf-wolf/docs/latest/reference/mapdefs),
  and every action in the [Actions reference](https://www.littleagames.com/pf-wolf/docs/latest/reference/actions).
- `animdefs/switch-demo.yaml`: the two lever animations, made of the game's own lever
  textures. Animations are in the
  [animdefs reference](https://www.littleagames.com/pf-wolf/docs/latest/reference/animdefs).
- `mapdefs/things.yaml`: object 500, a `SwitchLightOff`, and 501, the light room's
  `FlickeringLamp`.
- `actordefs/demo-lights.yaml`: `FlickeringLamp`, a floor lamp with an amber, flickering
  light. Actor lights are the `light.*` properties in the docs'
  [Actor properties](https://www.littleagames.com/pf-wolf/docs/latest/reference/actor-properties)
  (and the switch actions `A_SetLight` / `A_LightOff` in the
  [Actions reference](https://www.littleagames.com/pf-wolf/docs/latest/reference/actions)).
- `game-info.yaml`: merged into the game's own; it gives the level its light zones (the
  dark room, and the hall with the alarm's strobe timing) and the scroll room's scrollers.
  The zone and scroller fields are in the
  [game-info reference](https://www.littleagames.com/pf-wolf/docs/latest/reference/game-info).
- `maps/MAP01.wad`: the level, an ECWolf binary map with PFWolf's six planes. It's built
  by `tools/make-switch-demo-map.ps1` from an ASCII layout; edit the layout there and run
  it again to change the level:

  ```
  powershell -ExecutionPolicy Bypass -File examples/tools/make-switch-demo-map.ps1
  ```

In game, the `tag` console command (with cheats on) shows or sets a tile's tag, and
`actors` lists each actor's tag. `zone` shows or sets a tile's light zone, `zonelight`
lists the zones and how each is lit, and `lights` lists the actors giving off light.

## Tall Walls Demo (`mods/tall-walls-demo`)

A castle courtyard that replaces Floor 1 (Wolfenstein 3D only), to show off walls taller than
one story, textures drawn for them, arches and a sky.

```
PFWolf.exe --file tall-walls-demo
```

It replaces Floor 1 like the Switch Demo does, so switch on only one of the two at a time.

You start in a 1-story gatehouse. Through the door is the courtyard:

- **The curtain wall** around it stands **3 stories** tall, with a 64x192 texture: rough stone
  at the bottom, a banner across the upper two stories, battlements along the top. The lintel
  over the door you came through is that same wall, 3 stories up.
- **The keep** in the middle is **2 stories** (a 64x128 texture with a window in the upper story).
- **The colonnade** along the west side: brick pillars 2 stories tall with **arches** between
  them, open floor tiles with a block of wall from story 2 up. Walk under one and look up
  (`pitch 20` in the console) to see its underside.
- **The gate** in the north wall: a 3-wide arch, **3 stories**, between 3-story brick pillars.
  The garden behind it has the elevator.
- **The stepped wall** on the east side: the game's own grey stone at 1, 2 and 3 stories.
  A 64x64 texture repeats once per story.

The level has no roof, so `sky` in `game-info.yaml` puts a dusk sky above the walls.

### What's in it

- `textures/`: the tall textures, as PNGs. A picture in a mod's `textures/` folder is a wall
  texture of that name, even in a subfolder (`textures/castle/`; the same goes for `flats/` and
  `sprites/`). It can be any height: each 64 pixels is a story (for one 64 wide; a wider one is
  sharper, as many rows a story as it's wide: see the Hi-Res Demo), counted up from the
  floor, and on a wall taller than the picture it starts again from the bottom. Each comes as
  `NAME1` (for north and south faces) and a darker `NAME2` (east and west), like the game's own walls.
  - `TWTOWR1`/`2`: 64x192, the curtain wall
  - `TWSTON1`/`2`: 64x128, the keep
  - `TWARCH1`/`2`: 64x128, the brick pillars. A row of pale voussoirs sits at the bottom of
    the upper story, so an arch beside these pillars has them just over its opening.
- `graphics/TWSKY.png`: the sky, 512 wide, so it goes around the view twice.
- `mapdefs/walls.yaml`: walls 50-52, faced with those textures.
- `game-info.yaml`: the level's `wall-height` (1 story, for every tile the map doesn't raise),
  its `sky` and its floor color.
- `maps/MAP01.wad`: the level. **How tall each wall stands is on the map's height plane
  (plane 3)**, per tile: 0 uses the level's `wall-height`, 1 to 8 is that many stories (a block
  from story 1). An arch is a block on open floor that starts above story 1: its start story
  in the high byte and its stop in the low (0x0202 is story 2 alone, 0x0203 stories 2 to 3; the
  editor's Stories box takes `2-3`). The arch's face and underside come from the wall at the end
  of its row of arch tiles. A door's height is how high its lintel goes.

Everything in the mod (pictures and level) is made by `tools/make-tall-walls-demo.ps1`. The
pictures are drawn pixel by pixel in the script, and the level comes from an ASCII layout in
it. Edit either and run it again:

```
powershell -ExecutionPolicy Bypass -File examples/tools/make-tall-walls-demo.ps1
```

In game, `where` shows the blocks of the tile you're facing. With cheats on, `height <0-8>`
(or `height 2-3`) changes it and `wallheight` changes the level's default. `sky <name|none>`
swaps the sky, and `story 2` puts you on the rooftops.

## Hi-Res Demo (`mods/hires-demo`)

A gallery that replaces Floor 1 (Wolfenstein 3D only), to show off wall textures, flats, doors
and sprites sharper than the game's own 64x64.

```
PFWolf.exe --file hires-demo
```

It replaces Floor 1 like the Switch Demo and the Tall Walls Demo do, so switch on only one of them
at a time.

The hall is two stories tall and runs north from where you start, in four bays. Each has the
same picture on both sides, at 64 on the west wall and floor and sharper on the east, with a
plaque on each saying its size:

- **Sprites**, nearest the start: a vase on a plinth (64x64 west, 256x256 east), a chalice to
  pick up (64x64, 128x128) and a banner hanging across the hall, a wall sprite you walk through
  (64x64, 128x128). Each pair stands the same size; the sharper vase shows the beads and the
  wave line the 64 one can't, and the sharper chalice the pearls between its gems.
- **Brick**: 64x64 west, 128x128 east. The courses and bricks are the same; the mortar on the
  east is half as thick.
- **The emblem**: 64x64 west, 256x256 east. The beads round its ring are too small to show at 64.
- **Tall windows**: 64x128 west, 128x256 east, each one picture over both stories. Look up
  (`pitch 30` in the console) to see their arches.
- **The floor**: marble, 64x64 on the west half, 128x128 (and 256x256 by the emblem) on the east,
  with a 128x128 runner down the middle. **The ceiling**: coffers, 64x64 west and 128x128 east.
- **The door** at the north end is 128x128. The elevator is behind it.

### What's in it

- `textures/`: the wall and door textures. **A texture's width always spans one tile, with
  square pixels**, so one wider than 64 is that much sharper, and a story is as many rows as it is
  wide: 64x64 and 128x128 are both one story, 64x128 and 128x256 both two. One shorter than a story
  repeats up it.
  - `HRBRK64`, `HRBRK128`: the brick
  - `HREMB64`, `HREMB256`: the emblem
  - `HRWIN64` (64x128), `HRWIN128` (128x256): the tall windows
  - `HRDOOR`: the door, 128x128
- `flats/`: the floors and ceilings. **A flat always covers one tile**, so 128x128 and 256x256 are
  just sharper. `HRFLR64`, `HRFLR128`, `HRFLR256` (marble), `HRRUG` (the runner), `HRCEL64`,
  `HRCEL128` (coffers).
- `sprites/`: `HRVAA0`, `HRVBA0` (the vase, 64 and 256), `HRCAA0`, `HRCBA0` (the chalice, 64
  and 128), `HRBAA0`, `HRBBA0` (the banner, 64 and 128). None has an offset: each stands on its
  bottom middle.
- `spritedefs/hires-demo.yaml`: **a sprite needs a scale to be sharper rather than bigger**, as a
  sprite's pixel is a 64th of a tile whatever its size. `HRVB: 4` draws the 256x256 vase the size
  of a 64x64 one; `HRCB: 2` and `HRBB: 2` the 128s. A sprite's 4 letters give every frame of it a
  scale; a frame's own name (`HRVBA0`) gives that frame one, and wins.
- `actordefs/hires-demo.yaml`: the classes, `HiResVase64` and `HiResVase256`, `HiResChalice64`
  and `HiResChalice128` (Wolf3D's Chalice, in another picture), `HiResBanner64` and
  `HiResBanner128` (wall sprites). Nothing in them says a sprite is sharper.
- `mapdefs/walls.yaml`: walls 210-215, faced with those textures. `mapdefs/doors.yaml`: door 84.
  `mapdefs/flats.yaml`: floors 50-53 and ceilings 50-51. `mapdefs/things.yaml`: the sprites,
  970-975.
- `game-info.yaml`: the level's `wall-height`, 2 stories.
- `maps/MAP01.wad`: the level.

Nothing in the YAML says a texture or a flat is high-res: the game goes by its size. Patches and
animdefs animations work the same way, and so do see-through doors. Sprites are the exception,
as above.

Everything in the mod (pictures and level) is made by `tools/make-hires-demo.ps1`. Each picture
is painted from one design in 64ths of a tile, so the sizes differ only in how fine their lines
are. Edit it and run it again:

```
powershell -ExecutionPolicy Bypass -File examples/tools/make-hires-demo.ps1
```

## Rooftops Demo (`mods/rooftops-demo`)

A level that replaces Floor 1 (Wolfenstein 3D only), up on the roofs: the player is on
**story 3**, with a street two stories below.

```
PFWolf.exe --file rooftops-demo
```

It replaces Floor 1 like the Switch Demo does, so switch on only one of them at a time.

Every tile can hold a **block** (or two) from one story to another on the map's height plane
(plane 3). Against the player's story a block is a wall (it takes the story in), floor (it's
under it: its top is drawn with the tile's floor flat) or overhead (it's over it: its underside
is the tile's ceiling flat). You start on a brick roof:

- **The roofs** are the level's plain walls, 2 stories tall (`wall-height: 2`): under the
  player's story, so they're floor. **The parapets** round them are blocks up to story 3, solid.
- **The street** is open floor with no block: you look down two stories onto it, and the
  buildings' faces run down to it.
- **The bridge** across it is a block on story 2 alone (`0x0202`), its top the floor. Its north
  side has a **rail** (a block on story 3 alone, `0x0303`, hanging over the street). Its south
  side hasn't: step off it and you walk on air. **There's no falling**: a level blocks an edge
  like that, or makes it a trap.
- **The blue building** is 5 stories, entered through a **window**: a wall with two blocks, 1
  to 2 and 4 to 5 (`0x4052`), open on story 3. Its upper story is open floor with a block
  under it and one over it (`0x4152`), with wooden flats for both. A **door** leads out onto the
  terrace: on story 3, with its lintel up to story 5.
- **The terrace** (a grey roof) has the exit switch, and a **crate** that's a pushwall moving
  only its own story: push it and it slides off the roof it stood on, which stays.
- **A sign** hangs over the brick roofs on story 4: a tile with blocks 1 to 2 and 4 to 4.

### What's in it

- `game-info.yaml`: the level's `story` (3), `wall-height` (2), `sky` and street color.
- `mapdefs/flats.yaml`: `sides:` for floor index 3, the wood on the sides of the bridge, its
  rail and the building's upper story (a floor tile's block has no wall texture of its own).
- `mapdefs/triggers.yaml`: object 450, the crate's pushwall: `A_PushWall` with `"story"` as its
  fifth argument (`all`, `above` or `story`; game-info `pushwall-stories` sets it for a level).
- `graphics/RTSKY.png`: the dusk sky over a far skyline.
- `maps/MAP01.wad`: the level. Plane 3 holds each tile's blocks: the start story in bits 8-11
  and the stop in bits 0-3 (a plain number is a block from story 1), a second block's start in
  bits 12-15 and its stop in bits 4-7. The editor's Heights plane takes them typed as stories
  (`3-5`, `1-2,4-5`).

The level comes from an ASCII layout in `tools/make-rooftops-demo.ps1`; edit it and run it again:

```
powershell -ExecutionPolicy Bypass -File examples/tools/make-rooftops-demo.ps1
```

In game, `where` says what the tile you stand on and the one you face are on your story,
`story 1` drops you to the street (the roofs become walls), and `height 3-5` (cheats on) gives
the faced tile a block.

## Pits Demo (`mods/pits-demo`)

A level that replaces Floor 1 (Wolfenstein 3D only): a chasm two stories deep, crossed on
**story 3**.

```
PFWolf.exe --file pits-demo
```

It replaces Floor 1 like the Switch Demo does, so switch on only one of them at a time.

The walls with no block of their own run from the ground up to story 3 (`wall-height: 3`), so
they're solid on the player's story and go on down. Every floor you walk on is a floor tile with
a **block** under it (plane 3: `2`, stories 1 to 2, its top the floor). A **pit** is a floor
tile with no block: open down to the ground. You start in the hall; north of it:

- **The stone bridge** runs straight across the chasm to the door, and a passage behind it to
  the elevator. Its sides are grey stone (`sides:` on its floor index).
- **The west pit** goes down two stories to a stone floor (its floor index's texture, drawn on
  the ground).
- **The grate walkway** crosses it to the west wall: a block on story 2 alone (`0x0202`), with
  story 1 open under it. Its top is a grate whose see-through pixels show the floor color (a
  flat doesn't show what's under it), its sides are steel, and the ground under it is the pit's
  stone floor (`ground:`).
- **The east pit** has no floor texture, so its floor sky shows at its bottom: a sea of cloud.
- **Stone pillars** stand in both pits, from the ground to the ceiling.

**There's no falling**: things would walk across a pit at the player's story as if it were
floor. So each pit tile has a `PitEdge` marker (`blocktile: all`) that keeps everyone off it.

### What's in it

- `game-info.yaml`: the level's `story` (3), `wall-height` (3) and floor color.
- `mapdefs/flats.yaml`: the pits' floors (40, 41's `floor-skies:`), the grate (42), `sides:`
  for the bridge (1) and the grate, and `ground:` under the grate.
- `mapdefs/things.yaml` and `actordefs/pits-demo.yaml`: `PitEdge` (980), the pits' marker.
- `flats/PDGRATE.png`, `graphics/PDCLOUDS.png`: the grate and the clouds.
- `maps/MAP01.wad`: the level.

Everything is made by `tools/make-pits-demo.ps1`, the level from an ASCII layout; edit it and
run it again:

```
powershell -ExecutionPolicy Bypass -File examples/tools/make-pits-demo.ps1
```

In game, `where` says what the tile you stand on and the one you face are on your story, and
with cheats on `story 1` then `tp 30 17` puts you at the bottom of the west pit (the walkways
are walls there).

## Patch Demo (`mods/patch-demo`)

A hall that replaces Floor 1 (Wolfenstein 3D only), to show off **wall patches**: pictures
drawn over a wall's faces, their see-through pixels letting the wall show. One wall id can
carry any decoration, and a patch can be a switch the player uses.

```
PFWolf.exe --file patch-demo
```

It replaces Floor 1 like the Switch Demo does, so switch on only one of them at a time.

- **North wall:** the same brass plaque on grey stone, blue stone, wood and brick: one patch
  on four kinds of wall. Further along, an alarm lamp blinking (a patch whose picture is an
  animdefs animation) and two 2-story walls hung with banners (a 64x128 picture covers two
  stories).
- **South wall**, left to right:
  - cracks, just decoration;
  - a first aid cabinet: use it to take it off the wall, but only when you're hurt; at full
    health it stays where it is (`remove: true` with `A_GiveInventory("FirstAidKit")`);
  - a box of ammo on a shelf, taken the same way;
  - a button: pressed once, it stays in and drops a chalice at your feet (`to:` a patch with
    no switch of its own, and `A_SpawnItem("Chalice")`);
  - a lever: opens and closes the door to the exit (`to:` each other, `A_ToggleDoor` on the
    lever's tag, 1).
- **West wall:** the cracked wall next to where you start is a pushwall. Its cracks go with it
  into the secret room.

### What's in it

- `mapdefs/patches.yaml`: the patches, 1 to 10. Every field is in the
  [mapdefs reference](https://www.littleagames.com/pf-wolf/docs/latest/reference/mapdefs).
- `textures/`: the patch pictures, as PNGs with clear backgrounds (clear pixels are see-through).
- `animdefs/patch-demo.yaml`: the alarm lamp's two frames.
- `maps/MAP01.wad`: the level. **A wall's patch is the high byte of its plane 0 value**: wall
  id + patch id × 256. The game ignores a patch that isn't on a wall.

The pictures and the level are made by `tools/make-patch-demo.ps1` (the layout is an ASCII
drawing in it). Edit it and run it again:

```
powershell -ExecutionPolicy Bypass -File examples/tools/make-patch-demo.ps1
```

In the editor, the **Wall patches** layer (in the plane list) puts patches on walls without
changing the walls, and its palette lists the mapdefs patches. In game, `where` shows the patch
on the wall you face; with cheats on, `patch <0-255>` puts one on it.

## Destructible Demo (`mods/destructible-demo`)

A hall that replaces Floor 1 (Wolfenstein 3D only), to show off **walls that break**: shot out,
knifed open, cracked in stages, brought down by a lever or taken away by a floor trigger.

```
PFWolf.exe --file destructible-demo
```

It replaces Floor 1 like the other level demos, so switch on only one of them at a time.

- **North:** a row of glass panes. One bullet breaks a pane (`damage-types: [Bullet]`, no
  health), and the ammo behind them is yours.
- **West:** boards over a closet. The knife takes them down in a few blows (`[Melee]`, health
  20), and the first aid kit behind them drops to the floor (`spawn`). There's a chalice in the
  closet.
- **East:** a cracked wall. Shoot it or knife it: after 40 damage it cracks further (`to:` the next
  wall, which has 40 health of its own) and you've found the level's secret; after 40 more it
  crumbles (`animation`, solid until it's played) and leaves a heap of rubble. The crown's
  behind it.
- **South:** a lever. It brings down the stretch of three-story wall beside it (`A_BreakWall` on
  the lever's tag, 1). That wall lists no damage types, so nothing you shoot hurts it, but its
  block still says how it breaks: it crumbles and leaves an arch (`leaves: arch`). The bottom
  story goes and the two above it stay up.
- **Through the arch:** a corridor. Halfway down it, the floor trigger (`A_RemoveWall`, a walk
  trigger on tag 2) takes away the wall at its end at once, with no sound or effect, and opens
  the way to the elevator.

### What's in it

- `mapdefs/walls.yaml`: walls 70-78, with the `destructible:` blocks and the lever's switch.
  Every field is in the [mapdefs reference](https://www.littleagames.com/pf-wolf/docs/latest/reference/mapdefs).
  A wall's `damage-types` say what hurts it: a gun deals Bullet and the knife Melee (unless the
  weapon has a `weapon.damagetype` of its own), a missile its actordefs `damagetype`, a blast
  (A_Explode) Blast. With a `health`, hits add up until they reach it.
- `mapdefs/triggers.yaml`: the floor trigger, object 460.
- `animdefs/destructible-demo.yaml`: DWCRUMBLE, the crumble, played once.
- `actordefs/rubble.yaml`: DemoRubble, what a crumbled wall leaves on the floor.
- `textures/`, `sprites/DWRBA0.png`, `sounds/` (named in `sounds/sound-seq.yaml`): the art and
  sounds, all drawn and synthesized by the script below.
- `maps/MAP01.wad`: the level. The lever and the wall it brings down share tag 1 on the tag
  plane; the floor trigger and the wall it takes away share tag 2.

The art, sounds and level are made by `tools/make-destructible-demo.ps1` (the layout is an ASCII
drawing in it). Edit it and run it again:

```
powershell -ExecutionPolicy Bypass -File examples/tools/make-destructible-demo.ps1
```

With cheats on, `breakwall` breaks the wall you face as its block says, `removewall` takes it
away at once (`removewall arch` keeps a tall wall's upper stories), and in a script
`game.breakwall`, `game.removewall`, `game.wallhealth` and the `game.onwallbreak` hook do the
same. Switches and actor states can also run `A_DamageWall(damage[, "type"])`.

## Key Demo (`mods/key-demo`)

A small level that replaces Floor 1 (Wolfenstein 3D only) with two keys of its own, red and
blue, beside Wolf3D's gold and silver, and doors that need more than one key: two particular
ones, any two, or all four.

```
PFWolf.exe --file key-demo
```

It replaces Floor 1 like the other level demos, so switch on only one of them at a time.

You start in a hall with the red key and the gold key lying in it, and three doors:

- **West:** any two of the four keys. The two in the hall open it, and the blue key is inside.
- **East:** the red key and the blue key, both. Try it short of one and it says which: each
  key's own locked message. The silver key is inside.
- **North:** all four keys, to the exit room and its elevator switch.

The keys aren't used up, so the same ones open every door. The status bar shows all four, in a
2×2 block where Wolf3D's has one column, and on the automap each door has a color of its own.

### What's in it

- `actordefs/keys.yaml`: `RedKey` and `BlueKey`. A key is any class descended from `Key`
  (pfwolf-pk3's `actordefs/native.yaml`); carrying one is what opens a door that names it. Each
  is the gold key's sprite drawn through a color translation, so it needs no sprites, with its
  pickup and locked messages (`key.lockedmessage`, and `key.switchlockedmessage` for a locked
  switch), and its status bar picture and slot (`key.statusbarpic`, `key.statusbarslot`).
- `mapdefs/doors.yaml`: doors 80-82. In place of one `lock:` item, each has `locks:`, the items
  it needs: all of them, or `locks-needed` of them (any). A door can have a `lock-message` of its
  own (the any-two and all-four doors do). Without one, a door that needs all its keys shows the
  missing key's message, and one that needs only some a plain locked message. Every door field
  is in the [mapdefs reference](https://www.littleagames.com/pf-wolf/docs/latest/reference/mapdefs).
  A wall's or patch's `switch:` block takes the same `lock:`, `locks:` and `locks-needed`, and
  `takes-key: true` to use the keys up as it's thrown.
- `mapdefs/things.yaml`: objects 500 (the red key) and 501 (the blue key). Gold and silver are
  Wolf3D's own 43 and 44.
- `translations.yaml`: `red-key` and `blue-key`, the gold key's sprite desaturated and tinted,
  keeping its shading.
- `statusbar.yaml`: the key slots as two rows and two columns (`rows`, `column-spacing`), with
  the weapon moved right to make room. Gold and silver keep slots 0 and 1.
- `graphics/redkey.png`, `graphics/bluekey.png`: the keys' status bar pictures.
- `language/en-us.yaml`: the pickup and locked messages.
- `game-info.yaml`: turns messages over the view on, so pickups and locked doors say what they
  need.
- `maps/MAP01.wad`: the level.

The status bar pictures and the level are made by `tools/make-key-demo.ps1` (the layout is an
ASCII drawing in it, and the pictures are drawn pixel by pixel). Edit it and run it again:

```
powershell -ExecutionPolicy Bypass -File examples/tools/make-key-demo.ps1
```

In game, with cheats on, `give RedKey` (or any key class) hands you a key, and `give keys`
every one there is.

## Hub Demo (`mods/hub-demo`)

A hub level that replaces Floor 1 (Wolfenstein 3D only), with three ways out to three levels of
its own. Each of those levels comes back to the hub, and the hub is just as you left it.

```
PFWolf.exe --file hub-demo
```

It replaces Floor 1 like the other level demos, so switch on only one of them at a time.

You start in **The Crossroads**, a hall with three ways out:

- **West:** an elevator to **The Cellblock**: a corridor of cells, the blue emblem in the last one.
- **East:** an elevator to **The Armory**: guards and dogs, the green emblem among the racks.
- **North:** through the door, a glowing violet pool. Step onto it for **The Chapel**: a nave of
  columns, the red emblem at its far end.

Each level's own elevator takes you back to the hub, where you come out the way you went in:
inside the elevator you took, or beside the pool. There's no tally between them. Bring all three
emblems to the **vault** south of the hall. Its door won't open short of one, and it says which
one you still need. Inside are a crown, a chest and the elevator that wins the game.

Everything in the hub's cluster is kept as it was left. Come back to the hub and its doors are as
you left them. Go back into a level you've been in and you're where you left it (at its
elevator, if you finished it), with its enemies still dead. Keys are dropped as you change level;
the emblems aren't.

### What's in it

- `game-info.yaml`: the hub's cluster, 7, with `hub: true` (each level in it is kept as it's
  left, and left without the tally), and the four levels in it. MAP01, the hub, has no `next`
  (`next: !remove`), so its vault elevator wins the game. The other three each have `next: MAP01`
  and a `next-entrance` (`west`, `east`, `north`): the hub's player start they come back to.
  Every field is in the
  [game-info reference](https://www.littleagames.com/pf-wolf/docs/latest/reference/game-info).
- `mapdefs/walls.yaml`: the hub's elevator levers, walls 50-53. Each is a switch whose action is
  `A_ChangeMap("HUB1")` (or `HUB2`): the level ends and that map comes up, with no tally. Each
  lever switches to its other half and back, both running the same action, so it flips each time
  you use it.
- `mapdefs/triggers.yaml`: the pool, object 610, a walk-over trigger running
  `A_ChangeMap("HUB3")`. It has `repeat: true`. A trigger that goes off once is cleared from the
  map, and since the hub is kept, the pool would be gone when you came back.
- `mapdefs/player.yaml`: the hub's entrance starts, objects 600-602, each with an `entrance:`
  name. One is used only when the hub is entered by that entrance, and then it wins over where
  you left the hub. A new game starts on the hub's ordinary start (Wolf3D's 19).
- `mapdefs/doors.yaml`: the vault door, 80, with `locks:` naming the three emblems.
- `mapdefs/things.yaml`: objects 620-622, the emblems.
- `actordefs/hub-demo.yaml`: the emblems (`CustomInventory` with `inventory.interhubamount: 1`,
  so a level change leaves you yours; a key's is 0) and the pool, `HubTeleportPool`. A lock
  needn't be a `Key`: any item a door's `locks:` names opens it, and the item's
  `key.lockedmessage` is what the door says while it's missing. Each emblem is the crown's
  sprite in a color of its own, with a light of the same color.
- `translations.yaml`: the emblems' and the pool's colors.
- `scripts/hub-demo.lua`: a word as a new game starts on the hub, and where each way out goes
  as you step towards it (each one's floor has a tag, 1-3, on the tag plane).
- `language/en-us.yaml`: the messages.
- `maps/MAP01.wad`, `HUB1.wad`, `HUB2.wad`, `HUB3.wad`: the levels. A new level is any name
  game-info lists (`maps/NAME.wad`).

The levels are made by `tools/make-hub-demo.ps1`, from the ASCII layouts in it. Edit them and
run it again:

```
powershell -ExecutionPolicy Bypass -File examples/tools/make-hub-demo.ps1
```

### Making a hub of your own

- Put the hub and its levels in one cluster with `hub: true`. Moving to another cluster forgets
  the kept levels, so a level outside it starts afresh each time.
- A way out of the hub is a switch or a walk-over trigger running
  `A_ChangeMap("MAP", ["keep-position"], ["entrance"])`. A trigger needs `repeat: true` to
  be there when you come back.
- A way back is an ordinary exit (`A_Exit`) with `next:` the hub, or another `A_ChangeMap`.
- The entrance (`next-entrance`, or A_ChangeMap's word after the map) picks the player start
  with that `entrance:` on the level you go to, on a kept level too. With none, a kept level puts
  you back where you left it.
- With cheats on, `map HUB2` warps there, and `doors` lists the doors and what opens them. From
  a script, `game.trigger(0, "A_ChangeMap", "HUB2")` changes the map as a switch would.

## Standalone Demo (`mods/standalone-demo`)

A tiny game of its own that **needs no other game's files**: no WL6, SOD or any other data
files, and none of Wolfenstein 3D's definitions. Everything it has is in the mod (all original,
generated by a script), apart from the menus and language strings every game shares in
pfwolf.pk3.

```
PFWolf.exe --file standalone-demo
```

Dropping the mod on PFWolf.exe works too, and so does a game folder holding only PFWolf and
pfwolf.pk3. You start in an airlock; through the door is a lamp-lit hall with energy cells and
medkits, and beyond the next door the vault, whose switch ends the game.

The editor opens it the same way: pick the PFWolf folder, add the mod and load with "By the data
files or mods" (or start it as `PFWolf.Editor.exe <PFWolf folder> <mod folder>`). Play (F5)
runs it with `--game standalone-demo`.

To start a game of your own, the editor's **New mod…** makes a pk3: a stand-alone game (ready to
play: a copy of this demo's art, sounds, definitions and MAP01 under your game's name and id, with
its own `gamepack-info.yaml`, `modinfo.yaml` and `game-info.yaml`, and its own copy of Wolf3D's
palette, `palettes/wolfpal.pal`, to change in the palette browser) or a mod of one of PFWolf's
games (just its `modinfo.yaml`). The editor carries its copy of this folder, so regenerate the
demo before building the editor when its files change. The editor saves levels, palettes and texts straight into a pk3,
keeping the version before each save as `NAME.pk3.bak`.

### What makes it a game of its own

- `gamepack-info.yaml` at the mod's root adds a game, built on `standalone`:

  ```yaml
  standalone-demo:
    title: Standalone Demo
    base-pack: standalone
  ```

  `standalone` (in pfwolf.pk3's `gamepacks/gamepack-info.yaml`) has no data files and no
  definitions, only a default palette. A mod can't change the games pfwolf.pk3 lists, only add
  its own. A game built on `wolf3d` instead would play Wolf3D's data files under its own name.
- With no `--game`, a mod on the command line that adds a game runs that game; `--game` picks one
  when several do. A mod that adds games loads only in them, and it gets its own settings, saves
  and screenshots folder (`%APPDATA%\PFWolf\standalone-demo`).
- Its files load in its own pack's folders, which start empty: no `actordefs/wolf3d`,
  `mapdefs/wolf3d` or `gamepacks/wolf3d` files, and none of Wolf3D's player sprites (pfwolf.pk3
  keeps those in `sprites/wolf3d/`). Only what's shared
  comes along: `actordefs/native.yaml` (Inventory, Ammo, Health, Weapon...), `language/`,
  `sounds/sound-seq.yaml` (whose Wolf3D sound names the mod points at its own sounds) and the
  menus in `menudefs/`.

### What's in it

- `game-info.yaml`: the whole of it (a standalone game has none to start from): the episode and
  its one level, the skill, the signon screen and title loop, the high scores (`pic: ""`, its
  own fonts, its own default table) and `music: { menu: "" }` for no music.
- `actordefs/player.yaml`: the `Player` class's properties, the blaster, energy cells, a medkit
  and a lamp that lights the room.
- `mapdefs/map.yaml`: walls 1-4 (stone, panels, the exit switch and the switch thrown), doors 90
  and 91, the floor codes, the player starts and things 23-25.
- `fonts.yaml`, `colors.yaml`, `intermission.yaml`: its fonts (sheets in `graphics/`), its menu
  and automap colors, and its level-end and victory screens.
- `graphics/`: the title, signon screen and font sheets, and the pictures the shared menus and
  the engine draw by name, which Wolf3D's VGAGRAPH would give: `c_cursor1`/`2` (the menu cursor),
  `c_selected`/`c_notselected`, `c_diskloading1`/`2` (without them the Loading/Saving box is just
  its text), and the headings `c_options`, `c_control`,
  `c_customize`, `c_loadgame`, `c_savegame`, `c_fxtitle` and `c_mouselback`.
- `textures/`, `sprites/`, `sounds/` and `maps/MAP01.wad`: the walls, the blaster and pickups,
  the sounds (with `sounds/sound-seq.yaml` naming them) and the level.

Everything but the YAML files is made by `tools/make-standalone-demo.ps1`; edit it and run it
again:

```
powershell -ExecutionPolicy Bypass -File examples/tools/make-standalone-demo.ps1
```

Things a standalone game can't change yet: the shared menus themselves (mods can't carry
`menudefs/`), and the "DEMO" sprite (`DEMOA0`) drawn while a demo plays, which it can only give
as `sprites/DEMOA0.png`.

## Fireball Demo (`mods/fireball-demo`)

A short gauntlet that replaces Floor 1 (Wolfenstein 3D only): walls that spit fireballs. The
traps are actor and map definitions, a level and a Lua script of fireball patterns; the engine
gives any actor the actions they use.

```
PFWolf.exe --file fireball-demo
```

It replaces Floor 1 like the other level demos, so switch on only one of them at a time.

Work north from the start to the exit. The trap shooters sit inside eagle walls and fire out
of their faces once they see you:

- **The pattern hall,** where you start, shows the script's patterns: the skeleton in the
  middle sprays a two-armed spiral while you're within 4 tiles, the walls either side sweep
  their fire back and forth across the hall, and the wall by the start launches homing
  fireballs that steer after you for a while, then fly straight on.
- **The fire lanes:** four walls fire straight across the passage every second and a half.
- **The bone room:** with you within 4 tiles, the pile of bones in the middle throws a ring
  of eight fireballs every way, each ring turned a little from the last (a Lua script). The
  fireballs burn the two guards beside it too.
- **The corridor:** a wall at its west end fires along it. The switch at its east end, where
  you come in, turns it off and on.
- **The passage north:** a wall either side fires at you, two at a time and now and then a third.
- **The exit room:** the north wall fans five at a time across you.

### What's in it

- `actordefs/fireball-traps.yaml`: `Fireball`, a glowing projectile (Fake Hitler's flame)
  that bursts on whatever it hits and, with the `HURTMONSTERS` flag, hurts enemies as well as
  you. Then the traps: `WallFireball` (straight out), `WallFireballFan`, `WallFireballAimed`,
  `SwitchedWallFireball` (its `Active` and `Inactive` states are for the switch),
  `WallFireballSweep`, `WallFireballHoming`, `FireballRing` and `FireballSpiral`, with
  `HomingFireball` and the slower `SpiralFireball` (both `parent: Fireball`). The wall ones are plain actors drawn as nothing (`TNT1`); they wait with
  `A_JumpIfInSight` and fire with `A_SpawnProjectile` (`relative` to their facing, or `aim`).
  The aimed one uses `A_Jump` for its odd third shot. The actions are described in
  pfwolf-pk3's `actordefs/wolf3d/projectiles.yaml`. The ring and the
  spiral wait with `A_JumpIfPlayerWithin`. The patterns are actions of the mod's own script:
- `scripts/fireball-patterns.lua`, in Lua (see [Scripting](#scripting) below):
  `A_FireRing(projectile, count, turn)` (the bone room), `A_FireSpiral(projectile, step, arms)`,
  `A_FireBurst(projectile, count, spread)` (the exit room's, centred on you),
  `A_Sweep(projectile, arc, step)`, and `A_Home(turn, frames)`, which `HomingFireball` runs
  on itself each frame to steer. Its hooks show a message as a level starts and make the piles
  erupt every 12 seconds. Each keeps what it must remember between calls (how far a
  spiral has turned, which way a sweep is going) in the actor's `temp1`..`temp3`, so saved
  games keep it.
- `mapdefs/things.yaml`: objects 510-534, the wall traps, each facing east, north, west and
  south. They have `in-wall: true`, so they're placed on wall tiles, and fire out of the face
  their facing points out of. 526 is the ring and 535 the spiral, on open floor.
- `mapdefs/walls.yaml`: walls 50 and 51, the switch (a toggle: `A_Deactivate` /
  `A_Activate` on tag 1).
- `game-info.yaml`: dims the level a little, so the fireballs' light shows.
- `maps/MAP01.wad`: the level, built by `tools/make-fireball-demo-map.ps1` from an ASCII
  layout:

  ```
  powershell -ExecutionPolicy Bypass -File examples/tools/make-fireball-demo-map.ps1
  ```

### Scripting

A mod (or pfwolf.pk3) can carry Lua scripts: `scripts/*.lua`, in any subfolders. They all run
when the game starts, pfwolf.pk3's first, then each mod's in load order; a mod's script of the
same file name replaces the one before. Each global function a script defines whose name
starts with `A_` or `T_` becomes an action (or think) that actordefs states call like a
built-in one:

```lua
function A_FireRing(self, projectile, count, turn) ... end
```

```yaml
action: A_FireRing("Fireball", 8, 22)
```

`self` is the actor running the state; the rest are the state's arguments (numbers arrive as
numbers). A built-in action of the same name wins, and the script's is ignored with a warning.

What a script can use:

| | |
| --- | --- |
| Actor fields | `name`, `x`, `y` (in tiles; a tile's middle is n + 0.5), `tilex`, `tiley`, `angle` (degrees, 0 east, 90 north: the way it faces, or a projectile flies), `health`, `speed`, `state`, `tag`, `inwall`, `removed`, `isplayer`, `alerted` (a living enemy that's after someone), `shootable` (alive and can be hurt), `vehicle` (the class of what a player is riding, nil on foot), `shooter` (who fired a projectile), `temp1`..`temp3` |
| Fields it can set | `temp1`..`temp3` (whole numbers, kept in saved games), `angle` (an enemy turns on the spot to the nearest of the eight ways, and sees that way; one between two tiles, or waiting at a door, keeps the way it's walking), `speed` |
| Actor methods | `jump(state)`, `spawnprojectile(class[, angle[, "relative"\|"absolute"\|"aim"]])` (returns the projectile), `spawn(class)`, `playsound(sound[, positional])`, `property(key)`, `hasflag(flag)`, `distanceto(other)` (tiles), `angleto(other)`, `cansee(player[, tiles])`, `canhear()` (its area is joined to a player's by open doors), `alert()` (sets an enemy off after the players as if it had seen them; true if it did), `nearestplayer()`, `move(dx, dy)` (tiles, at most 4 either way; returns how far it went: a player as walking, stopped by walls; a living monster only up to 3/8 tile off its walk, as a shove; a dead one freely), `damage(amount[, attacker])` (hurts an enemy or player, as that attacker's doing if one's given), `remove()` |
| `game` | `random()` (0-255), `random(n)` (1 to n), `random(m, n)`, `players()`, `actors([class])` (every actor, or those of a class, in the order they think), `tagged(tag[, class])` (the actors with that tag on the map's tag plane, as switches find them), `taggedtiles(tag)` (the tiles with it, each `{x, y}`: tagged doors and walls), `tag(x, y)` (a tile's tag, 0 for none), `floor(x, y)` (the texture on a tile's floor, nil where no flat is), `trigger(tag, action, ...)` (below), `time()`, `tics()`, `map()`, `skill()`, `message(text[, style])` |
| Hooks | `game.onlevel(function(reason, map) ... end)` and `game.ontick(function(tics) ... end)` (below) |
| Lua | the basic, `string`, `table`, `math` and `bit32` libraries, and `print` (to the console) |

`game.trigger(tag, action, ...)` runs a switch action on a tag, as a switch with that tag
would: `game.trigger(3, "A_OpenDoor", "hold")`, or the whole call as walls.yaml has it,
`game.trigger(3, 'A_OpenDoor("hold")')`. It returns whether the action did anything. The
actions are the switch actions in the docs'
[Actions reference](https://www.littleagames.com/pf-wolf/docs/latest/reference/actions) (doors,
`A_MoveWall`, `A_SetWall`, `A_ChangeTexture`, `A_Activate`/`A_Deactivate`, light zones,
`A_Message`, `A_Exit`...). It acts as if the first player had used the switch (their facing is
`A_MoveWall`'s direction when none is given). A script has no switch tile of its own, so
`A_ChangeTexture` changes only the tagged tiles, and the actions that work on the switch's own
tile (`A_PushWall`, `A_Vend`, `A_SmartSwitch`, `A_FloorSelect`, `A_Teleport`) aren't allowed.

Hooks are functions the game calls itself, not from a state. Add them when the script loads
(at its top level); each mod's run, in load order:

- `game.onlevel(fn)`: as each level starts, once it's built and the players are on it, before
  its first tic: `fn(reason, map)`. `reason` is `"new"` (entered afresh, including a demo),
  `"returned"` (a hub level come back to, as it was left), `"restarted"` (again after dying) or
  `"loaded"` (a saved game loaded, or a network game joined). Only the loading machine sees
  `"loaded"`, so it mustn't change the game; it's for rebuilding anything the script keeps in
  Lua variables. The last level's messages are gone by then, so a `game.message` shown here (or
  in `game.onspawn`) is up as play starts.
- `game.ontick(fn)`: each frame the world moves (not while it's paused), after the actors:
  `fn(tics)`, the tics going by (70 a second; usually 1 or 2). `game.time()` is the level's
  time as they began.

A hook that errors three times is switched off. The demo's script uses both: a word for the
player as a level starts, and an eruption of fireballs from the bone pile and the skeleton every 12
seconds, worked out from `game.time()` alone so that nothing needs saving.

So that demos, network games and saved games come out the same everywhere, a script works only
from what's on the actors and the game's own random numbers: there's no `math.random`, nothing
reaching outside the game (`io`, `os`, `require`, `dofile`, `load`), and Lua variables aren't
saved. Keep anything a saved game should remember in `temp1`..`temp3`. A script that errors is
reported on the console with its file and line (and at startup, on the signon screen); one that
runs over a million instructions in one call is stopped.

In the editor, **Resources → Scripts…** (F12) lists the scripts the game runs, in that order,
with the actions each gives and the actordefs states that call them, its hooks, and what's wrong
with it, checked as you type: whether it compiles (the game leaves out one that doesn't), and
anything the game's scripts haven't got (`math.random`, `io`, `require`...). It's colored as Lua,
and offers what can come next as you type, with each one's signature and what it does: after
`game.` the game's functions, after `actor:` an actor's methods and after `actor.` its fields, the
library functions after `string.`, `math.` and the rest, Lua's own names and the actions there
are as a word is typed, and in strings the game's names (actor classes for `spawnprojectile("`,
switch actions for `game.trigger(tag, "`, states for `jump("`...). Ctrl+Space asks for it
anywhere; Enter, Tab or `(` takes the one picked. Rest the pointer on a name for what it is: the
game's functions, an actor's methods and fields, Lua's, an action (the line it's defined on and
what calls it), or a class, state or switch action in a string. F12 or Ctrl+click on an action
goes to its definition: the one the game runs, which is the last script to define it, in
whichever script that is (a function of the script's own goes to its line); Alt+Left goes back.
The other way, each action's callers in the list beside the script are links that open that
actor class in the Definitions window, at the state's frame that calls it; Shift+F12 on an
action in the script lists them by the caret.
Changes not saved stay with each script while another's shown. A script can be
changed and saved back into its mod, or a new one made (New…, Ctrl+N); pfwolf.pk3's go into a
mod picked, in their place. The game runs scripts as it starts, so Play (F5) to try one.

In the console, `scripts` lists the scripts that loaded, any that didn't and why, and the
actions they give. With cheats on, `lua <code>` runs Lua in the scripts' state, with `me` as
the player: `lua print(me.health, me:nearestplayer())`. Use 'single quotes' for strings there.

## Moody Lights (`mods/moody-lights`)

Darkens every level (Wolfenstein 3D only) and lets the light decorations light the rooms
around them, each in its own color. It's all data: no maps, no pictures, two YAML files.

```
PFWolf.exe --file moody-lights
```

- `game-info.yaml`: `default-map` shading for every level: the light drops to 64 (of 255)
  and fades to black from 3 tiles out to 18. A map can still set its own shading.
- `actordefs/moody-lights.yaml`: `light.*` properties added to the base game's lights.
  Mod YAML merges into the base actors key by key, so naming an actor and its `properties`
  is enough; sprites and states stay as they were. Inherited lights come along too
  (`CeilingLight2`, `Chandelier2`, `TallFloorLamp`, the switch demo's `SwitchLight`).

  | Actor | Light |
  | --- | --- |
  | `CeilingLight` | warm white, steady |
  | `Chandelier` | amber, flickering gently like candles |
  | `FloorLamp` | soft yellow |
  | `RedCeilingLight` | red, pulsing slowly like a warning light |
  | `BareLightBulb` | pale, stuttering now and then; its sprite is also made `bright` |

Your weapon's muzzle flashes light the dark too. To try other values without restarting,
use `light 0-255` and `fog` in the console (cheats on), and `lights` to list each light.

## Holster Demo (`mods/holster-demo`)

Changing weapons puts the one in hand away and brings the next one up, as in Doom, instead of
swapping them at once. It's one YAML file adding two states to Wolfenstein 3D's four weapons.

```
PFWolf.exe --file holster-demo
```

- `actordefs/holster-demo.yaml`: a `Deselect` and a `Select` state for the knife, pistol,
  machine gun and gatling gun, each a one-tic frame of the weapon's Ready picture that loops.
  `A_Lower` in Deselect takes the weapon down a step each tic, and once it's off the view the
  next weapon comes in on its Select state, where `A_Raise` brings it up and then goes to
  Ready. The step is 6 of 96 when left out (16 tics each way); the knife's is 12 and the
  gatling gun's 4, so one is quick to draw and the other heavy. The second knife and the blue
  guns, built on those four, get the states too, with their own pictures (they'd inherit their
  parents', and go down as the plain weapon).

While a weapon goes down or comes up, fire does nothing and another change waits until it's
up. A weapon without the two states still changes at once, so a mod can give them to some
weapons and not others. A new level or a loaded game starts with the weapon up. Both actions
are in the [actions reference](https://www.littleagames.com/pf-wolf/docs/latest/reference/actions).

## Bob Demo (`mods/bob-demo`)

Each weapon bobs its own way as you walk: Doom's swing, Planet Strike's spring and ZDoom's other
bob styles, one weapon each. It's YAML only.

```
PFWolf.exe --file bob-demo
```

- `game-info.yaml`: `setting-defaults` turns Weapon Bob on. If you've switched it off yourself in
  Game Options, that choice still wins: switch it back on, or type `weaponbob default`.
- `actordefs/bob-demo.yaml`: `weapon.bobstyle`, and `weapon.bobrangex`, `bobrangey` and
  `bobspeed` (how far across, how far down and how fast, times the usual), on each weapon.

  | Weapon | Bob |
  | --- | --- |
  | `Knife` | `inversealpha`: a quick V |
  | `Pistol` | `normal`: Doom's round U, lowest in the middle of the swing |
  | `MachineGun` | `smooth`: a gentler U |
  | `GatlingGun` | `inversesmooth`: a gentle arch, heavy (half as wide, half again as deep, slower) |
  | `Knife2` | `alpha`: a pointed arch |
  | `BluePistol` | `inverse`: a round arch, lowest at the sides |
  | `BlueAK47` | `spring`: Planet Strike's up and down, springing further |
  | `BlueGatlingGun` | `normal`, twice as wide at half the pace |

The last four are the weapons built on the first four. They'd inherit their parents' bobs, so
each gets its own. To try them, turn cheats on and `give` them in the console (`give BluePistol`).

A swing is as wide as you're fast, full at a walk, and holds still while the weapon fires.
`none` keeps a weapon still. A weapon without `weapon.bobstyle` bobs as the player's **Bob Side
to Side** setting says: Doom's `normal` when it's on, `spring` when it's off.

## Faction Demo (`mods/faction-demo`)

A level that replaces Floor 1 (Wolfenstein 3D only) where it isn't just you against everyone:
a squad follows you, prisoners you free join it, and in the hall ahead the axis and a third
side, the mutants, are already fighting each other. It's YAML, a level and a small script.

```
PFWolf.exe --file faction-demo
```

It replaces Floor 1 like the other level demos, so switch on only one of them at a time.

- **The start room:** your squad, two guards drawn in your green. Once they've seen you they
  go about with you: they walk after you when you get more than 3 tiles away, stand by when
  you stop (never in a doorway), step aside when you walk into them (so does anyone standing
  about who isn't against you), and fight whatever they see. Your shots pass
  them by, and they're not in the kill count.
- **The cell block:** four prisoners, drawn grey. Face one and press use: they turn green,
  join your squad and follow you.
- **The hall:** guards and SS (the axis) at the west end, red mutants at the east. Open the
  door and they're at it, each side going after the other, and you and your squad, whoever is
  nearest in sight. What one side's shots and rockets hit, the other side pays for; enemies
  killed by others still count toward your kill ratio, but only your own kills score.
- **The exit room,** past the hall.

On the automap your side shows in cyan, and your followers always show.

### What's in it

- `factions.yaml`: the sides, laid over the base game's (`allies`, the player's side, and
  `axis`, every enemy): `prisoners`, neutral to everyone but counting the allies as allies
  (so they're out of the kill total and the squad leaves them be), drawn `grayscale`; and
  `mutants`, hostile to everyone, drawn `mutants-red`.
- `translations.yaml`: `mutants-red`, a desaturated recolor (each pixel's lightness picks a
  shade of red), so the mutants' green clothes can't be taken for your allies.
- `actordefs/faction-demo.yaml`: `SquadGuard` (`faction: allies`, `monster.follow: true`) and
  `Prisoner` (`faction: prisoners`, with a `Use` state running
  `A_SetFaction("allies", "follow")` and the script's `A_Freed`).
- `mapdefs/things.yaml`: objects 540 (the squad), 541 (a prisoner) and 545, a mutant put on
  the mutants' side by the thing itself (`faction: mutants`), so Wolf3D's own mutants elsewhere
  stay axis.
- `scripts/faction-demo.lua`: a hint as the level starts, and `A_Freed`'s thanks.
- `game-info.yaml`: turns messages over the view on, for those.
- `maps/MAP01.wad`: the level, built by `tools/make-faction-demo-map.ps1` from an ASCII layout:

  ```
  powershell -ExecutionPolicy Bypass -File examples/tools/make-faction-demo-map.ps1
  ```

### Factions and color translations

Every actor is on a side, a faction. The rules are in the manual's
[Factions](https://www.littleagames.com/pf-wolf/docs/latest/manual/factions); in short:

- An actor's faction is a map thing's `faction:` (mapdefs `things`), else its class's
  `faction` property, else the game pack's `player-faction` (for a player) or
  `monster-faction` (for an enemy). What it throws, or turns into, is on its side.
- A faction treats another as `hostile` (goes after it on sight), `neutral` (leaves it be
  until hurt by it) or `ally` (never goes after it; its shots pass it by): its `relations:`
  entry for it, else its `default:`, else the file's `default-relation`. Its own members are
  always allies. Relations go one way: for two sides to be allies, both say so.
- Enemies only act in rooms joined to yours by open doors, as they always have, so sides
  meeting out of your reach don't fight until you get there.
- `A_SetFaction("allies"[, "follow"])` changes an actor's side (the kill total follows), and
  `A_Follow` / `A_Follow("off")` start and stop it following you. Scripts can set
  `actor.faction` and `actor.follows`. An actor with a `Use` state goes to it when you face it
  and press use.
- In the console, `factions` lists the sides, how each treats the others, and who's on each;
  with cheats on, `setfaction <faction> [class]` moves the nearest enemy (or a class) over.

A translation recolors a sprite as it's drawn, so one set of sprites can come in several colors.
The rules are in the
[translations reference](https://www.littleagames.com/pf-wolf/docs/latest/reference/translations)
and the manual's [Sprite colors](https://www.littleagames.com/pf-wolf/docs/latest/manual/sprite-colors):

- Each is a list of ZDoom-style ranges: `"207:223=101:111"` (palette indices onto others),
  `"96:111=[255,0,0]:[64,0,0]"` (onto a gradient) or `"1:254=%[0,0,0]:[2,0,0]"` (desaturated,
  by each pixel's lightness, so it works on any sprite).
- An actor is drawn through a map thing's `translation:`, else its class's `translation`
  property (or a script's `actor.translation`), else for an enemy its faction's `translation`
  (or `class-translations`, one per class, since each sprite wears its own colors), else for a
  player their color.
- Playing with others, everyone picks a color in the lobby (game-info `player-colors`).
- In the console, `translations` lists them; with cheats on, `settranslation <name|none> [class]`
  and `playercolor <name|none> [n]` try them out.

## Medic Demo (`mods/medic-demo`)

A level that replaces Floor 1 (Wolfenstein 3D only) where medics bring their fallen comrades
back to life, as DOOM's Arch-Vile does: one fights like the guard it's built on, but when a
corpse of its own side lies close by, it stops to heal it, and the corpse gets up again. It's
YAML, a level and a small script.

```
PFWolf.exe --file medic-demo
```

It replaces Floor 1 like the other level demos, so switch on only one of them at a time.

- **The start room:** your squad, two guards in your green, and a medic of your own in a
  paler green. They follow you about (as in the Faction Demo); your medic brings back a
  squadmate who falls, so keep it alive.
- **The guard post:** four guards, and a medic in a white coat behind them. Kill a guard and
  the medic heals the guard back up, glowing green, a few seconds later. Take the medic out first.
- **The ward:** eight guards round the field surgeon, in a red gown, who brings back one to
  three at a time from four tiles away.
- **The exit room,** past the ward.

The first time each kind of medic heals someone, a message says so.

### What's in it

- `actordefs/medic-demo.yaml`: `Medic` (a `Guard` whose `Spawn` and `Chase` states think
  `T_ReviveStand` and `T_ReviveChase`, with a `Heal` state running `A_Revive` and `A_Resume`),
  `SquadMedic` (a `Medic` on the allies' side, following you), `SquadGuard`, and `Surgeon` (an
  `Officer` built the same way, with `monster.revive.count: [1, 3]` and
  `monster.revive.radius: 4`).
- `factions.yaml`: no new sides, just how each side's medics are drawn (`class-translations`).
- `translations.yaml`: `medic-white`, `allies-medic` and `surgeon-red`.
- `mapdefs/things.yaml`: objects 550 (a medic), 551 (your medic), 552 (one of your squad) and
  553 (the surgeon).
- `scripts/medic-demo.lua`: a hint as the level starts, and `A_MedicHint`, which the `Heal`
  states run, saying who's healing the first time.
- `game-info.yaml`: turns messages over the view on, and dims the level a little so a medic's
  glow as it heals (its `Heal` state's `light:`) shows.
- `maps/MAP01.wad`: the level, built by `tools/make-medic-demo-map.ps1` from an ASCII layout:

  ```
  powershell -ExecutionPolicy Bypass -File examples/tools/make-medic-demo-map.ps1
  ```

### Reviving

Any `Monster` class can revive; nothing about it is tied to the demo's medics:

- `think: T_ReviveChase` in place of `T_Chase` (and `T_ReviveStand` in place of `T_Stand`, to
  heal while it isn't fighting) has it look for a corpse first: one of its own side, or of a
  side its side counts as an ally (`factions.yaml`), that it can see within
  `monster.revive.radius` tiles (default 2; fractions are fine). Finding one, it goes to its
  `Heal` state (`monster.revive.state` names another; with none, it revives on the spot).
- `A_Revive` brings back `monster.revive.count` corpses, nearest first, and plays its
  `revivesound`. The count is one at a time by default; `[1, 3]` or `"1-3"` makes it a random
  number in that range each time. `A_Revive("1-3", 4)` gives a count and radius of its own.
- `A_Resume` ends the `Heal` state: back to the fight it's in, or to standing.
- The revived get up by playing their `Death` frames backwards (a class's own `Raise` state
  replaces that), with full health, and join their reviver's fight. They come off the kill
  count until killed again, drop their items again, but score nothing the second time.
- No one rises from a doorway, or with someone alive (or you) standing on the corpse. Classes
  with `flags: [NOREVIVE]` never come back; every boss in the base games has it.

## Footsteps Demo (`mods/footsteps-demo`)

Footsteps as you walk, each floor sounding its own: a Lua script, a few sounds and a hall
(replacing Floor 1, Wolfenstein 3D only) to try them in. The engine adds nothing for it but
`game.floor(x, y)`, so a mod can change any of it.

```
PFWolf.exe --file footsteps-demo
```

It replaces Floor 1 like the other level demos, so switch on only one of them at a time.

Walk east down the hall: plain stone floor (no flat, so the default step), then packed dirt,
then metal grating over a dark pit, and the elevator at the far end. Your steps change as you
cross from one to the next. Run and they come quicker.

### What's in it

- `scripts/footsteps.lua`: the footsteps. Each tick (`game.ontick`) it sees how far each
  player has come and, every `stride` tiles (2.5), plays a step: the sound the `floors` list
  gives the texture under them (`game.floor`), else the default `sound`. Everything is in its
  `footsteps` table:

  ```lua
  footsteps = {
    enabled = true,
    sound = "footsteps/default",       -- a floor not listed, or no flat
    floors = { FSDIRT = "footsteps/dirt", FSGRATE = "footsteps/metal" },
    stride = 2.5,                      -- tiles between steps
    mintics = 12,                      -- the fewest tics between two steps
  }
  ```

  A mod of your own can carry the script and change the table, or leave this mod switched on
  and change it from a script of its own, loaded after this one:
  `footsteps.floors.MYGRATE = "footsteps/metal"`. `footsteps.play(player, sound, floor)` plays
  each step; replace it to do more with one.
- `sounds/`: the steps, two of each (`FSSTEP1`/`2` stone, `FSDIRT1`/`2`, `FSMETAL1`/`2`), and
  `sounds/sound-seq.yaml` naming them: `footsteps/default`, `footsteps/dirt` and
  `footsteps/metal`, each a random pick of its two so the steps don't all sound alike.
- `flats/FSDIRT.png`, `flats/FSGRATE.png` and `mapdefs/flats.yaml`: the two floors, flat
  indices 10 and 11.
- `maps/MAP01.wad`: the level. A tile's floor is the low byte of its flat plane (plane 2) value.

The sounds (made from noise and sine waves), the floors and the level are all made by
`tools/make-footsteps-demo.ps1`. Edit it and run it again:

```
powershell -ExecutionPolicy Bypass -File examples/tools/make-footsteps-demo.ps1
```

In game, `where` shows the floor you're on; with cheats on, `lua print(game.floor(me.tilex, me.tiley))`
shows what the script sees, and `flat <floor> <ceiling>` changes the one you stand on.

## Movement Demo (`mods/movement-demo`)

Floors that change how you move, all in a Lua script: ice you slide on, mud that slows you,
conveyor belts and wind that carry you, and boost pads that kick you on your way. Guards skid on
the ice, and bodies slide on it and ride the belts. A level (replacing Floor 1, Wolfenstein 3D
only) has a room of each. The engine adds nothing for it but `actor:move(dx, dy)`.

```
PFWolf.exe --file movement-demo
```

It replaces Floor 1 like the other level demos, so switch on only one of them at a time.

From the start: north is the ice rink, three guards facing away from you, pillars to slide round
and a cross out in the middle (shoot a guard on the run and watch it slide). West is the mud pit,
food and a clip in the thick of it. East is the conveyor hall, its north lane running east and its
south lane west, a guard on the belt; kill it and its body rides to the end. Past the hall, the wind
tunnel blows you back as you head north to the exit. South of the start is the ice runway: step
onto the red boost pads and you're sent flying down it to the crown at the far end.

### What's in it

- `scripts/movement.lua`: the movement. Each tick (`game.ontick`) it sees how far each player
  and monster has moved by itself, keeps some of the way it was going, and moves it the rest of
  the way with `actor:move`, which stops at walls. Everything is in its `movement` table:

  ```lua
  movement = {
    floors = {                          -- by floor texture
      MVICE = { slip = 0.97 },          -- the speed kept each tic (0 is normal floor)
      MVMUD = { scale = 0.45 },         -- how far your own steps take you
      MVBOOST = { slip = 0.97, kick = { 10, 0 } },  -- a shove east, tiles a second
    },
    tags = {                            -- by tag (the tag plane), which wins over the floor
      [2] = { carry = { 2 * 70 / 64, 0 } },   -- carried east, tiles a second
      [3] = { carry = { -2 * 70 / 64, 0 } },
      [4] = { carry = { 0, 3.5 } },           -- the wind, blowing south
    },
  }
  ```

  A `kick` that's a number shoves the way the actor faces. Switches `players`, `riders`,
  `monsters` and `bodies` say who's moved. `movement.surfacefor(actor)` finds the surface under
  an actor, and `movement.onbump(actor, speed)` is told when one runs into something fast (the
  demo's thuds); replace either to do more. A mod of your own can carry the script and put its
  own floors and tags in the table, or leave this mod switched on and change the table from a
  script loaded after it.
- `game-info.yaml`: the belts' scrollers (tags 2 and 3), 2 texels a tic, the speed the script
  carries you.
- `flats/` and `mapdefs/flats.yaml`: the ice, mud, belts (east and west), vents and boost pads,
  flat indices 10 to 15.
- `maps/MAP01.wad`: the level. Tag 2 is the east lane, 3 the west lane, 4 the wind tunnel.

Living monsters walk from one tile's middle to the next, so `actor:move` only lets one go 3/8
tile off its way: on ice it skids where it turns or stops, but it doesn't glide, and mud doesn't
slow it for long. Bodies slide freely. Speeds aren't saved: after a load you start standing still.

The floors and the level are made by `tools/make-movement-demo.ps1`. Edit it and run it again:

```
powershell -ExecutionPolicy Bypass -File examples/tools/make-movement-demo.ps1
```

## Puzzles Demo (`mods/puzzles-demo`)

Puzzles (mini-games) as Lua scripts, meant to be copied into your own mods, and a hall of
terminals (replacing Floor 1, Wolfenstein 3D only) to try them on. A puzzle opens over the view
in the game's menu window, takes the player's controls until it ends, and its end ("success",
"fail", "cancel" or a result of its own) throws its switch, runs its fail actions, or goes to
`game.onpuzzle`. None of it is in the engine: each puzzle is one script.

```
PFWolf.exe --file puzzles-demo
```

It replaces Floor 1 like the other level demos, so switch on only one of them at a time. With
cheats on, the console's `puzzle <name>` opens any of them anywhere (`puzzle` alone lists them).

You start at the west end of a long hall. Along both walls are terminals (a red screen), each
beside a locked closet; use one to work its puzzle, and win to open the closet (the screen goes
green). Esc backs out with nothing lost (the next Esc opens the menu), and the level stops
while you work.

| Terminal | Puzzle | Controls | In the closet |
| --- | --- | --- | --- |
| North 1 | **Timing needle**: press as the needle crosses green; red shorts it | use | a machine gun. A fail sounds the alarm: the guards in the barracks (south, at the east end) come for you, and it shocks you |
| North 2 | **Keypad**: the code's on the note on the wall by the start | number keys, or arrows and use | a chest |
| North 3 | **Pipe flow**: turn the pieces to lay a path before the coolant comes (BioShock's hacking) | arrows, use turns, fire opens the valve | a cross |
| North 4 | **Safe dial**: turn to each number (it clicks) and set it | left/right, use | a crown |
| North 5 | **Lockpick**: find the sweet spot, then hold use to turn | left/right, hold use | first aid. Two fails and it breaks for good |
| North 6 | **Wires**: cut the wire that runs to the red terminal | up/down, use | an extra life. The auto-hack tool by the start throws it with no puzzle |
| South 1 | **Sequence**: repeat the lamps, one more each round | arrows or 1-4 | a prisoner: freed, he's on your side and follows you |
| South 2 | **Lights out**: light every switch; each flips its neighbors too | arrows, use | a chalice |
| South 3 | **Sliding picture**: slide the tiles back into a castle | arrows | a chain gun |
| South 4 | **Frequency**: line your wave up with the signal | arrows, or the mouse | food |
| South 5 | **Power routing**: power for one system only: the vault, the medbay or the armory | up/down, use | a chest, if you pick the vault |

### What's in it

- `scripts/*.lua`: a puzzle each (`needle`, `keypad`, `pipes`, `safedial`, `lockpick`,
  `wires`, `sequence`, `lightsout`, `sliding`, `frequency`, `power`), each made with
  `game.puzzle(name, { start, tick, draw, ... })`. Its `start` sets the puzzle up in `pz.state`
  (with `game.random`, so every machine and demo gets the same); its `tick` reads the player's
  presses (`input.pressed.use`, `input.digit`...) and returns `"success"` or `"fail"` to end it;
  its `draw` draws it with `game.drawrect`, `game.drawline`, `game.drawtext` and
  `game.drawpic`'s cut-outs. The comment at the top of each says what its words do:
  `A_Puzzle("needle", "hits=4", "misses=1")`, or `puzzle-args: { hits: 4 }` on a switch. Copy
  the ones you want into your own mod's `scripts`.
- `scripts/results.lua`: a message for each end, and power routing's choice: its result is the
  system's name, which a switch can't act on, so the script does (`game.trigger` on the
  station's tag: the vault's door, or an item from the medbay or armory).
- `scripts/notes.lua`: using the note (tag 50) shows `texts/PZNOTE.txt` with `game.showtext`
  (`game.onuse`).
- `mapdefs/walls.yaml`: the terminals, walls 64 to 74: switches with `puzzle:`, each opening
  its closet's gold-locked door (on its tag) as it's won, and `fail:`, `retry:`, `tries:`,
  `broken:` and `skip-item:` where they're used; 75 the green screen, 76 the broken one, 77 the
  note.
- `actordefs/puzzles.yaml` and `mapdefs/things.yaml`: the auto-hack tool (590), an item a
  switch's `skip-item` uses up.
- `textures/`, `graphics/PZSLIDE.png` (the sliding picture), `sprites/PZHKA0.png` and
  `maps/MAP01.wad`: made by `tools/make-puzzles-demo.ps1`. Edit it and run it again:

  ```
  powershell -ExecutionPolicy Bypass -File examples/tools/make-puzzles-demo.ps1
  ```

A tutorial, [Your first puzzle](../docs/manual/tutorials/first-puzzle.md), writes a small one
from scratch.

### On a switch

A switch (a wall's or a patch's, in `mapdefs`) with a `puzzle:` opens it when used, and only a
win throws the switch: its `to`, sound and `actions` (and any keys it takes). Each other result
has its own actions, and a failed one can be locked out for a while or broken for good:

```yaml
walls:
  '70':
    North: TERMINAL
    South: TERMINAL
    East: TERMINAL
    West: TERMINAL
    switch:
      to: 71
      puzzle: needle
      puzzle-args: { hits: 4, reds: 3 }
      actions:                    # won
        - A_OpenDoor("hold")
        - A_SetFaction("allies")  # the tagged turret fights for you now
      fail:
        - A_Alarm                 # every enemy the players' areas reach hears it
        - A_HurtPlayer(10)
      cancel: []                  # backed out of (Esc): nothing, as here
      retry: 350                  # tics before it can be tried again after a fail
      retry-message: "The panel is still sparking."
      tries: 3                    # fails before it breaks for good...
      broken: 72                  # ...and becomes this wall (none: it just never works again)
      skip-item: AutoHackTool     # carried, it throws the switch with no puzzle, used up
```

Like every switch action, they act on whatever shares the switch tile's tag. A switch's fails
and lockout are kept in a saved game. `A_Puzzle("needle")` in a switch's `actions:`, a mapdefs
trigger or an actor's state opens the puzzle too, but then only `game.onpuzzle` hears how it
went.

### With others, and in demos

With others, everyone's machine runs every puzzle from that player's controls, so it comes out
the same everywhere. The level doesn't stop for one player (`pause` does nothing there), they
can be shot while they work, and the others see a line saying so ("Alice is hacking": the
puzzle's `verb`). Someone joining mid-game is sent the open puzzles as they stand.

### Saving

An open puzzle goes into a saved game (and to someone joining mid-game) with its `pz.state` and
`pz.args`, and carries on where it was after loading; its `start` doesn't run again. Keep
`pz.state` to plain data: true and false, numbers, strings and tables of them. A function or an
actor in it can't be kept: the console says which key, the game's saved without the puzzle, and
(with others) it closes, as backed out of, when someone joins. Keep what you'd put there as
names or numbers instead, and look the actor up again (`pz.player` is always there).

A demo keeps only some controls, so in one a puzzle reads the walk and turn as up/down and
left/right, use and fire, and the slot keys 1 to 4 as digits; Esc can't back out there.

The panel's look (frame, colors, fonts) is game-info's `puzzle-panel`.

## Grate Doors Demo (`mods/grate-doors-demo`)

Wolfenstein 3D's plain doors become barred gates (every level, Wolfenstein 3D only). Shut, you
see the room behind one through its bars, and the guards in it see you. It's YAML and two
pictures, no level of its own.

```
PFWolf.exe --file grate-doors-demo
```

- `textures/GRATE1.png`, `textures/GRATE2.png`: the gates, drawn on a clear background. A door
  whose pictures have clear pixels is a see-through door; there's no setting for it.
- `mapdefs/doors.yaml`: doors 90 and 91 (the plain doors) with the gates in place of
  `DOOR1_1`/`DOOR1_2`.

A guard behind a shut gate can see you, comes for you and opens it, but can't shoot you
through it, and you can't shoot it: shots stop at a see-through door unless its doors.yaml
entry says `shoot-through: true`. Projectiles stop at any shut door. Sounds still only carry
through an open one.

The pictures are made by `tools/make-grate-doors-demo.ps1`. Edit it and run it again:

```
powershell -ExecutionPolicy Bypass -File examples/tools/make-grate-doors-demo.ps1
```

## Boat Demo (`mods/boat-demo`)

A river level that replaces Floor 1 (Wolfenstein 3D only), to show off **vehicles** and
**mounted guns**: a boat to ride past the guard posts on the banks, and a machine-gun nest to man
at the far end. It's YAML, a level, a small script and the art and sounds a script makes.

```
PFWolf.exe --file boat-demo
```

It replaces Floor 1 like the other level demos, so switch on only one of them at a time.

- **The pier,** where you start. The boat's moored beside it: face it and press use to climb in.
  Riding, forward and back are the throttle (the meter along the bottom of the status bar) and
  turning steers; the boat carries you the way you face, with the current sliding by under you.
- **The river** runs east past four guard posts on islands, two each side, who shoot at you as
  you pass. The boat stops at docks (the plank floors); alongside one, press use to step off,
  and the boat stays where you left it. Each post has a dock, with ammo or a first aid kit up
  the bank. On foot, the river's off limits: the boat's the only way across.
- **The landing** at the east end, and behind the sandbags the **gun nest**, looking over a yard
  of guards and SS. Face it from behind and press use to man it: you turn but don't move, the
  gun needs no ammo, and the sandbags take half of every hit. Use again to step off behind it.
  The yard's enemies will come round through the door beside it too.
- **The exit room,** past the yard.

### What's in it

- `actordefs/boat-demo.yaml`:
  - `Boat`, whose `Use` state runs `A_Board("sound", "message")`: the boat goes and you're on its
    tile, riding it. `vehicle.maxspeed`, `vehicle.accel` and `vehicle.brake` (global units a
    tic, 65536 a tile) are how fast it goes and how quickly forward and back change that;
    `vehicle.exitmessage`, `vehicle.exitsound` and `vehicle.noexit` (use with no dock beside
    you) are what getting off says, and `vehicle.dockmessage` the hint kept up while a dock is
    beside you.
  - `Dock` (`docktile: true`) and `KeepOut` (`blocktile: all`): markers that are never placed
    themselves, only mark their tiles as the map's read. The boat can't go onto a dock, and gets
    you off onto one; no one walks onto a keep-out tile, enemy or player, so the guards don't
    wade after you and you don't swim (riding the boat isn't walking). `blocktile: players`
    would keep out only the player, `monsters` only enemies.
  - `GunNest`, with a `usemessage`, whose `Use` state runs `A_Mount("NestGun", "sound")`, and
    `NestGun`, a gatling gun (`parent: GatlingGun`) with `weapon.mounted: true`,
    `weapon.mountdamage: 50` (the share of a hit you take while on it), `weapon.mountnoroom` and
    no ammo used. A mounted gun is only ever held while manning it, and its use message isn't
    shown while you're on it.
- `mapdefs/things.yaml`: objects 800-803 (the dock and keep-out markers, the boat, the nest).
- `mapdefs/flats.yaml`: the river and the docks (flat indices 20 and 21).
- `scripts/boat-demo.lua`: the word as the level starts (`game.onlevel`).
- `statusbar.yaml`: a `power-meter` along the bottom of the status bar's level, score and lives
  box (Wolf3D's has none), which shows the throttle while you ride.
- `game-info.yaml`: the level's sky and grass color, the river's current (a `scrollers` entry for
  its tag, 1, sliding its floor east), and messages over the view on.
- `actordefs/boat-demo.yaml`'s `NestGun` keeps the gatling gun's fire but has its own `Ready`,
  `Fire` and `Hold` states, showing Midnight Assault's nest gun in your hands (`BDMG`), and the
  boat's `Spawn` frames rock it on the water.
- `flats/`, `graphics/BDSKY.png`, `sprites/` (the boat rocking, the nest and its gun) and
  `sounds/` (the motor, the dock, the gun swinging round and its fire, named in
  `sounds/sound-seq.yaml`).
- `maps/MAP01.wad`: the level. Every river tile carries the keep-out marker on the object plane,
  the water flat and tag 1; every tile of bank next to the water is a dock. The boat's own tile
  is a plank mooring: a tile holds one thing, so it can't also keep you out once the boat's gone.

Everything but the YAML and the script is made by `tools/make-boat-demo.ps1` (the layout is an
ASCII drawing in it). The boat, the nest and its gun, the docks, the river-valley sky and all
the sounds but the dock's thud are **Midnight Assault's**, copied out of its
`midnight-assault.pk3`. The river is drawn, because Midnight Assault's water is all night water.
Edit it and run it again, giving it the pk3 if it isn't where the script looks:

```
powershell -ExecutionPolicy Bypass -File examples/tools/make-boat-demo.ps1 [-MidnightAssault <path to midnight-assault.pk3>]
```

The newer generators share `tools/example-mod-tools.ps1`, which writes the levels, pictures and
sounds. With cheats on, `lua print(me.vehicle)` shows what you're riding, and `where` the floor,
tag and things under you.

## Vehicles Demo (`mods/vehicles-demo`)

A motor pool level that replaces Floor 1 (Wolfenstein 3D only), to show off **vehicles on land**:
a quick jeep and a slow, heavy tank with a cannon, to drive through a courtyard of guards and
into a bunker, and a mech that walks there instead. It's YAML, a level and the art and sounds a script makes; no code.

```
PFWolf.exe --file vehicles-demo
```

It replaces Floor 1 like the other level demos, so switch on only one of them at a time.

- **The motor pool,** where you start beside the jeep, with the tank and the mech parked further down.
  Face one and press use to get in. In the jeep and the tank, forward is the throttle; back brakes, and once you've
  stopped it reverses; with neither held you coast to a stop. Driving into a wall stops you dead.
  Use facing a door opens it; use anywhere else gets you out, at the side if there's room.
- **The jeep** is quick, and you keep your own gun, but you take most of a hit and it only
  knocks a guard down if you're going fast.
- **The tank** is slow, but its cannon is in your hands while you're in it (fire for a shell
  that bursts where it lands, a second and a half to load the next), you take a quarter of every
  hit, and anything it runs into at speed is crushed. Get out and your own gun's back.
- **The mech** walks as you do: it goes where you press at once, strafes, and stops when you let
  go, faster with run held. You look out from up in its cockpit and feel each footfall, its two
  guns never run dry, you take two fifths of every hit, and at a run it treads down what's in its
  way, forwards, backwards or sideways. Killed in it, you leave its wreck behind.
- **The courtyard,** out under the sky past the motor pool's door: guards and dogs among oil
  drums. **The bunker** beyond it: SS and an officer, and the way down to the exit.

### What's in it

- `actordefs/vehicles-demo.yaml`:
  - `Jeep` and `Tank`, whose `Use` states run `A_Board("sound", "message")`, as the Boat Demo's
    boat. Besides `vehicle.maxspeed`, `vehicle.accel` and `vehicle.brake`: `vehicle.reverse`
    (the top speed backwards), `vehicle.drag` (how fast it slows with neither held),
    `vehicle.exitanywhere: true` (get out onto any open tile beside it, no docks needed),
    `vehicle.damagetaken` (the share of a hit you take inside), and `vehicle.crushdamage`,
    `vehicle.crushspeed` and `vehicle.crushsound` (running enemies down). The tank's
    `vehicle.weapon: TankCannon` is in your hands while you ride, and you can't change it.
  - `Mech`, the same but for `vehicle.movement: walk`: no accel, brake or drag, just
    `vehicle.maxspeed`, `vehicle.reverse` and `vehicle.strafespeed` (all at a run; half that
    without), `vehicle.eyeheight`, how high you look out from, and `vehicle.eyebob`, how far the
    view dips as each
    foot lands (Options → Game Options → Vehicle View Bob switches that off). Its
    `RideSee` state is its
    steps: `A_ActiveSound` for the footfall, and `A_Quake(7, 7, "own")`, which only its rider
    feels. In multiplayer, `RideMissile` is how the others see it fire standing still, and
    `RideSeeMissile` firing as it walks. It's Wolf3D's Mecha Hitler made over (`VDMC`: an armoured
    hood for a head, repainted), so it's seen from the front only, and its footfall is his, from
    the full game's data.
    `MechWreck` is what's left.
  - `MechGuns`, in your hands while you walk it: the game's own chaingun twice, with no art of
    their own. The left one is a **weapon layer** (`A_Overlay`), turned round and drawn off to the
    left, and fires between the right one's shots.
  - `TankCannon`, the cannon (`weapon.mounted: true`, so it's never kept, and no ammo), firing
    `TankShell`: Midnight Assault's shell (`VDSH`, seen from its 8 sides, and its blast) with
    Wolf3D's own smoke trail, an `A_Quake` and an `A_Explode` burst.
- `mapdefs/things.yaml`: objects 940 (the jeep), 941 (the tank) and 942 (the mech).
- `mapdefs/flats.yaml`: concrete and a beamed ceiling indoors, tarmac under the sky outdoors.
- `statusbar.yaml`: a `power-meter` along the bottom of the status bar showing the throttle,
  forward or in reverse.
- `game-info.yaml`: the sky, and messages over the view on.
- `flats/`, `graphics/` (the sky and the cannon's status bar picture), `sprites/` (the jeep, the
  tank, the cannon in your hands and its shell, the mech) and `sounds/` (both engines, the cannon, the
  shell's blast, the crunch and the door), named in `sounds/sound-seq.yaml`.
- `maps/MAP01.wad`: the level.

Everything but the YAML is made by `tools/make-vehicles-demo.ps1` (the layout is an ASCII drawing
in it). The tank, its shell, the floors, ceiling and day sky, and the tank's engine, gun and
blast are **Midnight Assault's**, copied out of its `midnight-assault.pk3`; it has no jeep or
cannon seen from inside, so those and the other sounds are drawn and made. The mech is made over
from the sprites in the full game's `VSWAP.WL6`. Edit it and run it again, giving it the pk3 and
the VSWAP if they aren't where the script looks:

```
powershell -ExecutionPolicy Bypass -File examples/tools/make-vehicles-demo.ps1 [-MidnightAssault <path to midnight-assault.pk3>] [-Vswap <path to VSWAP.WL6>]
```

## Weather Demo (`mods/weather-demo`)

Three short levels that replace Floors 1 to 3 (Wolfenstein 3D only), each with its own
**weather**: rain, snow that comes and goes, and falling ash, with roofs, arches and doorways it
doesn't reach. It's YAML and the levels and pictures a script makes; no code.

```
PFWolf.exe --file weather-demo
```

It replaces Floor 1 like the other level demos (and Floors 2 and 3 too), so switch on only one
of them at a time.

- **Floor 1, Night Storm:** a castle courtyard in heavy rain, dark and foggy. You start in the
  gatehouse, under its roof, looking out at it. Rain doesn't fall on the porch along the north
  side (roofed, with lamps), in the gallery behind the colonnade's arches, under the arches
  themselves, in the doorways, or in the elevator room. Look up (`pitch 20` in the console) to
  see the porch's roof and the arches against the sky.
- **Floor 2, Snow Squalls:** a farm at dusk in the mod's own `squalls`: snow blown hard from the
  west that thickens and thins as you play, now and then stopping altogether. You start in the
  barn, open to the yard on its east side.
- **Floor 3, Ashfall:** a burned-out village with ash drifting down (the mod's own `ash`), under
  a sky red with smoke. The fires still burning light the broken walls orange through the haze.
  The chapel by the exit still has its roof.

### What's in it

- `game-info.yaml`:
  - `weather-types`: the mod's two kinds. Each is `rain` (streaks) or `snow` (flakes): how many
    (`count`), how fast they fall and the wind blows them (`fall-speed`, `wind-x`, `wind-y`, in
    texels a tic), `gust` and `gust-tics` (the wind rising and falling), `size` and `drift` (a
    flake's size and sway), `length` (a streak's) and `splashes` (rain), `color` and `distance`.
    `vary` makes the amount change as the level's played (End of Destiny's variable weather):
    every `vary-every` seconds, a `vary-chance` it starts to thicken or thin by `vary-rate` of
    `count` a second.
  - `maps`: each level's `weather` (a built-in kind, `rain`, `heavy-rain`, `snow` or `blizzard`,
    or one of the mod's), its `sky`, `floor-color` and `shading` (light and fog), and Floor 1's
    `wall-height` of 2 stories.
- `actordefs/weather-demo.yaml`: `PorchLamp`, a ceiling light that lights the porch, and
  `Bonfire`, a fire with a flickering orange light (the `light.*` properties) whose flames are
  drawn bright.
- `mapdefs/things.yaml`: objects 810 (the lamp) and 811 (the fire).
- `graphics/`: the three skies. `sprites/WDFRA0.png`, `WDFRB0.png`: the fire's two frames.
- `sprites/GLMPA0.png`: the ceiling light, replacing the game's own. It's the same lamp without
  the grey pool of light the original draws on the floor under it. The porch's lamps hang on
  story 2 (plane 6) under its 2-story roof, and that pool would float in the air one story up.
  The lamp's own light (`light.*`) lights the floor instead.
- `maps/MAP01.wad` to `MAP03.wad`: the levels. A roofed tile is one with a **ceiling flat** (the
  high byte of its flat plane, plane 2, value): rain and snow never fall under one, even a
  see-through one. An arch (an open tile with a height on plane 3) covers its tile too.

Everything but the YAML and `sprites/GLMPA0.png` is made by `tools/make-weather-demo.ps1` (the
layouts are ASCII drawings in it). Edit it and run it again:

```
powershell -ExecutionPolicy Bypass -File examples/tools/make-weather-demo.ps1
```

With cheats on, `weather <name|none>` changes the weather until the level's left (try `weather
blizzard` on Floor 1), and `fog` and `light` the shading.

## Secrets Demo (`mods/secrets-demo`)

A level that replaces Floor 1 (Wolfenstein 3D only) full of secrets: **pushwalls**, a switch that
slides **several walls at once**, the **floor codes** that make guards wait in ambush and an
elevator go to the secret level, and a script that says "Secret 2 of 5" as each is found. It's
YAML, two levels and a small script.

```
PFWolf.exe --file secrets-demo
```

It replaces Floor 1 like the other level demos, so switch on only one of them at a time.

- **The hall,** where you start. On its north wall, a lever beside four blue stone walls: throw it
  and the four slide back together, opening the vault behind them.
- **The gallery,** west through the door. Three blue walls along its north side are pushwalls,
  each with treasure behind it. Push them one after another, quickly: they all slide at once.
  And the dark nook in the gallery's west wall is a secret too, just for stepping into it (a
  floor trigger), with an extra life for finding it.
- **The guard room,** east of the hall. Six guards stand with their backs to the door. The three
  at the back are on the **ambush** floor code: fire a shot and the three at the front turn and
  come for you, while those three don't stir until they see you.
- **The secret elevator,** behind the guard room's north wall (one stone there is a pushwall).
  Its room's floor is the **secret-exit** code, so its switch takes you to Floor 10, the mod's
  bonus room, instead of Floor 2. Its elevator goes on to Floor 2.
- **The exit,** up the corridor behind the hall's north door.

### What's in it

- `maps/MAP01.wad`: the level. A pushwall is a wall with object 98 on its tile (pfwolf-pk3's
  `mapdefs/wolf3d/triggers.yaml`: `A_PushWall`, counted as a secret). The floor codes on plane 0
  are pfwolf-pk3's `mapdefs/wolf3d/floors.yaml`: areas from 107 (area n is 107 + n), `ambush:
  106` (the guard deaf until it sees you, its tile then taking a neighbouring area's code) and
  `secret-exit: 107` (standing on it, the elevator switch goes to the level's `secret-next` in
  game-info). A mod's `floors.yaml` can change them, for every level it plays.
- `maps/MAP10.wad`: the bonus room, Floor 10, where Floor 1's `secret-next` goes.
- `mapdefs/walls.yaml`: the vault lever, wall 140, whose switch runs `A_MoveWall("north",
  "world/pushwall")`: every wall sharing its tag (1, on the tag plane) moves together, the lever
  itself left where it is. Thrown, it becomes wall 141 (the lever up), which has no switch.
- `mapdefs/triggers.yaml`: object 840, the nook's floor trigger: `activation: walk`, `secret:
  true`, and its action `A_SpawnItem("ExtraLife")`.
- `scripts/secrets-demo.lua`: `game.onsecret`, called for every secret found (pushwalls and
  secret triggers alike), saying how many have been found and how many the level has
  (`game.stat("secret")`, the game's own count, which saved games keep).
- `game-info.yaml`: turns messages over the view on, for the script's.

The levels are made by `tools/make-secrets-demo.ps1` (ASCII layouts). Edit it and run it again:

```
powershell -ExecutionPolicy Bypass -File examples/tools/make-secrets-demo.ps1
```

The level's tally shows how many secrets you found. With cheats on, `tag` shows the tag of the
tile you face, and `lua game.trigger(1, 'A_MoveWall', 'north')` slides the
vault walls from the console (a script has no switch tile, so the lever slides with them).

## Arsenal Demo (`mods/arsenal-demo`)

Five new weapons for Wolfenstein 3D, all data: a **shotgun** fed from a tube and reloaded a shell
at a time, **grenades** you cook before you throw, a **scoped rifle**, a **silenced pistol** and a
**bazooka**. And a range to try them on, replacing Floor 1. It's YAML, with Midnight Assault's
pictures and sounds and a level that a script puts together.

```
PFWolf.exe --file arsenal-demo
```

It replaces Floor 1 like the other level demos, so switch on only one of them at a time. The
weapons themselves work on every level: with cheats on, `give Shotgun`, `give HandGrenade`,
`give ScopedRifle`, `give SilencedPistol` or `give Bazooka`.

- **The armory,** where you start: the weapons laid out in a row with their ammo behind them, the
  bazooka and its rockets beside you. Their keys are 7 (shotgun), 8 (the bazooka, and 8 again
  for the grenades), 9 (rifle) and 0 (silenced pistol).
- **The shotgun** fires seven pellets in a spread. It holds six shells in its tube: when the tube
  runs dry, or you press **R** (reload) with room in it, it loads a shell at a time, and firing
  cuts the reload short once there's a shell in.
- **The grenades:** hold fire to cook the throw, let go to throw it; the longer you held it, the
  harder and further it goes. It arcs, bounces off walls and goes off after a couple of seconds,
  hurting everything near it, you too if you're close. The meter along the bottom of the status
  bar fills as it cooks, green, then yellow, then red.
- **The rifle:** hold **Z** (zoom) to look through the scope, up to four times closer, turning
  slower; let go to stay zoomed, hold it again to zoom out. Zoomed in, its shot hits far harder.
- **The silenced pistol** uses the pistol's clips, and its shots alert no one.
- **The bazooka** holds one rocket at a time and reloads after every shot. The rocket trails
  smoke and blows up on whatever it hits, shaking the view and hurting everything near it, you
  too if you're close.
- **The range,** north: SS at the far end for the rifle, a knot of guards in the middle for a
  grenade or a rocket. **Close quarters,** west: dogs and guards among pillars, for the shotgun. **The
  barracks,** east: guards facing the walls, for the silenced pistol. The exit is off the range.

### What's in it

- `actordefs/arsenal.yaml`, the weapons, ammo and the grenade (every action is in the docs'
  [Actions reference](https://www.littleagames.com/pf-wolf/docs/latest/reference/actions)):
  - `Shotgun`: `A_FirePellets(count, spread, min, max)`, and `weapon.magazine: ShotgunTube`, an
    `Ammo` holding 6 whose rounds the shots come out of. A weapon with a magazine goes to its
    `Reload` state when it's empty or on a press of reload; there `A_Reload(1, "ReloadLoop")`
    loads one shell and goes round again while there's room and shells left.
  - `HandGrenade`: its `Cook` state's `A_HoldCharge("Cook", 100)` keeps coming back while fire's
    held, cooking the throw; `A_FireMissile("ThrownGrenade", 2, "power")` throws as hard as it
    was cooked. `ThrownGrenade` has `z`, `zspeed`, `gravity` and `zfloor` (it arcs and comes to
    rest on the floor), thinks `A_Missile(10, 20, "bounce")` (off walls at half speed, its
    `bouncesound`, one of three at random), and when its Spawn frames run out, its Death state's
    `A_Explode(40, 110, 2, "hurtplayer", "falloff")` blows up; `A_JumpIfOnFloor("LowDeath")`
    picks the lower blast for one that's come to rest (the mod's own action, in its Lua below).
  - `ScopedRifle`: `weapon.zoom` (4 times), `weapon.zoompic` (the scope picture, over the whole
    screen), `weapon.zoomsound`, `weapon.zoomturn`, and a `ZoomFire` state it fires zoomed in:
    `A_FireBullet(90, 160)` against `Fire`'s `A_FireBullet(25, 50)` from the hip.
  - `SilencedPistol`: `weapon.silent: true`, and `A_FireBullet(15, 40, "silent")`.
  - `Bazooka`: `weapon.magazine: BazookaTube`, an `Ammo` holding 1, so it goes to `Reload` after
    every shot; `A_FireMissile("BazookaRocket")`. `BazookaRocket` leaves the base game's `Smoke`
    behind it (`A_SpawnThing`), hits for `A_Missile(30, 60)`, then `A_Quake` and
    `A_Explode(60, 160, 2, "hurtplayer", "falloff")`.
  - Each has a `weapon.slot` (the bazooka shares 8 with the grenades: the slot's key goes from
    one to the other), a `weapon.selectionorder` (lower is better), an `inventory.icon` for the
    status bar and a `tag` (its name).
- `scripts/arsenal.lua`: `A_JumpIfOnFloor("State")`, an action in Lua (the engine hasn't got
  it): the state when the grenade's `z` is down at its `zfloor`.
- `mapdefs/things.yaml`: objects 860-868, the weapons and their ammo, for any level to place.
- `sprites/`: the view frames (`ARSG`/`ARSR` shotgun, `ARGV`/`ARGT` grenade, `ARRV`/`ARRF`/`ARRB`
  rifle, `ARPV`/`ARPF` pistol, `ARBZ`/`ARBR` bazooka: 64x64, drawn at the bottom of the view),
  the pickups, the grenade in flight and its blasts (`ARGN`), and the rocket from its 8 sides and
  its blast (`ARRK`). `graphics/`: the five status bar icons (48x24, on the bar's blue: the bar
  draws an icon over the last one) and the scope (`ARSCOPE`, 320x200, clear in the middle).
  `sounds/`, named in `sounds/sound-seq.yaml`.
- `statusbar.yaml`: a `power-meter` along the bottom of the level, score and lives box (Wolf3D's
  status bar has none), its `levels` changing its color as the power rises, and `box-fill: bar`
  putting the bar's own picture back as it shrinks.
- `game-info.yaml`: messages over the view on, for the pickups'.
- `maps/MAP01.wad`: the range.

The pictures and sounds are **Midnight Assault's**: `tools/make-arsenal-demo.ps1` copies them
out of its `midnight-assault.pk3` under this mod's own names (`Copy-MAPicture`, `Save-MAIcon` and
`Copy-MAFile` in `tools/example-mod-tools.ps1`), its BMPs turned into PNGs, and the game snaps
their colors to Wolf3D's palette as it loads them. The scope picture is moved up 20 rows to sit
over the middle of Wolf3D's view, which has a status bar under it. The silenced pistol is Midnight
Assault's .45 without its muzzle-flash frame, and its quiet shot is the one sound the script
makes. The script also builds the level. Edit it and run it again, giving it the pk3 if it isn't
where the script looks:

```
powershell -ExecutionPolicy Bypass -File examples/tools/make-arsenal-demo.ps1 [-MidnightAssault <path to midnight-assault.pk3>]
```

Midnight Assault draws its weapons for a view with no status bar, so in Wolf3D's shorter view
they look smaller than the game's own (the shotgun at rest shows little more than its tip).

Wolf3D's status bar has no room for the shotgun's loaded shells (a status bar `clip` part shows
them where there's one), so the tube's count doesn't show; the ammo number is the shells,
grenades or rounds carried.

## Mission Demo (`mods/mission-demo`)

A timed mission that replaces Floor 1, and a locked exit on Floor 2 (Wolfenstein 3D only), with **level objectives** and a
**HUD drawn by a Lua script**: steal the documents, wreck the radios, kill the officers if you
can, and get out before reinforcements arrive. It's YAML, a level and a script.

```
PFWolf.exe --file mission-demo
```

It replaces Floors 1 and 2, so switch on only one of the level demos at a time.

- **The HUD,** drawn over the view by the script: the objectives at the bottom left (ticked off
  green as each is done), the time left at the top right (red in the last 30 seconds), and a
  compass at the bottom right: an arrow toward the exit and how many tiles away it is.
- **Objective markers** over the view (through walls, or at its edge the way to turn) and on the
  automap: each radio still working, each officer still alive, the documents, and once the exit
  will go, the exit. Options → Game Options → Objective Markers turns them off.
- **The comms room,** west: two radio sets in its far wall. Shoot (or knife) each until it's
  wrecked.
- **The office,** east: the documents on the desk, and an officer.
- **The yard,** north: the other officer, and the exit off its east side. The elevator won't go
  until you have the documents and both radios are wrecked; the officers are optional.
- **Four minutes.** When they're up you don't die: SS come in at three spots in the yard and
  head straight for you.
- At the level's end, the tally says how the mission went, and in the console, `objectives`
  lists them.
- **Floor 2, The Transmitter:** a short level about a **locked exit**. The elevator switch, north,
  needs the gold key (in the room east) and uses it up, and the exit waits for the transmitter
  (the west room's far wall) to be wrecked. Try the elevator before the transmitter's down and
  the exit is refused, but the switch stays as it was and the key stays with you: shoot the
  transmitter and the same switch takes you out.

### What's in it

- `game-info.yaml`:
  - `objectives`: `documents`, `radios` and `officers`, each with its messages (`start`,
    `progress`, `done`, `refused`, `stats`; each `%d` filled in turn) and whether the exit waits
    for it (`blocks-exit`). `radios` and `officers` have `marker: true`, with a `marker-label`
    (and the officers a `marker-color`): each one still to do is marked.
  - `maps: MAP01: time-limit: 240`: seconds on the level's own clock (a saved game keeps what's
    left).
  - `transmitter`, Floor 2's objective, with `blocks-exit`.
- `mapdefs/walls.yaml`: the radios, walls 144 and 145, whose `destructible:` block has
  `objective: radios`: each counts toward it as the level starts and completes one as it breaks.
  Floor 2's transmitter is walls 146 and 147 (`objective: transmitter`), and its elevator switch
  is wall 148: a `switch:` with `lock: GoldKey`, `takes-key: true` and `A_Exit`.
- `actordefs/mission.yaml`: `TargetOfficer`, an officer with the `objective` property (his death
  completes one); `SecretDocuments`, the documents (`parent: Inventory`); and two invisible markers, the exit for the compass and the
  spots reinforcements come in at.
- `mapdefs/things.yaml`: objects 880-883.
- `scripts/mission.lua`, the hooks working together:
  - `game.onhud`, called each frame on this machine alone: `game.viewsize`, `game.drawpic` (the
    panel, `graphics/MDPANEL.png`) and `game.drawtext`, with `game.objective(name)` for how many
    of each are done, `game.time()` for the clock and the player's and the exit marker's places
    and the player's `angle` for the compass.
  - `game.onlevel` and `game.onpickup`: the documents are an item the level doesn't count by
    itself, so the script adds one to do (`game.addobjective("documents")`) and
    completes it when they're taken (`game.completeobjective`).
  - `game.onobjective`: word once everything the exit needs is done.
  - `game.ontimeup`: returning true sees to the time running out itself; it sends
    each reinforcement marker to its `Reinforce` state (`actor:jump`), whose
    `A_SpawnEnemy("SS")` brings in an SS, then sets them all after you (`actor:alert`).
  - `game.ontally`: text for the tally (intermission.yaml's `script` place).
  - `game.command`: the `objectives` console command.
  - `game.marker`: a marker on the documents (one on an actor goes when it's taken), and on the
    exit once it's open. Markers aren't saved, so they're set in `game.onlevel` every time the
    level starts, a loaded game's too.
- `textures/MDRADIO.png`, `MDRADIOX.png` (the radio, and wrecked), `sprites/MDDOA0.png` (the
  documents), `sounds/MDZAP.wav` (a radio shot up), `MDDOCS.wav` (the documents taken),
  `maps/MAP01.wad` and `maps/MAP02.wad`.

The pictures, sounds and level are made by `tools/make-mission-demo.ps1`. The radio (a comms
console), the documents and their sound are **Midnight Assault's**, copied out of its
`midnight-assault.pk3`. The wrecked radio is that console with scorching, a smashed hole and
hanging wires drawn over it. Edit it and run it again, giving it the pk3 if it isn't where the
script looks:

```
powershell -ExecutionPolicy Bypass -File examples/tools/make-mission-demo.ps1 [-MidnightAssault <path to midnight-assault.pk3>]
```

With cheats on, `lua print(game.objective('radios'))` shows an objective's count, and
`lua game.breakwall(2, 29)` wrecks a radio from the console.

## Architecture Demo (`mods/architecture-demo`)

An octagonal atrium that replaces Floor 1 (Wolfenstein 3D only), to show off the shapes a level
can have beyond square rooms: **45 degree walls**, **floor and ceiling flats**, a **skylight**,
**mirrored textures** and **wall ids above 63**. It's YAML, and the textures and level a script
makes.

```
PFWolf.exe --file architecture-demo
```

It replaces Floor 1 like the other level demos, so switch on only one of them at a time.

- **The atrium:** two stories of sandstone, its four corners cut off by diagonal walls faced in
  blue and gold mosaic. The floor is marble laid in a checkerboard, the ceiling coffered wood.
  In the middle, a ring of wooden lattice round an open skylight over the well: look up
  (`pitch 20` in the console) to see the sky through it.
- **The sign pillars:** each has an arrow pointing east, the way out, from both its north and
  its south side. It's one texture: the north face draws it mirrored.
- **The corridor** to the exit runs off at 45 degrees, its walls diagonal all the way; walk it
  and you slide along them.

### What's in it

- `mapdefs/walls.yaml`: wall 200 (sandstone) and 201 (a sign pillar, `flip: [North]`). Wall ids
  run up to 255.
- `mapdefs/diagonals.yaml`: markers 820-823, one for each solid corner (`SolidNW`, `SolidNE`,
  `SolidSW`, `SolidSE`), with a `texture` for the angled face. A marker on the object plane turns
  the wall under it into a diagonal one; pfwolf-pk3's own 400-403 do the same with the wall's own
  texture (the corridor uses those).
- `mapdefs/flats.yaml`: floors 30 and 31 (the marbles) and ceilings 30 (coffered) and 31 (the
  lattice). A tile's flat plane (plane 2) value is its floor index plus its ceiling index times
  256; with no ceiling (0) the sky shows. The lattice's clear pixels are see-through.
- `game-info.yaml`: the level's `wall-height` (2 stories) and `sky`, drawn behind the ceiling
  flats.
- `textures/`, `flats/` and `graphics/ATSKY.png`: the pictures, drawn by the script.
- `maps/MAP01.wad`: the level. The pillars are 1 story (the height plane, plane 3).

Everything but the YAML is made by `tools/make-architecture-demo.ps1` (the layout is an ASCII
drawing in it). Edit it and run it again:

```
powershell -ExecutionPolicy Bypass -File examples/tools/make-architecture-demo.ps1
```

In game, `where` shows the flats and height of the tile you're on and the one you face; with
cheats on, `diag` shows or sets a tile's diagonal shape and `flat <floor> <ceiling>` changes the
flats under you.

## Wall Sprites Demo (`mods/wallsprites-demo`)

A stable yard that replaces Floor 1 (Wolfenstein 3D only), full of **wall sprites**: flat panels
standing in their tiles, drawn across the tile the way they face rather than turning to face
you, and each letting through what its flags say. It's YAML, and the pictures and level a script
makes.

```
PFWolf.exe --file wallsprites-demo
```

It replaces Floor 1 like the other level demos, so switch on only one of them at a time.

- **The stable corridor,** where you start: cobwebs across it. Walk straight through them; they
  stop nothing.
- **The hall:** banners hanging across it, the same from either side. You walk through those too,
  but they hide what's behind them.
- **The yard,** open to the sky. A chain-link fence and a gate cross it, with guards behind: you
  can't get past, but you see them through the mesh, and you and they shoot through it (not
  through the gate). A hedged bed, low enough to see over, and a stretch of fence standing
  corner to corner across the north-east corner.
- **The barred window** in the yard's east wall, onto a locked cell with a chest you can see and
  never reach.

### What's in it

- `actordefs/wallsprites-demo.yaml`: the panels. `flags: [WALLSPRITE]` makes an actor a panel;
  `WALLSPRITE.SHOOTTHROUGH` lets sight and bullets through, `WALLSPRITE.PROJECTILETHROUGH`
  projectiles, `WALLSPRITE.PASSABLE` everyone (it's only to look at), and `WALLSPRITE.TWOSIDED`
  shows its back the same way round as its front (otherwise it's mirrored). `wallsprite.offset`
  (texels; 32 is the tile edge) moves it toward its front: the bars stand on the edge of their
  tile, in the wall's gap. Enemies keep out of a panel's whole tile.
- `mapdefs/things.yaml`: objects 831-839. A panel's `angles` is the way its front faces: 0 or 180
  stands it north-south, 90 or 270 east-west, 45, 135, 225 or 315 corner to corner. The gate is
  pfwolf-pk3's own `WoodGate`.
- `sprites/`: the pictures, 64x64 on clear backgrounds (clear pixels are see-through).
- `game-info.yaml`: the sky and grass. The corridor, hall, cell and exit room have ceiling flats
  (pfwolf-pk3's index 3, wood), so the sky shows only over the yard.

Everything but the YAML is made by `tools/make-wallsprites-demo.ps1` (the layout is an ASCII
drawing in it). Edit it and run it again:

```
powershell -ExecutionPolicy Bypass -File examples/tools/make-wallsprites-demo.ps1
```

With cheats on, `summon <class> [angle] [x y]` stands a panel in the tile you face (`summon
Banner 90`), and `actors` lists each panel with the span it covers.

## Teleport Demo (`mods/teleport-demo`)

A level of rooms with no doors between them, replacing Floor 1 (Wolfenstein 3D only): the only
ways on are **teleporter pads** in pairs, a **ladder**, and **one-way warp pads**, and on the way a
**vending machine** trades tokens for ammo. It's YAML, and the pictures, sounds and level a script
makes.

```
PFWolf.exe --file teleport-demo
```

It replaces Floor 1 like the other level demos, so switch on only one of them at a time.

- **The start room:** a few tokens lying about, and a blue pad. Step on it and you're on its
  partner, in a room you couldn't otherwise reach. Step back on and you return.
- **The island room:** the vending machine in its south wall (use it: a token for a box of ammo,
  unless you can't carry more), and another pad, to the gallery.
- **The gallery:** a ladder in its north wall. Use it to climb to the room above.
- **The warp room,** up the ladder: three orange pads, all one way, into the arena. You come
  out facing south, fizzling in; the guard standing where you arrive is killed by it.
- **The arena** and, through its south door, the exit.

### What's in it

- `mapdefs/triggers.yaml`, the floor and wall triggers on the object plane (850-859):
  - 850, a pad: `A_TeleportTag("sound")`, a walk trigger with `repeat: true` (kept for good) and a
    `class` standing on it to show it (`TelePad`). It leads to the other trigger with its tag (the
    tag plane, plane 4) that runs A_TeleportTag too: tags 1 and 2 here, a pair each.
  - 853, a ladder end, on each ladder wall's tile: a use trigger running `A_TeleportTag("beside",
    "sound")`, which puts you on the first open tile beside the other end (behind you, then
    either side, then ahead).
  - 852, a warp pad: `A_Warp("south", "sound", "telefrag", "fizzle")`. Any number of pads lead to
    the one tile with their tag (4) that isn't a pad. `telefrag` kills what's standing there;
    `swapcolors` and `monsters` (enemies use the pad too) are the others it can take.
- `mapdefs/walls.yaml`: the ladder picture (150), and the vending machine (151), a switch running
  `A_Vend("VendToken", "ClipBox", "no-token message", "full message")`. With a code (as Blake
  Stone's machines have) it can also run out.
- `actordefs/teleport-demo.yaml`: the pads (bright, with a light) and `VendToken`, an `Ammo` with
  its own `inventory.type`, as Blake Stone's food tokens are.
- `mapdefs/things.yaml`: object 851, a token.
- `sprites/`, `textures/` and `sounds/` (named in `sounds/sound-seq.yaml`).

The pictures, sounds and level are made by `tools/make-teleport-demo.ps1`. Edit it and run it
again:

```
powershell -ExecutionPolicy Bypass -File examples/tools/make-teleport-demo.ps1
```

With cheats on, `tag` shows the tag of the tile you face, and `lua game.trigger(0,
'A_GiveInventory', 'VendToken')` hands you a token.

## Classes Demo (`mods/classes-demo`)

Three **player classes** to choose between when you start a new game (Wolfenstein 3D only), each
with its own health, speed, weapons, armor and face on the status bar, and a proving ground to try
them in, replacing Floor 1. It's YAML, two pictures and a level.

```
PFWolf.exe --file classes-demo
```

It replaces Floor 1 like the other level demos, so switch on only one of them at a time. Start a
new game: after the episode, the menu asks which class (B.J. as ever, or one of the three).

- **Scout:** 75 health, quicker on his feet (1.4 times), takes a quarter more from every hit, and
  carries nothing heavier than a machine gun (he walks past the gatling gun). Up to 150 rounds.
  An officer's face.
- **Heavy:** 150 health, slower (0.75), starts with a machine gun and armor that takes half of
  every hit, and stands a little taller. An SS's face.
- **Medic:** the only one who can use the field medkits in the infirmary (B.J. and the others
  leave them on the floor); his shots hurt a little less. A guard's face.
- **The proving ground:** the infirmary west of the hall, the armory east (an armor vest, a
  machine gun, the gatling gun), and north a room of guards, SS and dogs before the exit.

### What's in it

- `actordefs/classes.yaml`:
  - `Scout`, `Heavy` and `Medic`, each `parent: Player` with its own `player.*` properties:
    `starthealth`, `maxhealth`, `forwardmove`, `sidemove`, `damagetaken`, `damagedealt`
    (factors of the usual), `eyeheight` (`crouchheight` and `crouchspeed`, not used here, let a
    class crouch with the crouch button), `maxarmor`, `maxamount` (item caps), `startitem` (what
    a new game starts with), `weapons` (the only weapons it picks up) and `face`, `facegrin`,
    `faceouch`, `facedead` (its status bar face).
  - `CombatArmor` and `ArmorVest`: armor, `parent: BasicArmor`, with `armor.saveamount` points
    taking `armor.savepercent` of each hit. Wolf3D's status bar has no armor number (a
    statusbar.yaml `armor` part shows one).
  - `MedicKit`: a first aid kit to full, with `inventory.restrictedto: Medic`
    (`inventory.forbiddento` is the other way round).
- `game-info.yaml`: `player-classes`, the classes a new game offers, each with its menu name.
- `graphicdefs/faces.yaml`: the faces, 24x32 crops of Wolf3D's own enemy sprites.
- `mapdefs/things.yaml`: objects 870 (the medkit) and 871 (the vest); `sprites/`: their pictures.
- `maps/MAP01.wad`: the proving ground.

The pictures and the level are made by `tools/make-classes-demo.ps1`. Edit it and run it again:

```
powershell -ExecutionPolicy Bypass -File examples/tools/make-classes-demo.ps1
```

In the console, `playerclass <name>` sets the class new games start as (`playerclass Scout`, then
`map MAP01`), and with cheats on `hurt` shows your health and armor.

## Stealth Demo (`mods/stealth-demo`)

A guarded compound that replaces Floor 1 (Wolfenstein 3D only), to get through by **stealth**: a
stolen uniform and papers, the knife from behind, and an alarm if anyone sees through you. It's
YAML, a level and a small script.

```
PFWolf.exe --file stealth-demo
```

It replaces Floor 1 like the other level demos, so switch on only one of them at a time.

- **The storeroom,** where you start: a uniform on a coat rack. Use it: you're in uniform, with
  papers in your pocket (slot 5).
- **The ring corridor** round the barracks, two guards patrolling it. In uniform, with the papers
  in hand, a guard who sees you only wonders: "Papers!" Show them (fire) within six seconds and he
  lets you be. Anything else in hand, or too slow, and your cover's blown. The meter along the
  bottom of the status bar is the time you have left.
- **The barracks:** guards with their backs to the door, and a dog, which doesn't care what you're
  wearing. The knife kills outright from behind an enemy who doesn't know you're there, and a kill
  made unseen counts as a silent one.
- **The checkpoint** north, with an officer. He's not fooled by papers. Get behind him.
- **The alarm:** the first enemy to notice you sounds it. The lights turn red and strobe and the
  music changes. At the end, the tally says whether you were ever seen, and how many silent kills.

### What's in it

- `actordefs/stealth-demo.yaml`:
  - `CoatRack`, whose `Use` state runs `A_Disguise("Uniform", "Papers", "Bare")`: the disguise on,
    the papers given, the rack to its `Bare` state. It refuses while anyone's after you.
  - `Uniform` (`inventory.disguise: true`) and `Papers`, a weapon with `weapon.papers: true` whose
    fire is `A_ShowPapers`.
  - Changes to Wolf3D's own (merged key by key, so on every level while the mod's on): the knife's
    `weapon.backstab` and `weapon.stealthkill`, the officer's `monster.papersfail` (what he says),
    and the dog's `monster.disguise: fooled` (`seesthrough` is the other way).
- `game-info.yaml`: `stealth:`, its messages (`suspected`, `blown`, `lost`, `alert`), how long a
  suspicious enemy waits (`suspicion-tics`) and how far it cares (`range`); and the level's light
  zone (plane 5, zone 1), for the alarm.
- `scripts/stealth.lua`: `game.onsight` sounds the alarm once (`A_SetZoneLight` and
  `A_SetZoneEffect` on zone 1 through `game.trigger`, and `game.music`); `game.onstealthkill`
  says so; `game.ontally` reports `result.undetected` and `result.stealthkills`.
- `statusbar.yaml`: a `power-meter` along the bottom of the status bar (Wolf3D's has none), which
  shows the suspicion meter while there's no weapon power or vehicle throttle to show.
- `mapdefs/things.yaml`: object 890, the coat rack. `sprites/`, `sounds/`: the rack, the papers
  in hand (low, raised and held out, put away) and their rustle.
- `maps/MAP01.wad`: the level. The guards patrol the ring by Wolf3D's patrol arrows (objects 90-97)
  at its corners.

The level is made by `tools/make-stealth-demo.ps1`, which also copies the pictures and the sound
out of **Midnight Assault's** `midnight-assault.pk3`: its coat rack with the uniform and bare,
and its papers. Edit it and run it again, giving it the pk3 if it isn't where the script looks:

```
powershell -ExecutionPolicy Bypass -File examples/tools/make-stealth-demo.ps1 [-MidnightAssault <path to midnight-assault.pk3>]
```

## Boss Demo (`mods/boss-demo`)

A **boss fight** in two phases, replacing Floor 1 (Wolfenstein 3D only), with a **health bar**
drawn by a script. It's YAML, a level, two small pictures and the script.

```
PFWolf.exe --file boss-demo
```

It replaces Floor 1 like the other level demos, so switch on only one of them at a time.

- **The start room:** first aid and a gatling gun. Through the door, the arena, its pillars your
  only cover.
- **The Warden** (Hans Grosse's build, with less health) waits at the far end. Once he's after you,
  his health bar shows across the top of the view.
- **At half health he's enraged:** a pause, a roar, and his second phase takes his place, red,
  quicker, the floor shaking under his steps, firing two rockets with every volley. The bar fills
  again and the music changes.
- **Kill him** and the locked door behind him opens on the exit.

### What's in it

- `actordefs/warden.yaml`: `Warden` and `WardenEnraged`, both `parent: Hans`. The first has an
  `Enrage` state ending in `A_Morph("WardenEnraged")`: the new class takes its place, at its own
  health, already chasing. The second has its own `translation`, `speed`, an `Attack` of
  `A_FireProjectile("Rocket", offset)` and a `Chase` whose steps run `A_Quake(min, max, "near")`.
- `translations.yaml`: `warden-red`, Hans desaturated and tinted.
- `scripts/boss.lua`:
  - `game.onactorspawn` notes each phase's full health on it (`temp1`) as it comes in, for the bar.
  - `game.ondamage`: the hit that takes the Warden to half sends him to `Enrage` (`actor:jump`),
    changes the music (`game.music`) and leaves him standing (its return value is the damage).
  - `game.onkill`: the enraged phase dead opens the exit door (`A_OpenDoor` on its tag, through
    `game.trigger`; it's gold-locked, and no one has the key).
  - `game.onhud`: the bar, `graphics/BFBAR.png` with `BFSEG.png` drawn a step at a time, and the
    phase's name.
- `mapdefs/things.yaml`: object 900, the Warden. `maps/MAP01.wad`: the arena.

The pictures and the level are made by `tools/make-boss-demo.ps1`. Edit it and run it again:

```
powershell -ExecutionPolicy Bypass -File examples/tools/make-boss-demo.ps1
```

With cheats on, `lua for _,a in ipairs(game.actors('Warden')) do a:jump('Enrage') end` skips to
the second phase.

## Hunters Demo (`mods/hunters-demo`)

A maze that replaces Floor 1 (Wolfenstein 3D only), where **hunters** find their way to you by
**A\* pathfinding** chosen by a script, while Wolf3D's own guards and dogs chase you the way they
always have. It's YAML, a small script and a level a script carves.

```
PFWolf.exe --file hunters-demo
```

It replaces Floor 1 like the other level demos, so switch on only one of them at a time.

- You start in a hall in the middle of the maze. Fire a shot and everything comes for you.
- **The orange ones** (a guard and a dog, recolored) take the shortest way round the walls to you.
  **The others** head straight at you as Wolf3D's enemies do, and lose their way in the dead ends.
- The exit is in the maze's far corner.

### What's in it

- `scripts/hunters.lua`: `game.onchasedir(function(monster, target, mode) ... end)` is asked each
  time an enemy chasing someone picks its next way, at a tile's middle. Returning a way
  (`"north"`, `"northeast"`...) sends it that way if it can go; nil leaves it to the game. For the
  hunters it returns `monster:pathto(target)`: the way along the shortest path it can walk, found
  by A* (round walls, through doors it can open, diagonally only past open floor). `mode` says why
  it's choosing: `chase`, `dodge`, `run`, `wander` or `follow`.
- `actordefs/hunters.yaml`: `Hunter` and `Tracker`, Wolf3D's guard and dog in another color: the
  script is what makes them hunt. `translations.yaml`: their color.
- `mapdefs/things.yaml`: objects 910 and 911. `maps/MAP01.wad`: the maze.

The maze is carved by `tools/make-hunters-demo.ps1` (a seeded random walk, so it's the same every
run; change its `$Seed` for another). Run it again after changing it:

```
powershell -ExecutionPolicy Bypass -File examples/tools/make-hunters-demo.ps1
```

With cheats on, `lua print(game.walkable(x, y))` says whether a tile can be walked onto.

## Hazards Demo (`mods/hazards-demo`)

**Floors that hurt**, replacing Floor 1 (Wolfenstein 3D only): animated lava and acid, and
electrified water a switch turns off, with a hazard suit a script makes you immune in for a while.
It's YAML, a small script, and the floors and level a script makes.

```
PFWolf.exe --file hazards-demo
```

It replaces Floor 1 like the other level demos, so switch on only one of them at a time.

- **The lava hall,** lit orange by it: keep to the winding stone path. The lava burns fast.
- **The acid room,** north: patches of acid that eat at you slowly, and the hazard suit in the far
  corner. With it, for 30 seconds (counting down at the top right), no floor hurts you.
- **The channel room,** east: a channel of live water across it. The switch on the near wall turns
  the current off (and on again); then wade across to the exit.
- The first step onto each kind of hazard says what it is.

### What's in it

- `mapdefs/flats.yaml`: the floors (40 lava, 41 acid, 42 the live water) and their `damage`: by
  the texture's name as the floor shows it now, how much it takes every so many tics, and whether
  enemies are hurt too (`enemies: false` for the water).
- `animdefs/hazards.yaml`: the lava, acid and live water as animations; a flats entry naming one
  shows it playing, and its damage goes by its name.
- `mapdefs/walls.yaml`: the switch (160 and 161), `A_ChangeTexture("HZSHOCK", "HZWATER")` on its
  tag (the channel's, 1) and back. Plain water (`HZWATER`) has no damage, so the current's off.
- `scripts/hazards.lua`: the suit (`game.onpickup` notes until when it lasts on the player's
  `temp1`; `game.ondamage` makes a floor's hurt nothing meanwhile, a floor's having no attacker),
  the warnings (`game.onenter` and `game.floor`), the countdown (`game.onhud`), and sparks
  jumping off the live water near you (`game.onlevel` finds the water's tiles, `game.ontick`
  throws up `game.particles` while a tile's floor is still `HZSHOCK`).
- `particles.yaml`: the sparks and the flash under them, Midnight Assault's own.
- `actordefs/hazards.yaml` and `mapdefs/things.yaml`: the suit, object 920.
- `game-info.yaml`: the lava hall's light zone (1), tinted orange.
- `flats/`, `sprites/`, `maps/MAP01.wad`: made by the script below.

The floors, the suit and the level are made by `tools/make-hazards-demo.ps1`. The water, live
(four frames) and dark, is **Midnight Assault's**, copied out of its `midnight-assault.pk3`; the
lava, acid and suit, which it has none of, are drawn. Edit it and run it again, giving it the
pk3 if it isn't where the script looks:

```
powershell -ExecutionPolicy Bypass -File examples/tools/make-hazards-demo.ps1 [-MidnightAssault <path to midnight-assault.pk3>]
```

With cheats on, `where` shows the floor you're on, and `lua print(game.floor(me.tilex, me.tiley))`
what the script sees.

## Music Demo (`mods/music-demo`)

**Music that follows the fight**, replacing Floor 1 (Wolfenstein 3D only): a calm song while
nobody's after you, a fight song as soon as someone is, and the calm one again once it's over,
from the mod's own songs and a script. It's a level, two songs and a hum the generator script
writes, and a small script.

```
PFWolf.exe --file music-demo
```

It replaces Floor 1 like the other level demos, so switch on only one of them at a time.

- The level starts to a calm song. Open the door into the courtyard and the guards there come for
  you: the music turns to a driving fight song.
- Six seconds after the last of them has stopped chasing you, the calm song comes back.
- In the generator room, west of the courtyard, the generators hum.

### What's in it

- `music/DMCALM.wav` and `music/DMFIGHT.wav`: the songs. A file in a mod's `music/` (OGG, MP3 or
  WAV) is a song by that name, played as Wolf3D's own are (and in place of one of the same name).
  Each loops seamlessly, being whole bars with every note dying away inside them.
- `scripts/music.lua`:
  - `game.onmusic(function(map, song) ... end)`, asked as a level's song is about to start (or
    start again after the menu), on this machine alone: the song it returns plays instead.
  - `game.ontick`, each tic: whether anything's after you (`actor.alerted`), and `game.music(song)`
    to change the song for the rest of the level.
  - `game.ambient(sound)`: a sound looped as the ambience (nil stops it; asking for the one
    playing changes nothing, so it's asked each tic): the hum, while you stand on a tile with tag
    1 (the generator room's).
- `sounds/DMHUM.wav`, named `musicdemo/hum` in `sounds/sound-seq.yaml`.
- `actordefs/music-demo.yaml` and `mapdefs/things.yaml`: the generators (object 930), blinking.
- `maps/MAP01.wad`: the level.

The songs, the hum, the generators and the level are made by `tools/make-music-demo.ps1`: the songs
written as notes (chords, an arpeggio; a bass line, drums) and synthesized there. Edit it and run
it again:

```
powershell -ExecutionPolicy Bypass -File examples/tools/make-music-demo.ps1
```

In the console, `changemus` shows what's playing and `changemus <name>` plays a song.

## Ambience Demo (`mods/ambience-demo`)

**A level of sounds**, replacing Floor 1 (Wolfenstein 3D only): each room has its own ambience,
fading over as you walk from one to the next. Drips and birds come from where they are, the
generators can be switched off, the guard post sounds tense until you're seen, and a radio has
two stations. It's YAML for the zones and sounds, a few things, a script, and the sounds,
sprites and level the generator script makes. The level has no music, so you hear only the
ambience.

```
PFWolf.exe --file ambience-demo
```

It replaces Floor 1 like the other level demos, so switch on only one of them at a time.

- **The hall** you start in has a soft hush of its own. Walk into a room and the hush fades out
  as the room's sound fades in.
- **The courtyard** (first door west): wind with light rain over it, birds singing from one tree
  or another (heard from that side), and thunder far off now and then.
- **The sewer** (first door east): a low rumble and trickle, and drips falling all round you,
  each a little louder or softer, higher or lower. Water pours out at the far end: you hear it
  come nearer as you walk up the sewer.
- **The generator room** (second west): a faint buzz, and each generator droning from where it
  stands, louder as you walk up to it and from its side. Use a generator and they all wind down,
  and the room goes quiet. Use one again and they start up. Step out into the hall and let the
  door shut: the drone drops away behind it, duller as well as quieter, and swells again as the
  door opens.
- **The guard post** (second east): two guards with their backs to you, and a tense ticking
  while they haven't seen you. Let one see you and the alarm fades in.
- **The radio room** (third west): no ambience at all, only the radio playing. Use it to change
  station, and again to switch it off.
- **The elevator room** (third east) has no zone, so the hall's hush carries on in it.

### What's in it

- `game-info.yaml`: the level's zones (plane 5 holds each tile's zone), under `maps: MAP01: zones:`.
  A zone with `ambient: <sound>` loops that sound, unplaced, while you're in it:
  - `ambient-fade: <tics>` (70 a second): stepping into the zone, the last zone's sound fades
    out as this one's fades in. It's the zone you step into that says how long.
  - `ambient-undetected: <sound>` plays in its place while no enemy on the level has noticed you
    yet (the guard post). `ambient-disguised:` (not used here) plays while you're in disguise.
  - `ambient: none` is silence (the radio room).
  - `ambient-2: <sound>` loops a second sound over the first (the courtyard's rain over its
    wind), with `ambient-2-disguised` and `ambient-2-undetected` as for the first, and the same
    fade. A zone with any ambient sound sets both loops, so stepping into one without an
    `ambient-2` (the hall) stops the rain. `game.ambient(sound, tics, 2)` holds the second loop
    from a script, as the first.
  - A tile in no zone, or a zone with no ambient (the doors, the elevator room), leaves whatever's
    playing as it is, both loops.

  `music: ""` gives the level no song.

  `reverb: hallway` on the map, and a `reverb:` on each zone, give each room its reverb: the
  courtyard `castle-courtyard`, the sewer `sewer-pipe`, the generator room
  `factory-medium-room`, the guard post `stone-room`, the radio room `living-room`, the hall
  `hallway`. Fire your pistol in each. A reverb is one of Creative's EFX presets by name (the
  console's `reverb` command completes them with Tab). It crossfades as you step into a zone
  (`reverb-fade`, 35 tics when left out). A zone without one (a doorway, the elevator room)
  keeps the last. Every game sound has it, your weapons too, but not the music or the ambient
  loops. A sound-seq entry's `reverb: 0..1` sends less of it, and 0 keeps it dry. Options →
  Sound → Reverb (`s_reverb`) switches it all off. `game.reverb(preset, tics)` holds one over
  the zones from a script, until `game.reverb(nil)`, and so does `reverb underwater` in the
  console, until `reverb zones`.

  `setting-defaults: sound-muffling: true` switches on Game Options → Muffle Thru Doors
  (`s_muffle`) for the mod, which the game has off: a sound placed in the world (an actor's, a
  door's, `game.playsound` at a place, a `loopsound`) is quieter for each shut door between its
  area and yours, each leaving `sound-muffle` of it (0.35 here, the default), and loses its
  treble too (where OpenAL has EFX: the console's `soundinfo` says). At most three
  doors count, and an area no door leads to counts as three. Sounds that aren't placed (weapons,
  pickups, the ambience) aren't muffled. The player's own choice in the menu still wins.
- `sounds/sound-seq.yaml`: the sounds, each one of the folder's `.wav` files, with:
  - `volume` (0 to 1), and `volume-variance`: up or down at random by up to that each time it plays;
  - `pitch` (2 is an octave up and twice as fast), and `pitch-variance`;
  - `random`: one of a list, picked each time (the drips, the birds); the first `volume`, `pitch`
    or variance named along the way counts, so the list's own apply to every pick;
  - `channel: radio`: every sound on one channel plays on one voice, each cutting off the last, so
    the knob's click stops a tune.
- `actordefs/ambience-demo.yaml` and `mapdefs/things.yaml` (objects 990-993):
  - `AmbienceDrip`: an invisible thing (sprite `TNT1`) that drips now and then
    (`A_Jump(96, "Drip")`, then `A_PlaySound("ambience/drip", "positional")`).
    `positional` plays a sound from where the thing is, so it's louder the nearer you are, and
    from that side.
  - `AmbienceGenerator`: clanks as it blinks; its `Use` state calls the script's
    `A_GeneratorUse`. Its `loopsound: ambience/generator` property loops that sound from where
    it stands, following it if it moved, heard out to its `loopradius: 9` tiles and fading away
    toward that edge. Its `Off` frames have `loop-sound: none`, which silences it while they
    show; a frame's `loop-sound: <sound>` would play another in its place. Only the nearest 8
    looping things are heard at once. The console's `loops` command lists them.
  - `AmbienceWater` (object 993): nothing to see, only `loopsound: ambience/water` with a
    `loopradius` of 12, at the sewer's far end.
  - `AmbienceRadio`: plays its station's four-second tune again every 280 tics. Its `Use`
    clicks and calls `A_RadioUse`.
- `scripts/ambience.lua`:
  - `game.playsound(sound, x, y)`: a sound from a place on the map, in tiles as an actor's `x`
    and `y` are (a tile's middle is n + 0.5). The birds sing from the trees, whose tiles have tag
    11 (`game.taggedtiles(11)`). With no place, `game.playsound(sound)` plays at the listener (the
    thunder).
  - `game.ambient(sound, tics)` holds the ambience over the zones' sounds, fading over `tics`.
    `"none"` is silence. In the generator room, while the generators are off, the script asks
    for `game.ambient("none", 105)` each tic, and otherwise `game.ambient(nil, 105)`, which gives
    the ambience back to the zones.
  - `A_GeneratorUse` and `A_RadioUse`: Lua actions the actordefs call. They keep what's on in the
    actors' `temp1`, which saved games keep.
  - A word about each room the first time you walk in (`game.message`). Rooms are told apart by
    their tag (`game.tag`).
- `maps/MAP01.wad`: the level.

The sounds (all synthesized), the generator's and radio's sprites and the level are made by
`tools/make-ambience-demo.ps1`. Edit it and run it again:

```
powershell -ExecutionPolicy Bypass -File examples/tools/make-ambience-demo.ps1
```

In the console, `ambient` shows what the ambient loop is playing, at what level, and whether it's
fading. `playsound <name>` plays any sound.

## Episode Demo (`mods/episode-demo`)

A **seventh episode** for Wolfenstein 3D, *Operation Nightfall*: three short levels, a briefing as
it starts and an ending after its last, on the episode menu beside id's six. It's YAML, two
texts, a one-line script, and the pictures and levels a script makes.

```
PFWolf.exe --file episode-demo
```

It adds levels (MAP61 to MAP63) rather than replacing any, so it plays alongside the level demos.
Start a new game and pick Episode 7.

- **The briefing,** shown as an article before the first level.
- **Floor 1, the Docks:** a night of rain on the dockside, guards among the barrels, a warehouse.
- **Floor 2, the Fortress:** SS in the corridor, the gold key in one hall, the gold door out of the
  other.
- **Floor 3, the Tower:** a courtyard three stories high under the stars; go through the door at
  the far end and B.J. runs for it, as on Wolf3D's last floors.
- **The ending:** the tally, then the ending text, two pages.

### What's in it

- `game-info.yaml`:
  - `episodes: EP07`: its `name` on the menu, its `start-map`, its picture (`pic-name`, 48x24) and
    its `key`.
  - `clusters: 7`: the episode's `end-text`, the article after the win tally.
  - `maps`: MAP61 to MAP63 in order (`next`), their `floor-number`, `par-time`, `music` and
    `cluster`, and the first's sky, rain and night shading. The last has no `next`.
- `texts/NFBRIEF.txt` and `texts/NFEND.txt`: the articles, in Wolf3D's help-text format (`^P` a
  page, `^C` a color, `^E` the end). A text in a mod's `texts/` is a text by that name.
- `scripts/briefing.lua`: `game.showtext("NFBRIEF")` as MAP61 starts afresh.
- `graphics/`: the episode's picture and the night sky. `maps/`: the levels. MAP63's way out is
  object 99, pfwolf-pk3's `A_VictoryTile` trigger. B.J. always runs north from it, six tiles and
  a jump, so leave that much open floor north of the tile, or he stands still and the level never
  ends.

The pictures and levels are made by `tools/make-episode-demo.ps1`. Edit it and run it again:

```
powershell -ExecutionPolicy Bypass -File examples/tools/make-episode-demo.ps1
```

With cheats on, `map MAP62` goes straight to a level. Wolf3D's episode menu shows six at once, so
the seventh scrolls into view as the cursor goes down to it.

## Big Map Demo (`mods/bigmap-demo`)

A town **128 tiles by 96**, twice Wolf3D's width, replacing Floor 1 (Wolfenstein 3D only), written
as a **UWMF** level: ECWolf's text map format, which you can open in a text editor. It's a level
file, a sky and a little YAML.

```
PFWolf.exe --file bigmap-demo
```

It replaces Floor 1 like the other level demos, so switch on only one of them at a time.

- You start in the town's south-west corner. Streets run between blocks of houses (brick and
  wood), each a room with a door onto the street, some with a guard, most with something to take.
  Guards and SS walk the streets.
- At the middle, a plaza with a well. The way out is the house in the far north-east corner.

### What's in it

- `maps/MAP01.uwmf`: the level, in UWMF text (a loose `maps/NAME.uwmf`, or a TEXTMAP in
  `maps/NAME.wad`). In the `PFWolf` namespace, things go by their actordefs class names
  (`type = "Guard"`) and a tile or sector by its textures, matched to the game's mapdefs (a tile's
  `id` names a mapdefs wall). In order:
  - the header: `namespace`, `name`, `width` and `height` (up to 256 each, not necessarily square);
  - `tile` blocks: a wall's textures (`texturenorth`...), a door's `offsethorizontal` or
    `offsetvertical`, its `id`;
  - `sector` blocks: a floor and ceiling (`texturefloor`, `textureceiling`; none: the floor color
    and the sky);
  - `zone` blocks: the areas (rooms for sound and sight);
  - `planemap`: `{tile, sector, zone}` for every tile, row by row (-1: none);
  - `thing` blocks: a class at `x`, `y` (a tile's middle is n.5) with its `angle` and skills;
  - `trigger` blocks: what works on a tile: a door opening (`Door_Open`), the exit
    (`Exit_Normal`), from which sides.
- `game-info.yaml`: the sky over the streets, and their floor color.
- `graphics/BMSKY.png`: the sky.

The level is written by `tools/make-bigmap-demo.ps1` (the houses on a grid, things placed by a
seeded random walk). Edit it and run it again, or edit `MAP01.uwmf` itself:

```
powershell -ExecutionPolicy Bypass -File examples/tools/make-bigmap-demo.ps1
```

The editor opens and saves UWMF levels too (its default), and resizes a level from Level
properties (F4) or Ctrl+R. In the game, `exportmap MAP01 <folder> uwmf` writes any level as UWMF.

## Attract Demo (`mods/attract-demo`)

A **title loop** of its own for Wolfenstein 3D: a title card, then a **demo** of the mod's
showcase level, the demo written as input by a script rather than recorded. It's YAML, a level, a
picture and a demo file the script writes.

```
PFWolf.exe --file attract-demo
```

Its level is MAP64, a number Wolf3D doesn't use, so it plays alongside the level demos.

- Start PFWolf and leave it at the title: after Wolf3D's intro, the loop shows this mod's card,
  then plays its demo: B.J. walks up a corridor, shoots two guards with their backs turned, opens
  the door at its end and takes the treasure beyond. Then Wolf3D's title, the high scores, and
  Wolf3D's own next demo.

### What's in it

- `demos/DEMO0.dmo`: the demo. A mod's `demos/NAME.dmo` is a demo by that name, and one named
  DEMO0 to DEMO9 stands in for the game's own of that number. id's demo format is only the
  player's input: the level (a byte: 63 is MAP64), the length, then a frame (4 tics) at a time,
  the buttons held, how far they turn and how far forward they move. The engine plays it back
  exactly, the same every time.
- `game-info.yaml`:
  - `maps: MAP64`: the level, so a demo (and `map MAP64`) can name it.
  - `title-sequence: loop`: the screens shown round and round until a key: the card (`pics`,
    `seconds`), `demo: true` (the next of DEMO0-9, in turn), Wolf3D's `Title`, `high-scores`. A
    list replaces the game pack's whole, so the loop is all here; the `intro` before it is
    Wolf3D's own.
- `graphics/AMCARD.png`: the card, 320x200. `maps/MAP64.wad`: the showcase.

The card, the level and the demo are made by `tools/make-attract-demo.ps1`: the demo is its list
of steps (frames, buttons, turn, forward). Change them and run it again:

```
powershell -ExecutionPolicy Bypass -File examples/tools/make-attract-demo.ps1
```

then check the demo plays as meant: `demotrace DEMO0 trace.txt` in the console writes where the
player and everyone else were, frame by frame (and the editor's demo browser, Ctrl+Shift+D, draws
it on the map). `playdemo DEMO0` watches it. A demo only replays right on the skill it was
recorded for (game-info `demos: skill`, the hardest when unset), so the level was laid out for that.

## Blake Demo (`mods/blake-demo`)

A mod for **Blake Stone: Aliens of Gold**, not Wolf3D: a small floor that replaces Floor 1, built
from Blake Stone's own pieces, to show the same mod tools work on another game. It's a level and a
few lines of YAML.

```
PFWolf.exe --game blake --file blake-demo
```

It needs Blake Stone's data files (the BS6 set). Floor 1 keeps its place in the floors' hub, its
elevator and music.

- **The elevator,** where you arrive. Its panel (the wall beside you) is Blake Stone's floor-select
  screen; Floor 2 opens with the red access card.
- **The lobby:** two bio-techs, a scientist or an informant each (at random, as Blake Stone has
  them): use one to talk. Food tokens to pick up, and two food units in the north wall to spend
  them at, a snack and a drink. A rent-a-cop.
- **The corridor** east is shut by an arc barrier. The switch on the lobby wall beside it turns it
  off.
- **The card room** beyond: the red access card, guarded.

### What's in it

- `maps/MAP02.wad`: the level, in Blake Stone's mapdefs ids (pfwolf-pk3's `mapdefs/blake`):
  walls 12, 20 and 22 (institute, metal and elevator walls), 21 the elevator panel, 15 and 18 the
  food units, 45 the barrier switch (on); door 94 the elevator door; things 20 the player start,
  118 a bio-tech, 110 a rent-a-cop, 129 a pro guard, 423 a food token, 174 the arc barrier, 55 the
  red card. Floor code 108 (area 0) is the elevator's, which enemies keep out of. The switch and
  the barrier share tag 1 on the tag plane, so the switch's `A_ToggleActive` works the barrier
  (Blake Stone's own maps link them with object-plane codes instead).
- `game-info.yaml`: Floor 1's name (on the status bar and the elevator panel) and its colors,
  merged into Blake Stone's game-info.
- `modinfo.yaml`: `game-packs: [blake]`, so it only loads in Blake Stone.

The level is made by `tools/make-blake-demo.ps1` (the layout is an ASCII drawing in it). Edit it and
run it again:

```
powershell -ExecutionPolicy Bypass -File examples/tools/make-blake-demo.ps1
```

With cheats on, `actors` lists who the bio-techs turned out to be, and `lua print(game.trigger(1,
'A_ToggleActive'))` throws the barrier switch from the console.

## Detonator Demo (`mods/detonator-demo`)

A test floor for **Blake Stone: Planet Strike**: the fission detonator blowing open the doors
round it (`A_BlastDoors`, Planet Strike's BlastNearDoors). It replaces the Transport Arrival Area.

```
PFWolf.exe --game planetstrike --file detonator-demo
```

It needs Planet Strike's data files (the VSI set). As in Planet Strike, a detonator can only be
dropped within two tiles of the floor's security cube, in its area, while the next floor is still
locked, so there's one blast a floor; the doors are all round the spot it's dropped on.

- **The arrival room,** where you start: a fission detonator beside you to pick up.
- **The hall** west, to a red floor tile: the drop spot. The security cube is in the alcove two
  tiles east of it. Stand on the spot and press 7 (or hold Use with nothing to open) to drop the
  detonator, then run back east: it goes off after four seconds, and the blast hurts.
- **Round the spot:** north, a plain door, which is blown open for good (half the time it leaves
  rubble in the doorway); south, a door locked with the red card, and west, a one-way door, which
  both stay shut, as locked and one-way doors aren't blasted; and two tiles east, in the north
  wall, a plain door out of the blast's reach, which is left as it was. The cube breaks and the
  transporter's security goes off.

`doors` in the console says which doors are "blown open"; save and load to see they stay that
way.

### What's in it

- `maps/MAP01.wad`: the level, in Planet Strike's mapdefs ids (pfwolf-pk3's `mapdefs/planetstrike`
  over `mapdefs/blake`): wall 42 (planet wall); doors 91 (metal, east-west) and 100 (one-way,
  passed going east); things 22 the player start (facing west), 486 a fission detonator, 177 the
  security cube, and 55 on the south door's tile, its red-card lock. Floor codes 109-113 are areas
  1-5: the hall, the cube's alcove and the arrival room share area 1. The flat plane gives grey
  floors and ceilings, and the drop spot a red floor.
- `game-info.yaml`: the floor's name, merged into Planet Strike's game-info (it keeps its place in
  the floors' hub, its music and shading).
- `modinfo.yaml`: `game-packs: [planetstrike]`, so it only loads in Planet Strike.

The level is made by `tools/make-detonator-demo.ps1` (the layout is an ASCII drawing in it). Edit
it and run it again:

```
powershell -ExecutionPolicy Bypass -File examples/tools/make-detonator-demo.ps1
```

With cheats on, `lua print(game.trigger(1, 'A_DropDetonator', 'PlasmaDetonatorArmed',
'SecurityCube', 'PlasmaDetonator'))` drops the detonator where you stand, as the 7 key does.

## Arena Demo (`mods/arena-demo`)

A **multiplayer arena** of its own for Wolfenstein 3D, *Twin Keeps*, outside the Multiplayer mod:
two team keeps facing each other across an open field, marked for every mode but Heist. It's a
level, a sky and a few lines of YAML.

```
PFWolf.exe --file arena-demo
```

Host a game and pick Twin Keeps in the lobby (it's an arena, in no episode); with cheats on,
`map AR01` warps to it to look round alone. See [Multiplayer modes and arenas](#multiplayer-modes-and-arenas)
below for the modes.

- **The keeps,** red's west and blue's east, roofed and lit in their team's color: each team's
  starts, its flag's base, and a gatling gun.
- **The field** between them, open to the sky: two-story blocks for cover, a control point north
  and south on each side, two spots by the middle where the hill can be, and deathmatch starts.
- **The corridors** along the north and south edges, machine guns in them; Horde's enemies come
  in at their ends.

### What's in it

- `game-info.yaml`: `maps: AR01` with `deathmatch: true` (an arena, picked in the lobby) and no
  `modes:` list (so every mode but Heist; a list names the modes it's for), its sky, colors and
  the keeps' light zones.
- `maps/AR01.wad`: the arena. Its multiplayer pieces are pfwolf-pk3's object-plane markers
  (`mapdefs/wolf3d`): 410-413 deathmatch starts, 430-433 red's starts and 434-437 blue's (facing
  north, east, south, west), 440 red's flag and 441 blue's, 442 a control point, 443 a spot the
  hill can be, 444 where Horde's enemies come in. A mode finds what it needs on any arena, and
  what isn't marked, it places itself.
- `graphics/ARSKY.png`: the sky.

The arena is made by `tools/make-arena-demo.ps1`: its west half is an ASCII drawing, mirrored for
the east with red's pieces swapped for blue's. Edit it and run it again:

```
powershell -ExecutionPolicy Bypass -File examples/tools/make-arena-demo.ps1
```

With cheats on, `addplayer` then `gamemode capture-the-flag` (or `domination`,
`king-of-the-hill`...) tries a mode alone, and `match` shows the score and where each mode's
pieces are.

## Skies Demo (`mods/skies-demo`)

**Several skies on one level** (it replaces Floor 1): a ceiling index on the flat plane can open
onto a sky of its own, so one yard is under a day sky and the next under a night sky, with a
roof between them. The level's own sky still shows wherever a tile has neither.

```
PFWolf.exe --file skies-demo
```

- **The hall** you start in, roofed (wood planks), with wide openings east and west.
- **The meadow,** west: a day sky, sun and clouds over green hills. The switch on its south wall
  brings night to the meadow (its sky becomes the night sky and its light dims and goes blue),
  and day back again.
- **The night garden,** east: stars and a crescent moon, in dim blue light. Its pergola is a
  see-through lattice ceiling with the night sky through the gaps.
- **The sky bridge,** north through the hall's doorway: under the level's own sky (dusk), a
  narrow bridge over a sea of cloud far below, to the elevator. The clouds are a floor sky of
  their own; no one can step off the bridge onto them.

### What's in it

- `mapdefs/flats.yaml`: the level's flats and skies. `skies:` gives a ceiling index a sky of its
  own (14 day, 15 and 16 night); `floor-skies:` does the same for a floor index (30, the
  clouds). A `ceiling:` texture on the same index is drawn over the sky, its see-through pixels
  showing it (16, the lattice). An index with a sky of its own gets no default-ceiling.
- `game-info.yaml`: `sky: SDDUSK`, the level's own sky, behind everything else; the light zones
  (1 the meadow, 2 the night garden).
- `mapdefs/walls.yaml`: the switch (170 and 171). `A_ChangeTexture("SDDAY", "SDNIGHT")` on its
  tag (the meadow's, 1) changes a tile's own sky as it does its flats; `A_SetZoneLight` dims the
  meadow with it.
- `actordefs/skies-demo.yaml` and `mapdefs/things.yaml`: `CloudsEdge` (950, `blocktile: all`), a
  marker on each tile of cloud.
- `graphics/`: the skies (SDDAY, SDNIGHT, SDDUSK, SDCLOUDS); `flats/`: the grass and the lattice
  (its clear pixels are see-through).

A tile's own sky is drawn as the level's sky is: it turns with the view and doesn't move as you
walk, so looking up through two openings side by side shows two different skies at once. It's
drawn unshaded, as the level's sky is. The editor's 3D view leaves those tiles' ceilings open
but doesn't draw their skies.

The level is made by `tools/make-skies-demo.ps1`. Edit it and run it again:

```
powershell -ExecutionPolicy Bypass -File examples/tools/make-skies-demo.ps1
```

With cheats on, `where` shows the ceiling index and sky of the tile you're on.

## Particles Demo (`mods/particles-demo`)

**Particle effects** (it replaces Floor 1): a dim hall full of them, from YAML, actor classes,
a switch and Lua. Particles are only for show: drawn on each machine alone, they can't hurt
or block anything, and those in the air aren't saved. Options → Video → Particles (Off, Low,
Medium, High) sets how many there are; the count's at the top left of the view.

```
PFWolf.exe --file particles-demo
```

- **The hall** you start in: four braziers throwing up glowing embers and smoke in their own
  flickering light, two barrels smoldering by turns, and a magic orb circling the blue pillar.
- **The rocket gallery,** north: a launcher in its west wall fires rockets along it while
  you're in sight, each with a smoke trail, bursting into sparks on the east wall.
- **The fountain,** south-west: water thrown up out of a well, splashing where it lands.
- **The steam grates,** south: steam out of the floor. The valve on the wall behind them
  shuts it off, and on again.
- **The treasure nook,** west: crosses that sparkle as they're picked up.
- **The guard room,** west: guards that bleed when they're hit and leave gibs when they die.

### What's in it

- `particles.yaml`: the particle types (how each looks and moves: shape, size, colors over
  its life, gravity, drag, what it does on meeting a wall or the floor, how it's blended) and
  the emitters that throw them out (how many, which way, how fast). Embers and sparks are
  `additive`, so they glow; the smoke and steam are `translucent` and `fade`; the brazier's
  smoke is Wolf3D's own rocket smoke sprite (`shape: sprite`, `SMOK` `A-D`, growing with
  `scale-end`); the water leaves a `Splash` of droplets as it dies (`on-death`).
- `actordefs/particles-demo.yaml`:
  - `Brazier` (960): its `particles` property, `BrazierEmbers, BrazierSmoke`, runs all the time.
  - `SteamVent` (961): pfwolf-pk3's `ParticleEmitter` (an unseen spot) running `SteamJet`.
  - `Fountain` (962): Wolf3D's well with water, running `FountainJet`.
  - `SmokePot` (963): Wolf3D's barrel, its two states taking turns, one with `particles:
    PotSmoke` and one with `particles: none`.
  - `RocketLauncher` (964, `in-wall: true`) and `TrailRocket`: the rocket's `particles` is its
    trail (`RocketTrail`, `angle: 180`: out of its back); its Death state stops it
    (`particles: none`) and bursts into sparks (`A_SpawnParticles("RocketBlast")`).
- `mapdefs/walls.yaml`: the valve (174 and 175), whose `A_StopEmitter("SteamJet")` and
  `A_StartEmitter("SteamJet")` work on the actors with its tag (1, the grates'). Saved games
  keep what they leave.
- `mapdefs/flats.yaml` and `flats/PDGRATE.png`: the grates' floor; `sprites/PDFR*.png`: the
  brazier.
- `scripts/particles-demo.lua`: blood (`game.ondamage`, `victim:particles("BloodSpray", ...)`
  sprayed away from the attacker), gibs (`game.onkill`), treasure sparkles (`game.onpickup`,
  `game.particles`), the orb (a `game.emitter` made in `game.onlevel` and moved round the
  pillar with tag 2 in `game.ontick`) and the count (`game.onhud`, `game.particlecount`).

The level, the brazier and the grate are made by `tools/make-particles-demo.ps1`. Edit it and
run it again:

```
powershell -ExecutionPolicy Bypass -File examples/tools/make-particles-demo.ps1
```

With cheats on, `emitters` lists the actors running emitters (and why), `particles` the types
and emitters there are, and `particle Sparkle` throws one out in front of you. In the editor,
a thing that throws particles out has a pink `*` on the map.

## Fonts Demo (`mods/fonts-demo`)

**Every kind of font and font effect** (Wolfenstein 3D; it changes no level): shadows,
gradients, outlines and glows, a font file, picture sheets and a picture per character. See
them in **Options → Font Gallery**, over the view as you play, and in the pickup messages.

```
PFWolf.exe --file fonts-demo
```

- **The Font Gallery** (Options → Font Gallery): a page each for shadows, gradients, outlines,
  glows, picture fonts and a Label's own settings. Each line is printed in a font, with what
  makes it beside it. Enter goes on to the next page, Escape back a page; the last page's item
  is a two-page article on where it all is.
- **In play:** six of the fonts down the left of the view and the level's clock in
  seven-segment digits at the top right (`fonts` in the console hides and shows them), a
  greeting in the mod's own message style as each level starts, and the pickup messages in
  its replacement HudMessage font.

### What's in it

- `fonts.yaml`, merged into the game's fonts font by font:
  - `shadow`: `FdShadow` (`{}`), `FdShadowDeep` (2 pixels), `FdShadowBlue` (straight down, in
    blue), `FdEngraved` (up and left, in white), `FdShadowSmall` (on SmallFont).
  - `gradient`: `FdGradient` (`{}`), `FdGradientStrong`, `FdGradientFlip` (dark at the top),
    `FdGradientShine` (only lightening). Made from the text's color, so one font shades any color.
  - `outline`: `FdOutline` (`{}`), `FdOutlineWhite`, `FdOutlineThick` (2 pixels),
    `FdOutlineRound` (`diagonals: false`), `FdOutlineSmall`.
  - `glow`: `FdGlow` (`{}`), `FdGlowYellow`, `FdGlowWide` (radius 4, strength 80),
    `FdGlowFaint`. `FdEverything` has all four effects at once.
  - Types: `FdCaps` (SmallFont with `upper-case`); `FdItalic` (`vga` from a Wolf3D-format font
    file, `fonts/FDITALIC.fnt`); `FdDots` (`sheet`, `colorize`, `proportional`, `first-char`,
    `spacing`, `space-width`, with a gradient); `FdGold` (`sheet` in its own colors, fixed
    width, `chars`, `advances`, and `transparent` keying out its magenta background so its
    shadow is letter-shaped); `FdLed` (`graphic`: `pattern` `FDLED{code:000}`, `glyphs` for the
    colon, `advances`, `cell-width`); `FdLedTinted` (the same pictures colorized, with
    `transparent` dropping the unlit segments).
  - `HudMessage`: replaces the game's message font (SmallFont with a shadow) with an outlined,
    shaded one.
- `menudefs/options.yaml`: laid over the Options menu, adding the Font Gallery item
  (`action: CP_Menu`) and making its window (id `window`) a row taller.
- `menudefs/fonts-demo.yaml`: the gallery's own menu; `font: FdGradient` shades its items.
  `menudefs/fonts-demo-*.yaml`: the pages, made of Labels with `font` and `color`. The Label
  Settings page gives plain LargeFont its effects with a Label's own `shadow`, `shadow-x`,
  `shadow-color`, `gradient-top`, `gradient-bottom`, `outline-color`, `outline-thickness`,
  `glow-color` and `glow-radius`, and takes a font's own shadow away with `shadow: false`.
- `hud-messages.yaml`: the `FontsDemo` message style, printing in `FdOutline`.
- `scripts/fonts-demo.lua`: the fonts over the view (`game.onhud`, `game.drawtext`,
  `game.textwidth`), the `fonts` command (`game.command`) and the greeting (`game.message`
  with the style).
- `texts/FDHOWTO.txt`: the article; `game-info.yaml` turns the messages over the view on.

Glows fade into the background color behind the text (in menus, the window's), drawn in solid
colors, so they belong on plain backgrounds: the script leaves them off the 3D view.

The font pictures, the font file and the gallery's pages are made by
`tools/make-fonts-demo.ps1`. Edit it and run it again:

```
powershell -ExecutionPolicy Bypass -File examples/tools/make-fonts-demo.ps1
```

## Transitions Demo (`mods/transitions-demo`)

**Every screen transition** (Wolfenstein 3D, replacing Floor 1): a gallery of panels, one for
each fade style, and the game's own fades each set to a different one.

```
PFWolf.exe --file transitions-demo
```

- **Two halls, no doors between them.** The Hall of Cuts (blue stone, steel panels) and the
  Hall of Fades (red brick, brass panels) each have 17 panels, one per style, with a picture of
  the style half way through and its name. Use a panel and you go to the same panel in the
  other hall:
  - from the **Hall of Cuts**, the view after comes in straight over the one before
    (`game.transition`);
  - from the **Hall of Fades**, the screen goes out to black and comes back in the same style
    (`game.fade`).
- **The styles:** `palette` (every color steps together; between two pictures it's a plain
  cut), `fizzle` (Wolf3D's death fizzle), `melt` (DOOM's columns), `mosaic` (SNES blocks),
  `crossfade`, `dither` (an 8x8 ordered dither), `burn` (blotches burning away with ember
  edges), `iris` (a cartoon's circle), `doors` (steel elevator doors shut and part), `crt` (an
  old TV off to a line and a dot, and back on), `clock` (a clock hand's sweep), `spiral`
  (blocks spiralling in), `wipe-left`, `wipe-right`, `wipe-up`, `wipe-down` (a soft edge
  sweeping across) and `blinds` (venetian slats turning over). Iris, doors and CRT shut on the
  old picture and open on the new one.
- **The game's own fades** (`game-info.yaml`): between screens the screen burns away
  (`fades: screen: style: burn`), the control panel crossfades (`fades: menu: style`), a level's
  first view opens in an iris (`fades: level: style`), and being killed melts the view into red
  (`fades: death: style`). The guard room off the Hall of Fades will show you that one; the
  elevator at its east end ends the level.
- `fadetics 140` in the console slows the panels down (70 tics a second; 50 to start). The
  `fade <style> [tics]` console command fades the view out and in in any style, anywhere.

### What's in it

- `game-info.yaml`: the four fade styles and their lengths (`-tics`).
- `mapdefs/walls.yaml`: the panels, walls 160-176 (steel) and 177-193 (brass);
  `mapdefs/triggers.yaml`: object 970 on each panel's tile, a use trigger running
  `A_TeleportTag("beside", ...)`, which takes you to the other tile with its tag. Each style's
  two panels share a tag (the tag plane, plane 4): palette is 1, blinds 17.
- `scripts/transitions-demo.lua`: `game.onuse` picks the panel's style by its tag before its
  trigger moves you, and calls `game.transition(style, tics)` or `game.fade(style, tics)`;
  `game.message` (keyed, so it shows with messages off) names it; `game.command` adds
  `fadetics`.
- `textures/TDCUT01-17.png`, `TDFADE01-17.png`: the panels; `maps/MAP01.wad`: the gallery.

A script can use any style: `game.fade(style[, tics[, color]])` fades out to a color (black)
at once and back in after the tic, so what the script does meanwhile happens out of sight;
`game.transition(style[, tics])` brings the next frame in over the one on screen.

The panels, their walls and the level are made by `tools/make-transitions-demo.ps1`. Edit it
and run it again:

```
powershell -ExecutionPolicy Bypass -File examples/tools/make-transitions-demo.ps1
```

## Animated Title (`mods/animated-title`)

**Title screens that move** (Wolfenstein 3D): a spotlight that finds the logo, then a castle at
night with searchlights, banners, torches and a blinking "press a key". It's all pictures and
YAML: no level, no script.

```
PFWolf.exe --file animated-title
```

- **The intro** (in place of Wolf3D's notice and rating screen): on a black screen a spotlight
  crosses the logo, showing it a piece at a time, comes back to the middle and opens out over all
  of it, and the logo flashes white. One full-screen animation of 48 frames that plays once and
  holds its last; the screen stays up until it has played, then a second and a half more. A key
  skips on.
- **The title**, eight pictures drawn over each other, five of them animated:
  - the night sky with two searchlights sweeping it out of step (64 frames);
  - the logo, over the sky (a still picture);
  - the castle wall, the sky showing between its battlements (a still picture with see-through
    gaps);
  - two banners in the wind: one animation drawn twice, so they wave together (12 frames);
  - two torches: two animations made of the same 8 frames, in a different order and at a
    different speed, so they don't flicker in step;
  - "PRESS A KEY", on for 40 tics and off for 25: a frame can give its own tics, and "off" is an
    empty picture.

  Then Wolf3D's credits, high scores and a demo, and round again.

### What's in it

- `animdefs/animated-title.yaml`: the animations. Each is a picture name that stands for its
  frames, `tics` each (70 a second). `stop` as the last frame plays it once and holds the last.
- `game-info.yaml`: `title-sequence`, the screens. A screen's `pics` are drawn in order, each
  over the ones before, at its `x`, `y`; any of them can be an animation. Things to know:
  - A title screen's animations start from their first frame as it finishes fading in, every
    time it's shown, whatever else has been going on.
  - `until-animation-ends: true` keeps a screen up until its play-once pictures have played,
    then for its `seconds` more on their last frames.
  - The screen's drawn again every tic, so the pictures that change need still ones behind them
    (here the sky and the wall); a frame's see-through pixels show what was drawn first.
- `graphics/AT*.png`: 136 pictures: the intro's frames `ATREV01-48`, the sky's `ATSKY01-64`, the
  banner's `ATBAN01-12`, the flames' `ATFLAME1-8`, the logo, the wall, `ATKEY` and `ATBLANK`.
  PNGs' colors snap to Wolf3D's palette as they load, so smooth shades come out banded, and a
  navy with much red in it turns purple.

The pictures and the animdefs file are made by `tools/make-animated-title.ps1`: the frame
counts, timings and drawings are all there. Edit it and run it again:

```
powershell -ExecutionPolicy Bypass -File examples/tools/make-animated-title.ps1
```

## Swarm Demo (`mods/swarm-demo`)

**A stress test, for fun** (Wolfenstein 3D): Floors 1 to 3 become open fields packed with far
more enemies than Wolf3D ever allowed (it stopped at 150 actors). See how the engine copes.

```
PFWolf.exe --file swarm-demo
```

It replaces Floors 1 to 3 like the other level demos, so switch on only one of them at a time.

| Floor | Level | Field | Enemies |
| --- | --- | --- | --- |
| 1 | The Courtyard | 64x64 | 1,000 |
| 2 | The Parade Ground | 128x128 | 5,000 |
| 3 | The Endless Army | 256x256 | 20,000 |

- You start in a small blue-stone fort at the middle of the west wall, with ammo boxes and first
  aid kits. Its door opens onto the field.
- Each field is a single area, so **one shot wakes the whole army**. Stone pillars give a little
  cover. Guards mostly, then SS, dogs, officers and mutants, one to a tile, facing every way.
- The way out is an elevator in the middle of the east wall, on the far side of them all.
- You start with the chain gun and 999 bullets, and the ammo counter has three digits.

What to expect (measured on a Release build at 320x200): the levels load in a second or two, and
Floor 3 with the chain gun going, its whole army awake, still runs at about 60 frames a second
(16 ms a frame on average, the enemies' thinking about 7 ms of it). The swarm found the engine's
limits when it was first made, and they were fixed for it:

- Every sight check went through the whole actor list looking for wall sprites in the way, so a
  frame on Floor 3 took nearly 4 seconds. The level's wall sprites are now kept in a list of
  their own, as are its items (which an enemy reaching a tile checks for something to pick up).
- Every enemy's think made garbage (lists of the players): 850 KB a frame on Floor 2, now a few
  KB.
- Only 250 sprites were drawn at once, and the first 250 in the actor list won, so soldiers right
  in front of you could go undrawn. Now the nearest 1,024 are drawn, sorted rather than picked
  one at a time.

`perf 1` in the console times every frame from then on, and `perf` shows the breakdown (cheats
on for `god`: `--cheats`).

### What's in it

- `maps/MAP01.uwmf`, `MAP02.uwmf`, `MAP03.uwmf`: the levels, in UWMF text (see the
  [Big Map Demo](#big-map-demo-modsbigmap-demo) for the format). Each thing is on one line, but
  20,000 of them still make Floor 3 a 3 MB file.
- `actordefs/swarm.yaml`: `Player` with `extend: true`, so only the properties given change: the
  chain gun and 999 bullets at the start (`player.startitem`), and room for them
  (`player.maxamount`). `ClipBox` too, for its picture: the ammo box's own is Spear of Destiny's,
  so in Wolf3D it's drawn as a clip.
- `statusbar.yaml`: the ammo number, three digits wide and a digit further left.
- `game-info.yaml`: the floor and ceiling colors, and longer par times.

The levels are made by `tools/make-swarm-demo.ps1`. The sizes, enemy counts, the army's mix and
the random seeds are at the top and bottom of it. Edit it and run it again:

```
powershell -ExecutionPolicy Bypass -File examples/tools/make-swarm-demo.ps1
```

## Gimmicks Demo (`mods/gimmicks-demo`)

A dark level that replaces Floor 1 (Wolfenstein 3D only) showing three power-ups and two
enemies with a trick to them: Morphine halves the damage you take, Night Eyes lets you see in
the dark, Focus slows the enemy while you move as ever; a flamethrower trooper's tank goes up
when he's shot in the back, and an informant runs for the alarm. It's YAML, a level and a
small script.

```
PFWolf.exe --file gimmicks-demo
```

It replaces Floor 1 like the other level demos, so switch on only one of them at a time.

- **The start room:** Morphine (a blue first aid kit), Night Eyes (a green cross) and Focus
  (a cyan chalice), and a first aid kit. Each power-up counts down at the top right.
- **The troopers' room:** two flamethrower troopers in scorched orange. One stands with his back
  to the door: shoot him and his tank sparks, kill him and it goes up, burning anything within
  two tiles. The other faces you and dies as a guard does, unless you get round behind him.
  Focus makes their flames crawl.
- **The hall:** an informant in a grey coat at the far side. Once he sees you he runs for the
  alarm in the far corner. You can shoot him on the way; a hit he lives through doesn't stop
  him. If he gets there, the guards in the exit room, deaf to your shots till then, come for you.
- **The exit room,** past the hall.

### What's in it

- `actordefs/gimmicks-demo.yaml`: `Morphine` (`powerup.damagefactor: 0.5` and
  `powerup.endhealth: -5`), `NightEyes` (`powerup.nightvision`, `powerup.viewtint`), `Focus`
  (`powerup.timescale: 0.4`), `FlameTrooper` (a `Guard` with `BackPain` and `BackDeath` states,
  `back.angle: 60`), `AlarmInformant` (a `Guard` whose `Chase` runs
  `A_RetreatTo("AlarmPoint", 0, 2048, "shootable")`, with `RetreatPain` and a `Retreated` state
  that runs `A_Alarm`) and `AlarmPoint`.
- `translations.yaml`: the power-ups', the trooper's and the informant's colors.
- `hud-messages.yaml`: `PowerupTimer`, where the power-ups count down.
- `mapdefs/things.yaml`: objects 560 to 566.
- `scripts/gimmicks-demo.lua`: a hint as the level starts, and a word as each power-up wears off.
- `game-info.yaml`: turns messages over the view on, and makes the level dark.
- `maps/MAP01.wad`: the level, built by `tools/make-gimmicks-demo.ps1` from an ASCII layout:

  ```
  powershell -ExecutionPolicy Bypass -File examples/tools/make-gimmicks-demo.ps1
  ```

## Minecart Demo (`mods/minecart-demo`)

A cave that replaces Floor 1 (Wolfenstein 3D only) with an enemy **on rails**: a guard in a
minecart who goes round his track whatever else he's doing, rolling on while he aims, fires,
flinches and dies. It's YAML, a level, art a script draws, and one small Lua action.

```
PFWolf.exe --file minecart-demo
```

It replaces Floor 1 like the other level demos, so switch on only one of them at a time.

- **The start room:** the door north leads up to the track.
- **The cavern:** two carts go round one loop, in and out of a tunnel down the west side. Each
  guard shoots at you whenever he has a clear line within 12 tiles, whichever way he's going.
  Stand on the rails and a cart stops against you until you move. Kill its guard and the cart
  runs on a few tiles and stays there, in your way and the other cart's. There's ammo and a first
  aid kit in the middle.
- **The exit** is across the track on the east side.

### How it works

What moves an actor is its frames' `think`, not its state. `T_Path` walks an enemy along the
patrol arrows, so an enemy with `think: T_Path` on every frame of every state never leaves them.
Shooting is a frame's `action`, which it can have as well as a think. To make one of your own:

- **Give it the `BLIND` flag.** Without it `T_Path` looks out for the player, sends the enemy off
  to chase them, and stops the game with an error once it's been roused.
  `A_JumpIfInSight("Fire", 12)` does the looking instead.
- **Don't call its shooting state `Attack`.** An enemy in a state of that name is drawn turned to
  whoever it's after, which would turn the cart on its rails. In any other (`Fire` here) its 8
  views show the way it's going.
- **`KEEPTILEONDEATH`** lets it roll on to the next tile as it dies rather than jump back to the
  one it's over. It doesn't make the dead cart block anything: that's **`KEEPSOLID`**.
  **`NOKNOCKBACK`** keeps shots from shoving it off its track.
- **Stop a `KEEPSOLID` one in the middle of a tile.** An enemy holds one tile at a time, so a cart
  left between two would have the next park halfway inside it. `A_StopOnTile("Wreck")`, the
  demo's Lua action, rolls it to the middle of the tile it's heading for and stops it there.
- **Leave a way round the track.** A wreck is there for good, so what the player has to reach
  mustn't be through a gap one cart can fill.
- **Put an arrow on every tile of the track,** not only at its corners. Blocked on a tile with an
  arrow (by another enemy, say) it tries again till the way's clear; on one without, it stops for
  good. A tile holds one object, so start the enemy on a siding beside the loop, as here.

It goes from the middle of one tile to the middle of the next, so it turns sharply however the
rails are drawn, and the cart and its rider are one actor: nothing in the engine can seat one
actor in another that moves. While a cart waits for another to move on, it's drawn from the front.
With you in front of one, the next can roll up into it: an enemy holds the tile it's heading for,
even when you're keeping it from getting there.

### What's in it

- `actordefs/minecart-demo.yaml`: `MinecartGuard`.
- `scripts/minecart-demo.lua`: `A_StopOnTile`.
- `mapdefs/things.yaml`: objects 1000 to 1003, the cart facing east, north, west and south, with
  `patrol: 1` so it sets off as the level starts.
- `mapdefs/flats.yaml` and `flats/`: dirt, and the rails for each way the track crosses a tile.
- `sprites/`: the cart (`MCRT`) rolling, aiming, firing, hit, dying and empty, from 8 sides in
  five files a frame (`MCRTA2A8.png` is view 2, and mirrored view 8).
- `maps/MAP01.wad`: the level.

The pictures (placeholders), `mapdefs/flats.yaml` and the level are made by
`tools/make-minecart-demo.ps1`. The level is an ASCII layout in it, with the track drawn as arrows
(`>>>v`); the script follows them to place the patrol arrows and lay the rails. Edit it and run it
again:

```
powershell -ExecutionPolicy Bypass -File examples/tools/make-minecart-demo.ps1
```
## Two Weapons Demo (`mods/two-weapons-demo`)

You can carry **only two weapons**, besides the knife. Walk up to a third and it stays on the
floor: press **Use** to swap the one in your hand for it. With a pistol, a **shotgun**, a **scoped
rifle**, a **bazooka**, and Wolf3D's machine gun and gatling gun to choose from, on a level
(replacing Floor 1) whose rooms each suit a different one. A new game asks for the two to start with.

```
PFWolf.exe --file two-weapons-demo
```

It replaces Floor 1 like the other level demos, so switch on only one of them at a time. The limit
works on every level.

- **The armory:** a shotgun, a machine gun and a scoped rifle, with their ammo. Stand at one and
  press Use to swap for it. (Started with `--warp MAP01`, you have the pistol and one free place, and
  the first you walk over is yours.) The one you put down lies there with the rounds left in it, so you can change your mind.
- **The long hall:** SS at the far end, for the rifle (hold **Z** to zoom).
- **Close quarters:** dogs and guards among pillars, for the shotgun.
- **The store:** a bazooka, a gatling gun, and ammo for everything.
- **The last hall:** SS in a knot. The exit is east of it.

**G** drops the weapon in your hand. The status bar shows the other one under it, half its size.

Every SS leaves its machine gun, to swap for when you run dry. The keys are 7 (shotgun), 8
(bazooka) and 9 (rifle).

### What's in it

- `game-info.yaml`: `weapon-limit: { count: 2, swap: use }`, which is all the limit takes (the
  [Weapon states](https://www.littleagames.com/pf-wolf/docs/latest/manual/weapons) page has its
  other settings), `loadout`, the weapons to pick from, and messages over the view on.
- `statusbar.yaml`: `other-weapons`, the other weapon's picture.
- `actordefs/weapons.yaml`: the three weapons and their ammo, made as the Arsenal Demo's are, and a
  `Spawn` state for Wolf3D's `Pistol`. Without one it would be gone once you swapped it away.
- `mapdefs/things.yaml`: objects 1000-1005, the weapons and their ammo, for any level to place.
- `sprites/`, `graphics/` and `sounds/`, all named `TW...`, and `maps/MAP01.wad`.

The pictures and sounds are **Midnight Assault's**, copied by `tools/make-two-weapons-demo.ps1`,
which also builds the level. Edit it and run it again, giving it the pk3 if it isn't where the
script looks:

```
powershell -ExecutionPolicy Bypass -File examples/tools/make-two-weapons-demo.ps1 [-MidnightAssault <path to midnight-assault.pk3>]
```

## Multiplayer modes and arenas

Playing with others, the host picks how (the lobby's Game row): Co-op, Deathmatch, Team
Deathmatch, Capture the Flag, Heist, Domination, King of the Hill or Horde. The team modes put
everyone on red or blue (the lobby's Color row becomes Team) and drawn in their team's color;
teammates can't hurt each other. Each mode's limit (frags, captures, loot lead, points, waves) and
time limit are on the Rules screen. What each one is, in short:

- **Capture the Flag**: run over the other team's flag, bring it to your own while yours is home.
  A carrier who dies drops it; the other team takes it on, yours sends it home (or it goes home
  by itself after 30 seconds).
- **Heist**: a tug of war over treasure. Each piece taken pulls the rope its worth toward your
  team (its actordefs `heist.value`, else a hundredth of its score: cross 1, chalice 5, chest
  10, crown 50); the first team to pull it the limit their way wins, or whoever has it their way
  when time runs out. Keys aren't given: the best loot is behind locked doors.
- **Domination**: three control points; a team alone on one takes it over (3 seconds, faster
  with more of them), and each one held scores a point a second.
- **King of the Hill**: one hill at a time; the team alone on it scores a point a second, and
  the hill moves to another spot every minute.
- **Horde**: everyone together against waves of enemies (game-info `horde:`, Wolf3D's are
  mutants), with breaks between when the dead come back. Everyone dead at once ends it. An
  arena can send its own waves: a `horde:` block (laid out as the top-level one) in its own
  `maps:` entry is used on that map only, so a map pack doesn't change Horde on anyone else's
  maps. A game with no waves of its own still offers Horde for such an arena.

The arenas are game-info maps with `deathmatch: true` (made by `examples/tools/make-deathmatch-maps.ps1`).
Wolf3D's are the Multiplayer mod's (`multiplayer-pk3/maps/wolf3d/` and
`multiplayer-pk3/gamepacks/wolf3d/game-info.yaml`: DM01 Four Corners, DM02 Hell's Highways, DM03-DM04, HE01, PH01, PH02), so
without the mod every mode starts on an episode, as Co-op does.
An arena with no `modes:` list is one for every mode but Heist: the modes find spots for their
flags, points and spawns on any map. `modes: [heist, team-deathmatch]` makes it an arena for those
only (HE01, The Vault). Map things for them (pfwolf-pk3 `mapdefs/wolf3d`), all optional:

- 430-433 red team starts and 434-437 blue (facing north, east, south, west)
- 440 red's flag, 441 blue's flag, 442 a control point, 443 a spot the hill can be,
  444 where Horde's enemies come in

With cheats on, `addplayer` then `gamemode <mode> [limit]` tries a mode alone (`setteam
<red|blue> [n]` moves a player), and `match` shows the score and where each mode's things are.
