# To do

Open engine and editor work only. Delete an item once it's done; what needs trying by hand goes in
[manual-testing.md](manual-testing.md), and [test-plan.md](test-plan.md) says in what order. The
finished Blake Stone work that used to fill this file is in
[blake-parity-notes.md](blake-parity-notes.md).

Gathered and checked against the code on 2026-12-23. Lifts, ramps, falling and per-player stories (the unmerged
`feature/story-change` branch) are left out on purpose: that branch isn't going in.

## Next release

In this order. The steps in full are in [releasing.md](releasing.md).

- [ ] Do test sessions 1 to 3 of [test-plan.md](test-plan.md) (what's new since 0.9.5) and fix what they find.
- [ ] Write the release notes: 85 commits since `v0.9.5-beta`, and any mod format changes (the renamed YAML
      keys still load under their old names).
- [ ] Raise the `pfwolf:` range in each example mod that uses something new since 0.9.5 (vehicles, gimmicks,
      hi-res, minecart, two weapons and others: check every mod changed since the tag).
- [ ] Bump the version. Saves are at 49 (46 and later load) and the network version is 25; check both are
      higher than 0.9.5's.
- [ ] Push `main` (7 commits ahead of GitHub on 2026-12-23).
- [ ] Do a dry run of the Package workflow, then publish.
- [ ] Try the Linux and macOS downloads (test session 17).
- [ ] Rebuild the website's docs and downloads.

### Example mods as downloads

Not needed for the release itself.

- [ ] Attach each `examples/mods/<id>` to the GitHub release as `<id>.pk3` (its contents, not the folder), by a
      script or in the Package workflow.
- [ ] Give each example mod's `modinfo.yaml` an `id`, its folder's name. Check first that it doesn't orphan the
      mod's high scores.
- [ ] Have the website's catalog (`docs-site/scripts/catalog.mjs`) link each `.pk3` on the latest release.

## To decide

- [ ] **A skill where saving costs something** (End of Destiny's Tournament). Suggested design in that game's
      ENGINE-CHANGES E9b: an item that must be spent to save, set per skill. Nothing is built.
- [ ] **Boss Fight** multiplayer mode: is it still wanted? Its plan is gone and its questions were never settled.
- [ ] **Blake Stone multiplayer:** is it wanted? It isn't in Blake's menus. Only a survey of what's missing exists.

## Bugs and gaps

### Engine

- [ ] Use picks the first of two things equally near, not the one faced (two vehicles parked diagonally;
      `PlayerUse.UsableActor`).
- [ ] The Stealth demo's bare coat rack still says "Press Use to put on the uniform".
- [ ] A network player's zoomed shots ignore where the zoom is aimed (`ShootCandidatesFrom`). From Midnight Assault.
- [ ] Enemies' projectiles fly flat and can't arc. From Midnight Assault.
- [ ] A map can't give a thing its own height through mapdefs. From Midnight Assault.
- [ ] No "Show Stats as Count or Percent" setting for the level-end screen. From Midnight Assault.
- [ ] God mode doesn't color the health number. From End of Destiny.
- [ ] Tests that sometimes fail: `An_Enemy_Chasing_Through_A_Door_Never_Jumps_Back` (about 1 run in 8),
      `Totals_Counts_The_Informants`, and timing tests on a busy PC.

### Blake Stone, against bstone

- [ ] Informants give a fixed amount of ammo; bstone rolls `rnd % 8 + 1`.
- [ ] A grenade's speed is rolled by a slightly different formula, and its picture follows time, not distance.
- [ ] A blast's flash shows its first frame for 6 tics; bstone's is a 5-tic wait.
- [ ] Planet Strike's anti-plasma shot hasn't had the grenade's treatment (random order, steps, range).
- [ ] Aliens of Gold's crates roll their random numbers in another order when they break.
- [ ] Planet Strike's smart animations don't all follow bstone's timing.
- [ ] JAM doesn't fill the radar's energy (ours has none), nor reset the score the next extra life comes at.
- [ ] Demos where Blake still dies early: Aliens of Gold 5, Planet Strike 0, 2, 4 and 5, and all the shareware's.
      Not looked into yet.

### Editor

- [ ] Check that closing the main window asks about unsaved pixels in an open pixel editor.
- [ ] Extra things (more than one on a tile): edit their skills, patrol and ambush, and pick them in the 3D view.
- [ ] Show particles in the 3D view.
- [ ] Edit a game's title sequence as a list, not as YAML.
- [ ] Edit graphicdefs crops.
- [ ] Warn when an actor names an action that doesn't exist.
- [ ] Use Cmd for shortcuts on macOS.
- [ ] Load `.wopl` instrument banks in the AdLib editor.

## Speed

None of these is needed for a game that runs well today.

- [ ] Uncapped frame rate, the rest: doors and pushwalls (and then flats and sky) move only once a tic.
- [ ] Draw walls and flats on several threads (measured, worth it at high resolutions, not started).
- [ ] Load faster: the YAML is read twice and every PNG is decoded at startup.
- [ ] Less garbage per frame: the light caster, power-ups, input polling, inventory lookups.
- [ ] Huge enemy counts: make the 1,024 nearest sprites a setting, and go through all actors fewer times a tic.

## Ideas for after 1.0

- [ ] Destructible walls: drop a story at a time, sink into the floor, or come back (`A_RestoreWall`).
- [ ] Enemies that fly over drops and between stories, a helicopter say.
- [ ] Vehicle riders in 8 directions (you draw the art).
- [ ] Custom reverbs in mods.
- [ ] A free-flying camera for spectators.
- [ ] 32-bit color (surveyed and shelved 2026-11-06).
- [ ] Controller rumble.
- [ ] Signed Windows and macOS downloads, and an updater that installs the new version itself.
