---
title: Textures and sprites
order: 3
---

# Textures and sprites

**Resources → Textures and sprites…** (F6) lists every picture the game has: wall textures, flats,
sprites and pictures (title screens, the status bar, menus), from its data files, pfwolf.pk3 and
the mods. It opens on what the palette has picked, and stays open beside the map.

## Finding a picture

The list can be narrowed by kind (wall textures, flats, sprites, pictures), by **In use**, **Not in
use** or **From the mods**, and by name or by what uses it: *guard*, *door 90*, *floor flat*. A
picture in use is one a mapdefs wall, door or flat, an actordefs class or a level's sky shows.

Picking one shows it big, with:

- **Where it comes from**: each place that has a picture of that name, the last being the one the
  game uses (a mod's over pfwolf.pk3's over the data files');
- **Used by**: what shows it. *Use in palette* (or a double-click) picks that wall, door, flat or
  thing to put down on the map; *Show in Actors* opens an actor class that shows it (a sprite's
  frames, a status bar face) in the [actor window](./actors).

A sprite frame drawn from eight sides shows one at a time: ◀ and ▶ (or , and .) turn it, 1 facing
you and 5 away. An animation (animdefs) plays as the game plays it, 70 tics a second, and its frame
strip goes to a frame. The background behind a sprite's see-through pixels, the zoom and the
palette it's shown in can be changed; a picture the game shows in a palette of its own (a title
or end screen) is shown in that one.

## Picture sizes

A wall texture always spans one tile across, with square pixels: 64 wide as the game's own, or
128 or 256 wide for a sharper one. A story is as many rows as it's wide, so 64x64 and 128x128 are
both one story, and 64x128 and 128x256 both two (a tall wall); one shorter than a story repeats up
it. A flat always covers one tile: 64x64, or 128x128 and 256x256 for sharper ones. Under a wall
texture the browser says how many stories tall it is, and for a wider one how many pixels make a
story. The [Hi-Res Demo](../../../examples/README.md#hi-res-demo-modshires-demo) has the same
pictures side by side at each size.

A sprite is drawn a 64th of a tile to each of its pixels, so a 128x128 one is a thing twice the
size. For a sharper one the size of the game's, give it a **scale** in a `spritedefs/` file: how
many of its pixels make one of the game's, by the sprite's 4 letters (every frame of it) or by one
frame's name, which wins:

```yaml
# spritedefs/sharp.yaml
scales:
  GARD: 2       # every guard frame: 128x128, drawn the size of 64x64
  VASEA0: 4     # this one frame: 256x256
```

Any number above 0 does; a sprite listed nowhere is 1. A mod's scales are merged into the game's
one by one, and `GARD: !remove` takes one out. The [Definitions window](./definitions)'s
*Sprite scales* page edits them. The details under a sprite give its scale, the
entry it comes from and the size it's drawn, or what's wrong with the entry (a scale that isn't a
number above 0, or a name no sprite has). Its offset stays in its own pixels. The 3D view and the
actor browser show it the size the game draws it.

A sprite's **offset** is the point it stands on the floor by, from its top-left: Wolfenstein 3D's
stand on 32, 64 (one with a scale, on 32, 64 times it). *Set* writes another into the sprite's PNG
(its `grAb` chunk, as ZDoom and SLADE keep it), in its mod or, for the game's own, in a mod picked.

A sprite file named for two views, `GARDA2A8.png`, gives the first as it's drawn and the second
mirrored ([Actor states](../actor-states)). *Add…* and *New…* take such a name, and the details say
which view shares the file. Changing the first view changes the file, so both. Changing the
mirrored one (its pixels, offset or picture) gives it a file of its own, `GARDA8.png`, and leaves
the other alone; deleting that file brings the mirrored view back. *Rename…* and *Delete* on a
shared file are for both views. Renaming a new sprite's `BOSSA2` to `BOSSA2A8` makes one file do
for the two, when nothing is named `BOSSA8` yet.

## Changing pictures

| Button | What it does |
| --- | --- |
| Add… | Puts PNG or BMP files in a mod as wall textures, flats, sprites or pictures, named by their file names |
| New… | Draws a new picture in the pixel editor; saving puts it in a mod |
| Edit pixels | Draws on the picture in the pixel editor |
| Edit outside | Opens it in a paint program (*Paint program ▾* picks which) |
| Replace… | Puts a PNG or BMP in its place: over its file in its mod, or, for the game's own, as a file of that name in a mod |
| Rename… | Renames a mod's own picture (what uses it by its old name doesn't follow) |
| Delete | Takes a mod's own picture out of its mod; the game's own of that name shows again |
| Export PNG… | Saves it as a PNG, in the palette it's shown in |
| Copy name | Copies the name of what's showing: the side or frame, `GARDA3` |

A picture of the game's own is never changed where it is: the new one goes into a mod, under the
same name, and shows in place of it. Pictures go in a mod's `textures/`, `flats/`, `sprites/` or
`graphics/` folder.

The game draws a picture's colors in the nearest its palette has, so shades the palette hasn't can
run together. *Add…* and *Replace…* warn when a file has any: how many, how many colors are left,
and, when another palette the game knows has them all, which it is and the colors to change in the
[palette browser](./palettes) to keep them. A sprite from Spear of Destiny, say, has two dark greens
(166 and 167) that are violets in Wolfenstein 3D's palette. The file keeps its own colors in the
mod, so they come back when the palette has them. An 8-bit BMP wall, flat or picture is read by its
color numbers instead, and shows whatever the game palette has there: use a PNG to have its colors
matched.

While a picture is open in another program, the browser watches for it being saved there and
offers to **Bring it in**, in place of the one it was opened from; *Bring saves in at once* does it
each time, and *Stop watching* lets them all go.

## The pixel editor

*Edit pixels* and *New…* open the pixel editor: the picture drawn in the game palette, the left
button in one color and the right in another.

| Tool | Key | What it does |
| --- | --- | --- |
| Pencil | B | Draws |
| Eraser | E | Makes pixels see-through (not on a wall texture, which has none) |
| Fill | F | Fills the joined pixels of the color clicked; with Ctrl, every pixel of that color |
| Picker | I | Picks a pixel's color: the left button for the left color, the right for the right |

Click a color for the left button, right-click it for the right; X swaps them, and dots mark the
colors the picture uses. *See-through* draws see-through with the left button. + and - zoom,
*Grid* shows the pixels' edges, and a sprite's offset shows as a cross. Ctrl+Z and Ctrl+Y undo and
redo.

A picture the game shows in a palette of its own can be drawn in that one: its pixels keep their
color numbers, and it's saved in the game palette's colors, which the game matches back. **Save**
(Ctrl+S) writes a PNG into its mod, or, for the game's own or a new picture, into a mod picked.
