---
title: Your own textures and sounds
order: 10
---

# Your own textures and sounds

In this tutorial you give the castle keep a wall of its own and a new noise for its lever. The game
finds a mod's pictures and sounds by their file names, so most of the work is making them.

Carry on in the `castle-keep` mod from [Your own episode](./your-own-episode), though all you need
is a mod with a level in it.

## 1. Draw a wall

A wall texture is a 64x64 picture, a PNG. It repeats along the wall, so its left edge should meet
its right one.

You need two, a light and a darker one. Wolfenstein 3D has no lighting of its own: walls facing
north and south show the light one, walls facing east and west the dark one, and that's what makes
corners stand out.

Draw them in a paint program, or in the editor: *Resources → Textures and sprites…* (F6), then
**New…**. Call them `KEEPWAL1` and `KEEPWAL2`. For the dark one, take the first and darken it by
about a third. They go in the mod's `textures` folder:

```
castle-keep/
  textures/
    KEEPWAL1.png
    KEEPWAL2.png
```

**Add…** in the same window puts a PNG you already have in the mod, and warns if it has colors the
game's palette can't show. The game draws each in the nearest color it has. For a sharper wall,
make it 128x128 or 256x256 ([Picture sizes](../editor/art#picture-sizes)).

Use art you made or have permission to share. That rules out pictures exported from the games.

## 2. Make it a wall

A texture isn't on any map until a wall number shows it. In `mapdefs/castle-keep.yaml`, add a line
under `walls:`, beside the lever's:

```yaml
  '52': [KEEPWAL1, KEEPWAL2]
```

That's the short way to write a wall: the first texture for its north and south faces, the second
for its east and west ones. Wolfenstein 3D's own walls are 1 to 49, and a number can go up to 255.
50 and 51 are your lever.

## 3. Build with it

Load the game again in the editor, so it reads the new wall, and open MAP61. To change every stone
wall at once, *Edit → Replace…* (Ctrl+H) on the walls plane: from **1** to **52**. Play it (F5).

To change the game's own wall everywhere instead, skip the mapdefs. A picture with the name of one
of the game's shows in its place, so `textures/GSTONEA1.png` and `GSTONEA2.png` replace wall 1's
grey stone on every level. The texture window's **Replace…** does it for you. Sprites, flats and
the menus' pictures work the same way, in `sprites/`, `flats/` and `graphics/`.

## 4. Add a sound

Sounds are WAV, OGG or MP3 files in the mod's `sounds` folder. Record or make a clunk for the lever,
and save it as `sounds/KEEPLEVR.wav`.

What plays a sound asks for it by a longer name, like `doors/open`. `sounds/sound-seq.yaml` joins
the two:

```yaml
sound-info:
  castle/lever: { digitized: KEEPLEVR }
```

`digitized` is the file, without its extension. Now have the lever play it. In
`mapdefs/castle-keep.yaml`, change wall 50's sound:

```yaml
      sound: castle/lever
```

Restart the game and use the lever. Without walking there, type `playsound castle/lever` in the
console.

An entry can do more than name a file: a volume, a pitch that varies, or one of several sounds at
random. [sound-seq.yaml](../../reference/sound-seq) has the fields.

As with textures, a file named like one of the game's replaces it. Its doors open with `DSDROPN`, so
`sounds/DSDROPN.wav` changes every door in the game. The editor's [sound window](../editor/sounds)
(F8) plays them all and says what each is called.

## 5. Add music

A song is an OGG, MP3 or WAV file in the mod's `music` folder, and its file name is its name. With
`music/KEEPSONG.ogg` there, set **Music** to `KEEPSONG` in the level's properties, or in
`game-info.yaml`:

```yaml
maps:
  MAP61:
    music: KEEPSONG
```

It loops, so end it where it can start again.

## When it doesn't show

- The console's [`assetinfo KEEPWAL1`](../../reference/console#assetinfo) says where a picture came
  from, or that there isn't one of that name.
- The game reads a mod as it starts, and the editor as it loads. After adding a file, restart the
  one and load the other again.
- Spelling: the name in the YAML is the file's, without the extension.

## Where next

- [Textures and sprites](../editor/art) covers the art window and the pixel editor.
- The [Hi-Res Demo](../../../examples/mods/hires-demo) shows the same walls at three sizes, and the
  [Patch Demo](../../../examples/mods/patch-demo) hangs pictures on walls.
- The [Music Demo](../../../examples/mods/music-demo) changes the song when the fighting starts, and
  the [Ambience Demo](../../../examples/mods/ambience-demo) gives each room a sound of its own.
