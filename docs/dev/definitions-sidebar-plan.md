# Definitions window sidebar — plan

Status (2026-12-13): plan written; phase 1 done (the sidebar, with counts; DefinitionsSidebarTests,
looked at in the editor, 83afa101). Phase 2 done (`UnpagedFile.All`: dimmed rows listed once the
game has a file of them, Movies for Blake only; a row opens YAML files filtered at its file;
b50f2aeb). Phase 3 done (Go to: `DefinitionsViewModel.GoTo.cs`; the first search reads every kind,
149 ms for Wolf3D in DefinitionsSidebarGameTests). All three phases done. First page for a dimmed
kind: Status bar (see Later).

## Goal

The editor's Definitions window (F11) has grown to 14 tabs in one strip, in no particular
order (Sprite scales sits between Cropped pictures and Factions; This level's own after Game
packs), and many files the game reads have no tab yet (hud-messages, statusbar, intermission,
colors, translations, sound-seq, movies, language, menudefs, alias, raw-data-map). The strip
will only grow.

Replace the tab strip with a grouped sidebar: a list down the left with a heading for each
group, the kinds under it, and for each kind how many of the mods' files don't read and how
many definitions are changed and not saved. Then show the files that have no editor yet, and
add a "go to" search across every kind and entry.

Nothing about what's saved changes: this is layout and navigation only (beta policy is kept:
no format change).

## Groups

| Group            | Pages                                                       |
| ---------------- | ----------------------------------------------------------- |
| Game             | Game info, Game packs                                       |
| Levels           | Map definitions, This level's own                           |
| Actors           | Actors, Factions                                            |
| Pictures         | Animations, Cropped pictures, Sprite scales, Particles      |
| Text and screens | Fonts, Presenter (Blake), Elevator (Blake)                  |
| Files            | YAML files                                                  |

Elevator and Presenter stay hidden for a game without them, as the tabs were.

## Phases

### Phase 1 — the sidebar, with counts

- `DefinitionsPage` (view model): a sidebar row, either a group heading or a page (a
  `DefinitionKind`'s editor, This level's own, or YAML files), with its tooltip, whether it
  shows, the problems and the unsaved count.
- `DefinitionsViewModel.Pages` lists them in order; `SelectedPage` is the page shown.
  `ShowEntry`, `NewMapDefsEntry`, `MakeBreakable`, `ShowYaml*` pick the page themselves
  (the `ShowTabRequested`/`ShowFilesRequested` events go).
- The window: a `ListBox` on the left (headings disabled, so clicks and arrow keys skip them),
  the pages stacked on the right with only the picked one visible. The code-behind's
  `Tabs.SelectedItem == …` checks become a lookup of the page shown.
- Counts: unsaved from each `EntryEditorViewModel` (`UnsavedCount`, kept as fields change,
  are saved, reverted or taken out), and the YAML files page's own edit; problems from the YAML
  files' background check, the mods' files only, by `YamlFileTypes.KindOf` (pfwolf.pk3 holds
  every game's files, so its own would count other games' problems).

### Phase 2 — files with no editor yet

Dimmed rows under their group for the files that have no page (Status bar, HUD messages,
Intermission, Colors, Translations, Sounds, Movies, Language, Menus, Aliases, Data file names).
Picking one opens YAML files filtered to that file (the mod's own first, pfwolf.pk3's for the
running game when the mod has none). They show what's left to give a page, and are the place a
page goes when it's made.

As built: `UnpagedFile` (Definitions/UnpagedFiles.cs) names each with its group, the filter for
YAML files and a match on the path a file loads as (`YamlFileTypes.LoadedPath`) against the game's
packs (`DefinitionsViewModel.Packs`: its own, then `GetBasePackChain`). A row shows only once the
game has a file of it (pfwolf.pk3's for its packs, or a mod's), and counts the mods' files of it
that don't read. Picking one: the save target's file, else the last mod's, else the game's own
(its pack's before its base packs'). The row stays picked while YAML files shows its file.
Groups: Game (Language strings, Aliases, Data file names, Sounds), Pictures (Color translations),
Text and screens (Menus, Status bar, HUD messages, Intermission, Colors, Movies).

