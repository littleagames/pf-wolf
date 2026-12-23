---
title: Your own episode
order: 9
---

# Your own episode

In this tutorial you turn a level into an episode: a line on the episode menu, a briefing, a second
level in the rain, and an ending. Apart from the new level it's all text files.

Carry on in the `castle-keep` mod from [Doors, keys and tags](./doors-keys-tags).

## 1. A second level

In the editor, *File → New level…*: `MAP62`, `20x20`. This one is a courtyard, so its open floor can
stay as it is. Put down:

- on the walls plane, the elevator switch, wall **21**, at `19, 10`, in the east wall;
- on the things plane, **Player start, east** at `2, 10`, and an **Officer** facing west at `14, 5`
  and another at `14, 14`.

In its level properties (F4): the name `The Courtyard`, music `SEARCHN`, par time `60`, floor number
`2`, cluster `7`, ceiling color `#101018` for a night sky, and weather `rain`. Leave *Next level*
empty. Save it (Ctrl+S) into `castle-keep`.

## 2. Join the levels

Open MAP61 again, and in its properties set **Next level** to `MAP62` and **Cluster** to `7`. Save.

*Next level* is where the elevator goes. A level with none, as MAP62 is, wins the episode when the
player leaves it. A **cluster** groups an episode's levels, and says what's shown when it's won.
Wolfenstein 3D's six episodes are clusters 1 to 6, so 7 is yours.

## 3. Put it on the menu

The editor has been writing the `maps` part of the mod's `game-info.yaml`. Add these two to the
file, beside `maps:`:

```yaml
episodes:
  EP07:
    name: "Episode 7\nThe Castle Keep"
    start-map: MAP61
    key: K

clusters:
  7:
    end-text: KEEPEND
```

- `name` is the menu's line, with `\n` between its two rows.
- `start-map` is the level it starts on.
- `key` jumps to it on the menu.
- `end-text` names the text shown after the win, which you write next.

The file is laid over the game's own, so your episode joins Wolfenstein 3D's six. For a picture
beside it like theirs, put a 48x24 PNG in the mod's `graphics/` folder and name it with `pic-name`.
[game-info](../../reference/game-info#episodes-entry) has every field.

## 4. Write the texts

A text is a file in the mod's `texts/` folder, named for its name. Make `texts/KEEPEND.txt`, the
ending:

```
^P
^C0A
Away

^C00
The gate swings shut behind you.
By the time anyone looks for the
plans, you're over the border.
^P
^C0A
The Castle Keep

^C00
An episode by Your name.
^E
```

and `texts/KEEPSTRT.txt`, the briefing:

```
^P
^C0A
The Castle Keep

^C00
The plans are somewhere in the
keep. Find the gold key, and take
the elevator up to the courtyard.
^E
```

It's the format of Wolfenstein 3D's own help screens. `^P` starts a page and `^E` ends the text;
leave neither out. `^C` and two digits set the color, a number in the palette: `^C0A` is green and
`^C00` black.

The editor's [text window](../editor/texts) (F2) shows each page as the game draws it while you
type, and says what's wrong with it.

## 5. Show the briefing

The ending has its place in `clusters`. The briefing takes a few lines of Lua, in
`scripts/castle-keep.lua`:

```lua
-- The briefing, as the episode's first level starts afresh
game.onlevel(function(reason, map)
  if map == "MAP61" and reason == "new" then
    game.showtext("KEEPSTRT")
  end
end)
```

[`game.showtext`](../../reference/scripting#game-showtext) shows a text as an article, over the
level, until the player leaves it. `reason` is `"new"` only when the level is entered afresh, so it
doesn't come back when a saved game is loaded or the player dies. [Your first
script](./first-script) has more on hooks like this one.

## 6. Play it

Start it as a player would, from the menu:

```
PFWolf.exe --file castle-keep
```

Pick **New Game** and press <kbd>K</kbd>, or go down past Episode 6: the menu scrolls. You get the
briefing, the guard room, the level-end screen, the courtyard, the win screen and your ending.

To see the end without playing through, start on the courtyard with cheats on:

```
PFWolf.exe --file castle-keep --warp MAP62 --cheats
```

and type `exitlevel` in the console.

## 7. Share it

Zip the files inside the `castle-keep` folder (not the folder itself) and rename the zip
`castle-keep.pk3`. Then [add it to the mod catalog](https://www.littleagames.com/pf-wolf/docs/add-a-mod).

## Where next

- [Your own textures and sounds](./textures-and-sounds) gives the keep walls and noises of its own.
- The [Episode Demo](../../../examples/mods/episode-demo) is a finished episode built this way, with
  a menu picture, a night sky and B.J.'s victory run at the end.
- The [Hub Demo](../../../examples/mods/hub-demo) joins levels another way: one in the middle, with
  ways out to three others and back.
- The [Weather Demo](../../../examples/mods/weather-demo) has rain, snow and ash.
