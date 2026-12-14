---
title: Definitions
order: 9
---

# Definitions

**Resources → Definitions…** (F11) edits the definition files the game is made of, as fields or
as YAML: game-info, the game packs, actor classes, map definitions, animations, cropped pictures
(graphicdefs), sprite scales (spritedefs), factions, particles, fonts (the [font
window](./fonts) edits fonts too, drawing each as it changes), the status bar, the message styles, the
level-end screen and the named colors. pfwolf.pk3's own are read-only: a change is saved into a mod, as just
what it changes, and laid over the game's as the game lays mods over it ([How files
combine](../combining-files)).

**Save into** picks the mod changes go to, one of those loaded or *Other mod…*. What's saved is
in the levels, the palette and the rest of the editor once the game's loaded again (*Load the game
again*).

A mod's files kept for one game (`gamepacks/wolf3d/game-info.yaml`, `gamepacks/blake/colors.yaml`)
are read as the game reads them: after the mod's root file, for that game and the games built on
it only. A change goes into the mod's file with the last say on it, so a color the mod's
`gamepacks/wolf3d/colors.yaml` sets is changed there; anything else goes into the root file.
*Take out the mod's change* takes it out of one file at a time, and says so when another of the
mod's files changes it too.

## The pages

The list down the left has the window's pages in groups: **Game** (Game info, Game packs, Language strings, Sounds),
**Levels** (Map definitions, This level's own), **Actors** (Actors, Factions), **Pictures**
(Animations, Cropped pictures, Sprite scales, Particles, Color translations), **Text and screens** (Fonts, Status bar,
Full-screen bar, HUD messages, Intermission, Colors, and for Blake Stone the Presenter and the Elevator) and **Files** (YAML files). Beside a page, **● n**
says how many of its entries are changed and not saved, and **⚠ n** how many of the mods' files
of it don't read as the game reads them (YAML files lists them).

The dimmed names under a group (Aliases, Data file names, Menus) are files the game reads that
have no page of fields yet: picking one opens it in YAML files, the mod's own if the mod being
saved into has one, else the game's. **Menus** opens the menu window as well (Resources →
Menus…), which draws and edits the menus.

**Go to** (Ctrl+P), at the top of the list, finds a page or any entry of any page by name: a
class, a cropped picture, a sprite's scale, a game-info section, a mapdefs entry by its table and
number (`walls 12`). The arrow keys pick one of what's found, Enter (or a click) shows it, and Esc
goes back to the pages.

Each page lists its entries, found by name: game-info's sections, the actor classes, the mapdefs
walls, doors, things and the rest. Picking one shows its fields, each with what it does:

- an actor class shows what it has *From its parents*, as well as its own fields;
  **⟲** empties a field, so the game uses its default, or what's there before the mod;
- **…** picks from the names the game has (a class, a sound, a sprite);
- a list's items can be added (**+**), moved (**↑** **↓**) and taken out (**✕**);
- *Where it comes from* lists the files the entry is made of, and *Edit YAML* shows it as text.

**New…** makes an entry: a class takes the one picked as its parent, and a map definition asks
for its table. **Sprite scales** lists each scale on its own, with its sprite and the frames it
scales ([sizes](./art#picture-sizes)); New… asks for a sprite's 4 letters or one frame's name,
and a scale that isn't a number above 0 isn't saved.

**Status bar** lists statusbar.yaml's parts (the background, the numbers, the face, the keys and
the rest) with where each is drawn. A part shows the fields the game reads for it: the face its
faces and grin, a number its digits, font and box, Blake Stone's heart monitor its heart pictures.
New… lists the parts the game draws; `icon-` and `count-` ask for a name of your own (`icon-heart`
for a picture, `count-medkits` for how many of an item the player has). A part's name the game
doesn't draw is listed with a ⚠, a misspelling most likely.

**Sounds** lists sound-seq.yaml's sounds by the names the definitions and scripts play them by
(`doors/open`): each its digitized, AdLib and PC speaker sound (the game plays the digitized
one if digitized sound is on, else AdLib, else PC speaker), or one of a list at random, or another
sound (alias), with its channel, volume and pitch. A sound says what plays it (a door, a class, a
switch...), its fields' **…** offer the game's digitized, AdLib and PC speaker sounds, and **▶ Play**
plays it as the game would, as it's being edited. A mod's changes go in its sounds/sound-seq.yaml,
but for a game's own sound (Blake Stone's `doors/open`, listed under the game), which wins over
the shared one: that goes in the mod's gamepacks/{pack}/sound-seq.yaml (gamepacks/blake/), laid over
the game's ([combining files](../combining-files)).