### Phase 3 — go to (Ctrl+P)

A search box at the top of the sidebar: typing finds kinds and pages by name, and every entry
of every kind (`HANS_W1`, `Guard`, `walls › 12`), listed by its page; Enter shows it
(`ShowEntry`). Entries come from each kind's `DefinitionSet` (read on first search, not at load,
so the window still opens fast).

As built: a box at the top of the sidebar (Ctrl+P focuses it). While something's typed its
results replace the pages: pages (dimmed kinds too) and every entry of the kinds the game lists
(sections for game-info and the other one-file kinds), each with every word typed in its name,
group or page. A whole name first, then a name starting with it, then one with it inside, then the
rest; pages before entries of the same rank; at most 200 listed. Up/Down/PgUp/PgDn pick, Enter or a
click shows it (the box empties and the keyboard goes to the page's list), Esc goes back to the
pages. The entries are read again after a save, a delete or a load. Entries are found by name and
group only (a mapdefs thing isn't found by its class yet: that's in each row's detail, which
`EntryEditorViewModel` works out with its picture).

### Later (not planned yet)

- "Edit scale…" in the art browser (F6) on a sprite, and "Edit definition…" in the font window,
  opening this window at the entry. The data stays here, only the link is added.
- Pages for the dimmed kinds, one at a time (Status bar and HUD messages first: most-asked).

### Status bar page (done 2026-12-13)

statusbar.yaml is `DefinitionKind.StatusBar`, under Text and screens after Fonts, merged as the
loader merges it (pfwolf.pk3's part by part, a mod's all the way down, as fonts are). Its parts
are listed by name with "at x,y" and a picture. Every part is read as the one `StatusBarElement`,
so `StatusBarSchema` (PFWolf.Common/Definitions) says which keys each part reads, taken from the
drawing code (StatusBarDrawing, PlayScreen, Radar, PlayerWeapons); the page hides the rest unless
they're set. `icon-*` and `count-*` go by their start, as the game matches them; a name the game
doesn't draw shows every field and a ⚠. StatusBarPageTests check every part and key in the
shipped statusbar.yaml files (pfwolf.pk3's and the example mods') against that table. New… lists
the parts (`NewChoices`), asking for a name for icon-/count-.

statusbar-fullscreen.yaml stayed a dimmed row ("Full-screen bar") at first: no pack ships one.
It got its page later (see Full-screen bar page).

### HUD messages page (done 2026-12-13)

hud-messages.yaml is `DefinitionKind.HudMessages`, after Status bar, merged as fonts are. Its
styles are listed with what each sets itself ("← Center, White, 5 s"); every style reads all ten
fields (`HudMessageSchema`: anchor a choice, Status included). A style takes what it leaves out
from its parent (Default without one), shown under *From its parents* as an actor's are. The
description names the game's uses of it (game-info hud-messages pickup-, lock-, obituary-style).
A new `FieldHint.MessageStyle` offers the styles for a style's parent and for game-info's,
doors' and keys' *-style fields (pickup-style had been offered pictures, for the "pic" in it).

### Intermission page (done 2026-12-13)

intermission.yaml is `DefinitionKind.Intermission`, a sections kind as the presenter is (one
record, its sections listed set or not, none added or deleted), shown when the game pack has the
file, merged two keys down as the loader does (`mergeLevels: 2`). `IntermissionSchema` is the
type's fields with sounds' fields hinted as sounds and stars' and unlock-pics' pictures as
pictures. The font window's "used by" now goes to the Intermission, Status bar and HUD messages
pages (it had none for those).

### Colors page (done 2026-12-13)

colors.yaml is `DefinitionKind.Colors`, entries of one value each (as sprite scales are),
merged as fonts are (the loader's mergeLevels: 1). `ColorsSchema` describes the names the engine
draws in itself (menus, VIEWCOLOR, Automap*, player-NAME) and checks a color as
Color.FromHexRGBA reads it: one that doesn't read stops the game loading, so PlanWrite refuses
it and Check (YAML files too) flags it. Each entry shows its hex, the palette index the game
draws (Palette.ClosestIndex) and a swatch. `FieldHint.Color` now offers colors.yaml's names
everywhere (it had offered nothing since the field editors began).

Dimmed rows left: Language strings, Aliases, Data file names, Sounds, Color translations, Menus
(the menu window edits those), Full-screen bar, Movies.

### Color translations page (done 2026-12-14)

translations.yaml is `DefinitionKind.Translations`, in the Pictures group: entries of a range
list each (`ColorTranslationSchema.Translation`, a row a range since ranges have commas), merged
as colors are (a pack's translation replaces its base pack's whole). `ColorTranslationSchema.Problems`
reads ranges as TranslationTable does, against a grey palette: the game leaves a bad one out with
a warning, so PlanWrite refuses it. Each entry says its range and changed-color counts (and "some
from a row down" for `below` bands). Its icon is the first user's sprite drawn through it
(`TranslationUses`: player-colors → Player, a faction → a member, class-translations, a class's
property, a mapdefs thing), else a strip of the colors it changes over what they become
(ArtCache.RecoloredThing / RecolorStrip through DefinitionsViewModel.Recolored). game-info's
`player-colors` had been hinted a color (its name has "color"): now a translation.

Dimmed rows left: Language strings, Aliases, Data file names, Sounds, Menus, Full-screen bar,
Movies.

### Language strings page (done 2026-12-14)

`DefinitionKind.Language`: language/en-us.yaml (shared layer) and gamepacks/{pack}/language/en-us.yaml,
the pack's replacing the shared string by name as LanguageStrings.Load does (Replay as
animdefs), a mod's language/en-us.yaml over both. Only en-us (the one the game reads); other
languages' files stay YAML files only. Entries are scalars grouped "every game", the pack, or the
mod. `LanguageSchema` (Common) checks a $NAME and finds the keys some text names; the
description lists the files naming the string (`DefinitionsViewModel.LanguageUses`, one pass
over the YAML files' texts the game reads — `Reads` leaves out other games' pack folders — dropped
on save). EntryItem descriptions are now worked out when first shown (`EntryItem.Lazy`). New
`FieldSchema.Lines` / FieldNode.IsLines: a box taking Enter, kept as typed (\r\n → \n, no trim).

A mod's gamepacks/{pack}/language/en-us.yaml is read too: see the next section.

### A mod's files for one game (done 2026-12-14)

Every root-file page (game-info, colors, fonts, language...) now reads a mod's
gamepacks/{pack}/ copy of its file as PfWolfPk3Loader.LoadModEntries does: after the mod's root
file, for the game's packs only (`DefinitionSet.PacksOf`: the pack, then its base-pack chain), the
farthest first (`ReadModFiles(kind, modPath, packs)`, `DefinitionKinds.IsModPackFile`). Edits go
into the mod's last file defining the path (else the root file); PlanTakeOut notes another of the
mod's files that still changes it. `DefinitionsViewModel.Reads` (language "named in", the ⚠
counts) leaves out a mod's other games' folders.

Loader fix with it: a mod's pack folder had to be named by a gamepack-info key, which are release
ids (blake-aog, blake-ps), so a Blake Stone or Planet Strike mod's gamepacks/blake/ or
gamepacks/planetstrike/ was left out with a warning. `_packIds` now also has the base-pack names,
every GameType's pack id and the running pack.

Dimmed rows left: Aliases, Data file names, Sounds, Menus, Full-screen bar, Movies.

### Full-screen bar page (done 2026-12-14)

statusbar-fullscreen.yaml is `DefinitionKind.FullScreenBar`, after Status bar in Text and
screens, read and merged as statusbar.yaml (its own layout, `{pack}/statusbar-fullscreen`). The
page is the Status bar's editor with `IsFullScreenBar`: `StatusBarSchema.FullScreenParts` (every
part but the border: BarLayout draws the view border from statusbar.yaml), `PartOf(name,
fullScreen)` and `AppliesTo(key, part, fullScreen)` (the background reads only pic, height and
pin-edges: DrawStatusOverlay always draws over the view and fills no sides). New… starts a part
as statusbar.yaml's part of that name (the keys it reads there), else at 0,0 as on the Status
bar. No game ships the file, so the page shows `EmptyText` (what it's for) when there's nothing
to list.

Dimmed rows left: Aliases, Data file names, Sounds, Menus, Movies.

### Sounds page (done 2026-12-14)

sound-seq.yaml is `DefinitionKind.Sounds`, in the Game group after Language strings. Like
spritedefs, its entries sit one key down: each sound is `[sound-info, name]`
(`SoundSchema.SoundInfoKey`). Two layers, as AudioManager.Resolve reads them: the shared
sounds/sound-seq.yaml (`SharedLayer`) and the pack's gamepacks/{pack}/sound-seq.yaml, whose sound
replaces a shared one of the same name whole. A mod's sounds/sound-seq.yaml is laid over the
shared one, so it goes in the shared layer (`DefinitionKinds.ModLayer(kind, path)`, used by
ReadModFiles and new files in ModTarget). At first that was a mod's only file, so a sound the pack
has couldn't be changed by a mod and the page refused it. Since then (the user's call, 2026-12-14)
the loader also reads a mod's gamepacks/{pack}/sound-seq.yaml (`PfWolfPk3Loader.PackSoundSeqFile`),
laid over the pack's own: `IsModPackFile` matches it, it's in the pack layer, and ModTarget puts a
sound pfwolf.pk3's pack has (`PackSoundFile`) in the mod's `ModSoundFile`: gamepacks/{that pack}/sound-seq.yaml.

