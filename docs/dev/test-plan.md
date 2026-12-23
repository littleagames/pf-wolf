# Engine test plan

The order to work through [manual-testing.md](manual-testing.md), which has the tests themselves.
Sessions 1 to 3 are what's new since 0.9.5, so they come before the next release. The rest are grouped
by what has to be set up, so each can be done in one sitting or several. In every session, do the tests
marked **never tried** first: the others have been seen working at least once.

Tick each test in manual-testing.md, or on the work list page built from these files by
[worklist/build-worklist.ps1](worklist/build-worklist.ps1). Put anything that fails in
[todo.md](todo.md).

## 0. Setup

Once, before anything else. Back up your settings: several tests change them.

## 1. New since 0.9.5: the game

Tests added or changed since 0.9.5, in Wolf3D unless they say otherwise. Do these before the release.

## 2. New since 0.9.5: mods

Switch the named example mod on in Options → Mods, or start with `--file examples/mods/<id>`.

## 3. New since 0.9.5: the editor

Work on a scratch mod folder, not on `examples/mods`.

## 4. Wolf3D: start-up, menus, play, saves

Wolf3D's full version. Then try the marked ones in the shareware and Apogee versions.

## 5. Screen, controls and options

Needs a game controller. Try each screen setting in a window and in fullscreen.

## 6. Spear of Destiny

The full game and the demo's SDM files. Without the demo files, skip its tests.

## 7. Blake Stone: Aliens of Gold

The biggest session. Play a few floors straight through first, then warp to the rest.

## 8. Blake Stone: shareware and older releases

Needs the BS1 shareware files and the v1 and v2 releases, each in its own folder.

## 9. Planet Strike

Planet Strike's VSI files.

## 10. Walls, floors, skies and light

Mostly example mods. Look at each at a low and a high resolution.

## 11. Gameplay features

Player classes, cameras, vehicles, stealth, puzzles and the rest, mostly through example mods.

## 12. Mods and example mods

The Mods menu, dropping files on the game, then each example mod in turn.

## 13. Sound, demos, console and speed

By ear, with speakers or headphones.

## 14. Editor: maps and the 3D view

Work on a scratch mod folder. Save, play from the editor, and open the level again.

## 15. Editor: art, sound, definitions and the rest

One window at a time, on a scratch mod folder.

## 16. Multiplayer

Needs a second PC on your network and, for playing over the internet, a friend on another one.

## 17. Linux and macOS

Needs the Package workflow's downloads, a Linux PC and a Mac. Two or three tests are for Windows.