**Movies** (Blake Stone and Planet Strike only) is movies.yaml: how the game plays each of its
movies (the JAM logo, the shuttle and Goldfire movies between missions, the ending), by the name
gamepack-info gives its file. A movie shows its first frame, its frames and running time, and
where game-info plays it (the title sequence, an episode's end-movie); its fields are how long each
frame stays up (frame-tics, 70 a second), the palette it's shown in, and the sound each of its sound
numbers plays. **▶ Play** plays it in the art browser, as it's saved (without its fades and sounds).
Planet Strike's ending, in its own palette, is listed under it; its other movies are Blake Stone's.
A mod's changes go in its movies.yaml. game-info's movie and end-movie fields offer the game's movies.


**Full-screen bar** is statusbar-fullscreen.yaml: the status bar's parts drawn over the view
while it's full screen (view size 21). No game has one, so with the view full screen there's no
bar at all until a mod adds a part. New… lists the same parts but the border (there's no view
border in full screen), and a new part starts as the status bar's part of that name, to be moved
where it goes. The background's picture is drawn over the bottom of the view, and its height is
how far up from the bottom the parts' y counts; its overlay and side color aren't read here.

**HUD messages** lists hud-messages.yaml's styles: where messages sit over the view (the anchor,
or Blake Stone's `Status`, the info area), their font, color, how long they stay up and how many
at once. A field a style leaves out comes from its parent, Default for a style without one, and
*From its parents* lists what it has that way. The description says what the game uses a style
for (pickups, locked doors, what killed the player, from game-info's hud-messages). New… asks for
a name and starts the style with the one picked as its parent.

**Intermission** lists intermission.yaml's sections, set or not, as game-info's are: the level-end
screen's music, font and color, BJ, its text (labels) and where each figure goes (values), the
tally's sounds and the bonus points, and the bonus, victory and death cam screens. A game pack
built on another (Spear on Wolf3D) takes what it leaves out of a section from that one, field by
field. The [intermission reference](../../reference/intermission) has what each value name shows.

**Colors** lists colors.yaml's named colors, each with its `#RRGGBB` and a swatch of the palette
color the game draws for it (the closest it has). The description says what the engine draws in
it, for the names it uses itself: the menus' (BORDCOLOR, TEXTCOLOR, HIGHLIGHT...), the view's
border (VIEWCOLOR), the automap's (AutomapWall...) and the multiplayer players' (`player-green`
and the rest); any other is the game's own, for menus, texts, fonts, definitions and Lua to name.
New… asks for a name and starts it as the picked color. A color that isn't `#RRGGBB` would stop
the game loading, so it isn't saved. A color field anywhere in the editor (**…**) offers these
names; `#RRGGBB` and palette indexes can still be typed.

**Language strings** lists the game's words by name (`$MENU_QUIT`, `$ENDSTR1`...): the
shared language/en-us.yaml, then the game pack's own, whose strings win. Menus, messages,
labels, game-info and scripts give a `$NAME` in place of their text. Each line shows the string on
one line (⏎ for a line break) and where it's from: *every game*, the pack's name, or a mod. The
description lists the files that name it. A string no file names is the engine's own text, or a
script's. The text is edited in a box that takes Enter for a new line, as the game breaks it;
`{YESBUTTONNAME}` and `{NOBUTTONNAME}` become the confirm keys. A mod's changes go in its
language/en-us.yaml. New… asks for a `$NAME` and starts from the picked string's text. The game
reads en-us only: other languages' files are left to YAML files.

**Color translations** lists translations.yaml's sprite [color swaps](../sprite-colors.md),
each a list of ranges with a row each (`207:223=102:111`, `#FF0000:#400000` gradients, `%`
desaturations, `below 10` bands). Its line says how many palette colors it changes, and its
picture is the first thing that uses it drawn through it: the player for a player color, a
member for a faction's, the class or thing that names it. When nothing does, the picture is the
colors it changes, as they are over what they become. The description lists what uses it. New…
asks for a name and starts from the picked one's ranges. A range the game can't read would be
left out with a warning, so it isn't saved. Fields that name a translation (a class's
`translation`, a faction's, a mapdefs thing's, game-info's `player-colors`) offer these names
with **…**.

**Delete** takes an entry out once it's saved: from a mod it's written `!remove`.
*Take out the mod's change* leaves it as the game, and the mods before, make it. **Save**
(Ctrl+S) writes into the mod just what's changed; *Revert* goes back to it as the files have it.

**This level's own** shows the open level's own walls, doors, flats, triggers and extra things (a
UWMF level's), read-only.

## YAML files

The **YAML files** page has every definition file as text, the mods' and, with *pfwolf.pk3's
files*, the game's, found by path, by mod or by what it is. What's wrong with one is listed by line
as it's typed, read as the game reads it, and *Only problems* lists just the files with some.

*Copy to mod* starts a mod's file from one of pfwolf.pk3's: *as an empty file* (give it only the
keys you change, and the rest stays pfwolf.pk3's) or *as a whole copy* (to trim down to what you
change). **Save** (Ctrl+S) writes it back into its mod, and *Delete…* takes a mod's file out.

The [definitions reference](../../reference/) has every file and field.
