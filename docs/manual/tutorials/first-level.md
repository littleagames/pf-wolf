---
title: Your first level
order: 7
---

# Your first level

In this tutorial you draw a small level in PFWolf Editor and play it: a start room, a guarded hall
and an elevator out. It goes in a mod of its own, `castle-keep`, which the next three tutorials
build on.

You need PFWolf with Wolfenstein 3D's data files. The editor, `PFWolf.Editor.exe`, comes with it.

## 1. Make the mod

Make a folder `castle-keep` in the `mods` folder, with this `modinfo.yaml`:

```yaml
name: Castle Keep
version: "1.0"
author: Your name
description: A short episode of my own.
game-packs: [wolf3d]
pfwolf: ">=0.9.5"
```

Start the editor. Set **Game folder** to the folder `PFWolf.exe` is in and the game to
*Wolfenstein 3D*, add the mod with *File → Add mod folder…*, and press **Load**. Wolfenstein 3D's
levels appear in the list on the left.

## 2. A new level

*File → New level…* (Ctrl+N) asks for a name: take `MAP61`, the first free one, since Wolfenstein
3D's own are MAP01 to MAP60. Then it asks for a size: `24x20`.

You get an open floor walled round. It's easier to start from solid stone and carve rooms out of
it, so fill it in: with **Edit** (top right) on *Walls, doors and floors*, pick wall **1** in the
palette, pick the **Fill** tool (F), and click the floor.

## 3. Carve the rooms

What's under the pointer shows along the bottom, its tile first: `(4, 8)` is the 5th tile across
and the 9th down, since both count from 0.

Pick the **Rectangle** tool (R), with *Outline only* off, and drag three boxes, each with its own
floor from the palette's *Floor* group:

| Room | Floor to pick | Drag from | To |
| --- | --- | --- | --- |
| The start room | Area 1 (108) | 2, 6 | 6, 10 |
| The hall | Area 2 (109) | 8, 4 | 15, 12 |
| The elevator | Area 3 (110) | 17, 7 | 19, 9 |

All these floors look the same. The number says which **area** a room is, and areas are how sound
travels: a guard hears a shot only when an open door joins his area to yours. Give each room its
own area and the hall won't come running at the first shot in the start room. Give two rooms with a
door between them the same one, and the door keeps no sound in. Leave Area 0 (107) out of an
elevator: standing on it, the player takes the level's *secret* exit.

## 4. Doors and the way out

Pick the **Paint** tool (P) and put down single tiles:

- **90 Door, vertical** at `7, 8` and `16, 8`: the wall between the start room and the hall, and
  between the hall and the elevator. A *vertical* door stands in a wall that runs up and down the
  map, for walking through east or west. Its *horizontal* twin, 91, is for a wall that runs across.
- **21**, marked *(switch)*, at `20, 8`: the elevator's switch, in the wall at the far end. Using it
  ends the level. It works from its east and west sides, so face it that way.

A door needs a wall on both sides to slide between, which it has here: the tiles above and below
it are stone.

## 5. Put things in it

Set **Edit** to *Things*. The palette now lists player starts, enemies, items and decorations. With
the Paint tool:

- **Player start, east** at `3, 8`. Every level needs one.
- **FloorLamp** at `9, 5` and `9, 11`.
- **Guard** at `14, 5` and `14, 11`, with **Facing** set to west, toward the door.
- A third **Guard** at `12, 8`, also facing west, with **Skill** set to *Skill 3 and up*. He's only
  there on *Bring 'em on!* and harder.
- **FirstAidKit** at `2, 6`, and a **Clip** at `17, 7`.

Put something in the wrong place? Ctrl+Z undoes it, and the **Erase** tool (E) clears a tile.

## 6. Name it

*Level → Level properties…* (F4) is what the game says and plays for the level. Give it:

- **Name**: `The Guard Room`
- **Music**: `GETTHEM`, the song on Wolfenstein 3D's Floor 1
- **Par time**: `60`
- **Floor number**: `1`

Everything left empty takes the game's usual value, shown faded.

## 7. Check it and play it

*Level → Check level* (F7) lists what's wrong under the map: a missing player start, a door with
nothing to slide into, a room nobody can reach. Pick one to go to its tile. This level should have
none.

Press **Play** (F5). The first time, the editor asks which mod to save the level in: pick
`castle-keep`. PFWolf then starts right on your level. Go through the door, deal with the guards,
and use the elevator's switch. It's the only level so far, so leaving it wins the game.

After a change, F5 saves and plays again. To try one spot, point at it on the map and press
Shift+F5: you start there instead.

## What was saved

Two files are new in the mod:

- `maps/MAP61.wad`, the level itself;
- `game-info.yaml`, with what you typed in its properties:

```yaml
maps:
  MAP61:
    name: "The Guard Room"
    music: "GETTHEM"
    par-time: 60
    floor-number: 1
```

You can write in `game-info.yaml` by hand too. The editor changes only the level's own entry, and
leaves the rest as it is.

Outside the editor, `--warp` starts on the level:

```
PFWolf.exe --file castle-keep --warp MAP61
```

## Where next

- [Doors, keys and tags](./doors-keys-tags) locks the elevator, hides the key, and adds a secret.
- [Editing levels](../editor/levels) covers every tool and plane, and [the 3D
  view](../editor/3d-view) (F3) edits the level from the inside.
- The [Architecture Demo](../../../examples/mods/architecture-demo) and the [Tall Walls
  Demo](../../../examples/mods/tall-walls-demo) are levels to open in the editor and look round:
  diagonal walls, floors and ceilings, arches and skies.