Entries are grouped by the pack whose own the sound is, else "every game" or the mod. The detail
is `SoundSchema.Summary` ("DSDROPN · ALDROPN · PCDROPN", "→ switches/normbutn", "one of 2: ...");
the description what plays it (`SoundCatalog.Uses`, read once per load as
`DefinitionsViewModel.SoundUses`). New FieldHints DigitizedSound, AdLibSound and PcSound offer
each device's sounds; alias and random offer sounds. **▶ Play** (EntryEditorViewModel.PlaySound)
plays the sound as edited through ActorSoundPreview (now `Play(name, asEdited)`), and says what
played in the status line.

Dimmed rows left: Aliases, Data file names, Menus, Movies.

### Movies page (done 2026-12-14)

movies.yaml is `DefinitionKind.Movies`, in Text and screens after Elevator, shown only for a game
with a `{pack}/movies` asset (`PackAsset`, like the elevator). Entries by name, merged like HUD
messages (pfwolf.pk3's replace whole, a mod's deep merge), grouped as language strings are, by
the pack whose movie it is (Planet Strike's EndMovie under planetstrike, the rest under blake).
`MovieSchema` builds the fields (palette with the new `FieldHint.Palette`; sounds a number-keyed
dictionary of sounds) and the detail (`Summary`: frames and seconds from `JamMovieAsset.FrameTics`,
sounds, palette); the icon is the first frame (the new `FieldHint.Movie` through the Art delegate:
`ArtCache.Whole(ArtKind.Movie)`). The description says where game-info plays it (title sequence
intro/loop/quit, episodes' end-movie). **▶ Play** is the Sounds page's button, now `PlayCommand`:
for a movie it calls `DefinitionsViewModel.ShowInArtBrowser`, which the main window sets to open
the art browser on it (it plays animations and movies there). game-info's movie/end-movie fields
now offer movies and palette fields palettes (`FieldSchema.HintFor`).

The Menus row stays a dimmed row, but `UnpagedFile.Window` ("menus") has picking it open the menu
window as well (`DefinitionsViewModel.OpenWindow`).

Dimmed rows left: Aliases, Data file names (long chunk tables: a read-only list at most), Menus
(the menu window).

## Testing

- Tests: `DefinitionsPage` grouping and order (every `DefinitionKind` has exactly one page),
  problems counted by kind for mod files, unsaved counts going up and down.
- By hand: every page shows; Elevator/Presenter only for Blake; the map's "Edit definition"
  and right-click "Create in mapdefs" still land on the right page; Ctrl+S and Ctrl+F on every
  page; the YAML page's Go to the problem.
