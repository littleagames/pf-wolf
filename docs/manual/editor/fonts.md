---
title: Fonts
order: 8
---

# Fonts

**Resources → Fonts…** (Ctrl+Shift+F) lists every font the game prints in, each drawn exactly as
the game draws it: the fonts the game pack's `fonts.yaml` defines (with a mod's laid over them),
and the Wolf3D fonts nothing defines by their own name, such as Blake Stone's Font1 to Font5. What
each `fonts.yaml` key does is in the [fonts reference](../../reference/fonts).

The list can be narrowed by type (vga, graphic, sheet, or the fonts with problems) and by name, by
the font its glyphs come from, or by what prints in it: *LargeFont*, *Font3*, *hud-messages*. A
⚠ marks a font with a problem, and a ● one changed and not saved.

Picking one shows what kind of font it is, how high, and where its glyphs come from (a vga font's
font chunk or file, a graphic or sheet font's pictures), then a **preview** of some text in it,
with its shadow, outline, gradient and glow, as it is with any changes not saved yet. The text,
its color and the color behind it (a colors.yaml name, `#RRGGBB` or a palette index) can be
changed, and it can be zoomed. Under the preview are its **problems**: a picture or font it's made
from that isn't there, a type the game doesn't know, a color colors.yaml hasn't got, a font
nothing names, and Blake Stone's Font1, whose glyphs sit 31 codes below their characters.

The tabs under that:

- **Style**: its `fonts.yaml` fields, as the Definitions window has them, each with what it does.
  Only the fields its type reads are shown (a vga font's source and cursor, a sheet's image and
  cells, a graphic font's pattern and glyphs), plus any that are set; changing the type brings the
  new type's. Every change is drawn in the preview as it's made;
- **Characters**: codes 0 to 255, sixteen to a row, each drawn plain. A dark cell is a character
  the font hasn't got; the game leaves room for it rather than drawing anything. The mouse over a
  cell says its code and how wide it is;
- **Used by**: the game-info sections, menus, message styles, status bars, intermission and
  presenter entries that name it, scripts calling `game.drawtext` or `game.textwidth` with its
  name, the fonts made from it, and what the engine prints in it by itself. *Go to* (or a
  double-click) opens a definition in the Definitions window, at its field, or a script at the line;
- **Defined in**: the `fonts.yaml` files that define it, and its lines in the last of them, the
  one the game uses. *Open in the Definitions window* shows it in that window's Fonts page, where
  each file's YAML can be opened.

## Changing a font

**Save** (Ctrl+S) writes just what's changed into a mod: the mod that has its own of the font
already, else one you pick (pfwolf.pk3 is read-only). The game is loaded again with it, so the
list shows the font as the game now has it. **Revert** goes back to the font as the files have
it; **Undo** and **Redo** (Ctrl+Z, Ctrl+Y, outside a field) step through the changes, each field
typed in being one step. Changes are kept while you look at other fonts, and loading the game
again or closing the editor asks whether to save them first.

**New font…** makes a font that's only in the window until it's saved: a copy of the font picked
(a font chunk's: a vga font of its letters), or a vga font of the small font's letters. It's named
as you ask, and saved whole. *Take out the mod's change…* (in Defined in, and the list's right-click
menu) takes the last mod's say in the font out of its `fonts.yaml`, so it's what the game and the
mods before make it.

*Copy name* copies a font's name, and *Export font file (.fnt)…* saves a vga font's glyphs as a
Wolf3D font file, the kind a mod's `fonts/` folder takes.

## Drawing the letters

In the Characters tab, **Edit glyphs…** opens a vga font's letters (its font chunk's or file's,
such as SmallFont or Blake Stone's Font3) in the glyph editor. **New font file…** starts a new one
there: a copy of the picked vga font's letters, or one with just a space.

The glyph editor shows every character on the left, sixteen to a row; a click picks one to draw.
The left button draws, the right erases, and a drag is one step. For the character picked:

- **Width**: how far it moves the text along; columns are added or cut at the right, or with
  *+ left* / *− left* at its left. 0 takes it out of the font (as does *Take out*);
- **Move** its pixels a step (those moved off it are lost), **Flip** it either way, **Clear** it;
- **Copy** and **Paste** a glyph, to another character or another font's glyph editor (Ctrl+C,
  Ctrl+V);
- *The characters it hasn't got, from* another font: every character this font hasn't got and
  that one has, copied in.

The font's **Height** adds or cuts rows at the bottom of every glyph, or with *+ top* / *− top* at
the top. **In use** draws a line of text in the font as it is now, in a color of your choosing.
Undo and Redo (Ctrl+Z, Ctrl+Y) step through it all.

**Save to mod…** (Ctrl+S) writes `fonts/NAME.fnt` into the mod whose file it is already, else one
you pick. A file named like one of the game's font chunks (`SmallFont.fnt`) replaces it, and a
`.wsf` of the name in that mod is taken out. A font file's glyphs must start within its first
32767 bytes (its offsets are 16-bit), so a font too big for that isn't saved, saying by how much.
*Export .fnt…* saves the file anywhere.

A graphic font's letters are pictures, and a sheet font's are one: pick a character in the
Characters tab (a click) and **Edit glyph picture…** opens its picture (a sheet font's sheet) in
the [pixel editor](./art).

## Font files and sheets

The **Files** menu at the top right:

- **Add font file to mod… (.fnt, .wsf)** puts a Wolf3D font file, or WDC's `.wsf` (made a
  `.fnt`), into a mod's `fonts/` folder under the name you give it. It's printed in by that name
  with no `fonts.yaml` entry needed, and a game font's name (`SmallFont`) replaces that font.
- **Bring in a sheet of characters… (PNG, BMP)** reads a picture of characters in cells. Its
  cells are guessed (the sizes that divide it evenly, a usual character set preferred) and shown
  over it, to set: their size, the character in the first cell, or, for a sheet not in code
  order, the characters in order (`ABC…XYZ012…`). A sheet with no see-through pixels has a
  background color, the top-left pixel's, which is left out. It becomes either
  - **a sheet font**: proportional (each character as wide as it draws) or not, in its own
    colors or the text's (colorize); *Save to mod…* puts the picture in the mod as
    `graphics/NAME.png` and its `fonts.yaml` entry beside it, or
  - **a vga font**: a pixel is drawn where it's at least so bright, each glyph trimmed to what
    it draws plus a gap; *Open in the glyph editor…* opens it there, to look over and save.
  A line of text is drawn in the font it makes as you change these.
- **Export font file (.fnt)…** saves the picked vga font's glyphs.
- **Export as a PNG sheet…** saves the picked vga font's characters 32 to 255 as a picture of
  cells, sixteen to a row, white on see-through, and puts the `fonts.yaml` entry that reads it
  (a colorized sheet font, each character moving along its own width) on the clipboard. Put the
  picture in a mod's `graphics/` folder and the entry in its `fonts.yaml`, and it prints just as
  the vga font does.
