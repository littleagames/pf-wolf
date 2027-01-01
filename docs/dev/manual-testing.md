# Manual testing checklist

A by-hand pass over PFWolf and the editor, for the things the unit tests, `demotest` and headless
runs can't see: how it looks, how it sounds, how it feels to play, real dialogs, real networks
and real controllers. Items marked **(never tried)** have only been covered by tests or not at
all; start with those. [test-plan.md](test-plan.md) gives the order to work through them. Tick an
item off once it has been seen working; write what went wrong under it otherwise.

Work through it per game where a line says so: **W** = `wolf3d`, **A** = `wolf3d-apogee`,
**SW** = `wolf3d-shareware`, **S** = `spear`, **SD** = `spear-demo`, **B** = `blake`,
**PS** = `planetstrike`, **SA** = a stand-alone game (`examples/mods/standalone-demo`).

## Before starting

- [x] Build x64 (`-p:Platform=x64`) so the exe sits beside the game data; build the editor too.
- [x] Back up `%APPDATA%\PFWolf` (configs, `controls.cfg`, `mods.cfg`, saves) and
      `%APPDATA%\PFWolf\Editor\editor.json`: several tests below change them.
- [x] Have the data files for every pack you can (shareware WL1 and Spear demo SDM files were not
      on disk last time, so those packs have never been run by hand).
- [x] Have a game controller, a second PC on the LAN and, for internet play, a friend outside
      the network, for the sections that need them.
- [x] Keep a scratch mod folder for test edits, not `examples/mods/*` (the editor auto-loads
      `standalone-demo`, so don't save into it by accident).

---

# Part 1: PFWolf

## 1.1 Startup and game choice

- [x] With no `--game`, the game is picked from the data files present (try with only WL6, only
      SOD, only Blake files in the folder).
- [x] `--game` boots each pack: W, A, SW, S, SD, B, PS. Each reaches its title without warnings
      on the signon screen.
- [x] `--game spear` with only the SDM files present falls back to the demo.
- [x] No `--game` with only SDM files picks `spear-demo`.
- [x] The Wolf3D GT files are picked as `wolf3d`, the Apogee ones as
      `wolf3d-apogee` (md5 picking of same-named files).
- [x] Signon screen (W, S): engine version + commit, game, mods, video, input, sound, content
      lines read right; a warning shows on the warning line and the rest are counted.
- [x] Window title is the release's title for each pack.
- [ ] The window opens straight away with the Little A Games logo over the PFWolf icon and a red
      progress bar on black (no blank white window first), the bar fills while the assets load,
      then the signon shows in the same window and the title changes from "PFWolf" to the game's.
- [ ] The logo stays up for about 2 seconds even when loading is quicker; a key or click goes on
      to the signon at once (and doesn't also pass its "Press a key"); `--nowait` doesn't wait.
- [ ] **(never tried)** The loading bar with Fullscreen on: the screen goes black with the bar,
      then the signon, without the window flicking between modes.
- [ ] **(never tried)** The loading bar with several big mods enabled, and on a cold start (just
      after a reboot): it keeps moving, and Windows never calls the window "Not Responding".
- [ ] **(never tried)** A missing or bad data file while the loading bar is up: the error box
      shows and the game quits.
- [ ] **(never tried)** Clicking the window's close button during the loading bar quits once the
      signon is up (the click waits in SDL's queue).
- [x] Drag a `.pk3` onto `PFWolf.exe` in Explorer: the game starts with that
      mod (and finds `pfwolf.pk3` though the working folder is elsewhere).
- [x] Quitting during startup doesn't overwrite `controls.cfg` / `binds.cfg`.

## 1.2 Title sequence and menus

- [ ] W: intro + title loop run in order (signon → PG13 → title → credits → high scores → demo).
- [ ] S: the same with Spear's screens and palettes.
- [ ] **(never tried)** SW and SD title sequences.
- [ ] **(never tried)** B: Blake's intro (JAM movie), title loop, `on-key` actions; a key skips.
- [x] PS: title fizzle and loop.
- [ ] **(never tried)** `on-key: ignore` on a movie really ignores keys.
- [ ] Each main-menu item opens and returns (New Game, Sound, Control, Load, Save, Options, Read
      This / View Scores / Back to Demo / Quit) in W, S, B.
- [ ] Options → About PFWolf (W, S, B, PS): the logo, version and author read well; Visit Our Website
      and Report a Problem open the right pages in the browser, and a key goes back to the screen.
- [ ] **(never tried)** The same in fullscreen, and with a controller.
- [ ] A newer version (2026-12-22): with an older build, or `updates.json` in the settings folder
      edited to hold a made-up `v99.0.0` with a `LastCheck` of today, the main menu says so from the
      title (W, S, B) and not once a game is being played. Options → About PFWolf → Tell Me of New
      Versions off takes the line away, and it stays off next time.
- [ ] **(never tried)** Tab, and X on a controller, open that version's page in the browser; a
      stand-alone game has the item greyed; offline, nothing is said and the start is no slower.
- [ ] Options submenus: Video, Game Options, Messages, Mods, Controls, Controller. Re-open Sound
      and Control after the Options layout change: nothing overlaps.
- [ ] B: Blake menus (highlight bar, selection pic, checkbox offsets), Instructions / Story /
      Ordering Info pages with page line and music, F1 help text, bevelled message boxes.
- [ ] Read This! (W/SW) pages, and reopening it after the last page.
- [ ] Quit prompt shows a random quit line; Y quits, N returns.
- [ ] Menus with a controller (D-pad/stick move, A select, B back); held buttons don't skip
      through several menus.

## 1.3 Video and display

- [ ] Video menu: resolution list incl. Auto, fullscreen toggle, UI scale (fractional too),
      Uncapped FPS checkbox. Changes apply and are kept after a restart.
- [ ] **(never tried)** Fullscreen + Auto resolution on each monitor (laptop panel and external).
- [ ] Widescreen (16:9, 16:10, 21:9 windowed): Hor+ view, status bar side color, HUD anchors at
      the edges, menus centred, automap fills.
- [ ] UI scale 1, 1.5, 2, 3: menus, status bar, messages, console all scale and stay on screen.
- [ ] Uncapped on: smooth turning and strafing; `vid_maxfps 60/144/0` caps as asked; VSync on in
      a window when uncapped.
- [ ] Uncapped off: classic 70 Hz loop, no stutter.
- [ ] On the docked laptop with two displays (165 Hz panel + 74 Hz external): no periodic hitch
      every ~10 s in either window position.
- [ ] Crosshair (Game Options) sits on the view centre at every resolution, with pitch.
- [ ] **(never tried)** Blake level-start message and PS screens in widescreen.
- [ ] **(never tried)** Video menu → Particles: left/right steps Off/Low/Medium/High in Wolf3D's
      and Blake's menus, the row fits in the window, and it's kept after a restart (the config
      round trip was checked headless 2026-11-04 with `r_particles`).
- [ ] **(never tried)** Particles (a scratch mod's particles.yaml, `particle <name>` in the
      console): sparks, smoke and blobs look right at high `vid_scale`, in widescreen, looking up
      and down, with uncapped frame rates (smooth between tics), on a fog/dark level (lit ones
      darken, `bright: true` ones don't), and behind see-through doors. Seen headless at 640x400
      only, 2026-11-04.
- [ ] **(never tried)** Emitters on actors: a `ParticleEmitter` class placed by mapdefs id keeps
      throwing out its `particles` (a summoned one was seen headless 2026-11-05); a switch with its
      tag runs `A_StopEmitter` / `A_StartEmitter` and the change is kept through save and load; a
      state's `particles:` (a barrel smoking once hit, `particles: none` on death); a moving
      actor's trail (a projectile's `particles`, emitter `angle: 180`); emitters out of `range`
      start again as you come near; mid-game join sees the same stopped emitters.
- [ ] **(never tried)** Particles from Lua: `game.emitter` made in `game.onlevel` comes back after
      dying and after loading (seen headless for "new" only, 2026-11-05); one on an actor follows it,
      keeps going on its corpse, and ends when it's removed (a picked-up item); `actor:particles` in `game.ondamage` (blood) and
      `game.onkill` (gibs); `game.particles` from `game.onhud`; `game.defineparticle` with `base`
      in a mod's script used by its actordefs `particles`; a multiplayer game with these scripts.
- [ ] **(never tried)** How particles look: additive sparks, `fade: true` translucent smoke,
      `shape: sprite` smoke (SMOK A-D) growing with `scale-end`, and `on-death` embers, in Wolf3D,
      Spear and Blake (each palette makes its own blend tables), on a dark level, at high
      `vid_scale` (big sprites cost the most), and with many on screen at once. Seen headless at
      640x400 in Wolf3D only, 2026-11-05.

## 1.4 Controls

- [ ] Keyboard: move, strafe, run, use, fire, weapon slots 1–0 (pressing again cycles in a slot),
      prev/next weapon, automap keys.
- [ ] Mouse: turn, fire, X1/X2 buttons, wheel = prev/next weapon; F12 grabs in a window.
- [ ] Mouse look (`m_look 1`), `m_invert`, look keys PgUp/PgDn/End.
- [ ] **(never tried)** Mouse Walk off (Control menu, `m_walk 0`, mouse look off): moving the mouse
      up and down doesn't walk, only turns; the automap's pan mode still pans up and down.
- [ ] Customize Controls screen: scrolls, capture key/mouse/pad, Esc or 6 s cancels, a taken
      input moves from its old action (play and automap kept apart), reset row.
- [ ] `controls.cfg` round trip: rebind, quit, restart, still bound; old `readyknife`-style names
      still load.
- [ ] **(never tried)** A real controller: hotplug in and out mid-game, left stick move + strafe,
      right stick turn, **right stick look up/down**, dead zone, pad bindings column, Controller
      Settings page, menu navigation.
- [ ] **(never tried)** Customize screen rows for look up/down/centre.
- [ ] B/PS: Customize Controls lists Blake's own rows (weapons by name, Stats, option keys; PS
      also APC, detonator and radar zoom, no heart beat); seen 2026-11-03 except PS's APC and
      detonator rows. **(never tried)** rebinding one there and Reset.
- [ ] B: Quick left / quick right / turn around (bound in Customize): a quarter or half turn at
      full speed, strafing ignored while it turns; seen 2026-11-03. **(never tried)** held down,
      in a game with others, and dying mid-turn (the next life starts straight).
- [ ] B: Option keys (attack info, lighting, sound, music, ceilings, floors, heart beat): each
      turns its setting over; attack info, music and heart beat say so in the info area, floors
      and ceilings silently (seen 2026-11-03). **(never tried)** sound key by ear, lighting key,
      and the heart beat sound itself (Switches → HEART BEAT SOUND, off by default) by ear.
- [ ] Always Run (Game Options): run without holding, holding Run walks; feels right in play.
- [ ] **(never tried)** Crouch (C, or B on a controller) with a class that has `player.crouchheight`
      (Midnight Assault): the view eases down and back up, walking's slower, a guard can be walked
      up to from behind and back-stabbed, and one behind whom you stand up turns on you; letting go
      as the knife swings still kills. On a mounted gun and in a boat it does nothing. C still
      centers the automap while it's open, without crouching.
- [ ] Freelook off: pitch stays level for keys, mouse and stick.
- [ ] Console binds on mouse buttons / wheel / pad buttons fire; automap keys don't also fire
      play actions while the automap is up.

## 1.5 Game Options and settings

- [ ] Each Game Options toggle (freelook, messages, automap stats, autosave, weapon bob, always
      run, crosshair) changes the game at once and survives a restart.
- [ ] "Default" state follows a mod's `setting-defaults` (try `moody-lights` or a scratch mod).
- [ ] Blake defaults (messages on) and Planet Strike (weapon bob) differ from Wolf3D as intended.
- [ ] (never tried) Weapon Bob + Bob Side to Side: the weapon swings left and right in an arc,
      dipping in the middle, wider walking than strafing into a wall, settling when you stop and
      holding still while firing; the Game Options window fits the extra row in Wolf3D and Blake.

## 1.6 Wolf3D gameplay (W, then spot-check S)

- [ ] New game on each skill; episode select; skill face pictures.
- [ ] Doors (normal, gold, silver, elevator doors), auto-close, blocked by actors/corpses.
- [ ] Pushwalls: push, can't push into a blocked tile, secret count.
- [ ] **(never tried)** Use held down while sliding along a wall pushes a secret pushwall it comes
      to (as vanilla), with no blocked sound or one-way message repeating while held.
- [ ] **(never tried)** Two pushwalls moving at once side by side: drawn right, no gap; save and
      load mid-move.
- [ ] Every weapon: knife, pistol, MG, chaingun; ammo use, refire, out of ammo switch.
- [ ] **(never tried)** SS drops a machine gun only while you have nothing better.
- [ ] **(never tried)** Switching weapon mid-attack (new weapon starts Ready).
- [ ] Gatling grin face when picking up the chaingun.
- [ ] Pickups: food, dog food, first aid, ammo, treasure (4 kinds), extra life, keys.
- [ ] Enemies: guard, SS, dog, officer, mutant, ghosts, every boss; pain, death, drops.
- [ ] **(never tried)** Ambush tiles (enemies wait), area sound alerting only connected areas.
- [ ] **(never tried)** Secret elevator / `A_SecretExit` goes to the secret level.
- [ ] Elevator switch only from the east/west faces.
- [ ] **(never tried)** Elevator switch: seen thrown at once, then about half a second (the
      switch sound, digitized DSSWITCH) before the fade; no longer while a door's still sliding
      or a gun's firing. The same for a hub switch's `A_ChangeMap`.
- [ ] Death: turn to the killer, red fade, obituary message, lives down, level restart.
- [ ] **(never tried)** Death "see again" text, F5 Change View text, video-mode messages.
- [ ] Intermission: kill/secret/treasure %, par time, bonus counting, font.
- [ ] Bonus screen intermission (game-info bonus-screen, bonus-screen-labels): E1M10 "secret
      floor completed!" and "15000 bonus!" with BJ breathing, no tally; the score goes up 15000.
      Spear's boss floors (5, 10, 16, 18) say "trans grosse defeated!" etc., floors 19/20
      "secret tunnel/castle area completed!". Seen via exitlevel on Wolf3D MAP10 and Spear
      MAP05/MAP19; **(never tried)** reached by playing, in co-op, and Spear MAP10/16/18.
- [ ] Boss death cam (Hans, Gretel, Hitler incl. Mecha → Hitler).
- [ ] Episode end: end text with pictures, victory screen (colon spacing), BJ victory run.
- [ ] **(never tried)** High-score name entry with a placing score, then View Scores.
- [ ] Automap: both styles, seen vs revealed, pan/zoom (wheel), stats line.
- [ ] Messages on: pickup texts, locked-door texts, obituaries ("killed by %k"), Spear bosses,
      ghosts, **(never tried)** `%o` player name and a door's own `lock-message`.
- [ ] Cheats: MLI, god mode, warp; turned off in netgames.
- [ ] **(never tried)** Picking up the gatling gun without the machine gun: key 3 then takes the
      machine gun (both weapons are given, as in vanilla). MLI gives every weapon, the gatling
      gun in hand, and with the multiplayer mod loaded no dog bite.
- [ ] Pause, Esc menu mid-game, End Game.

## 1.7 Saving and loading

- [ ] Save screen: new save row, name entry, overwrite same name, list sorted newest / by name
      (Tab), Del deletes, thumbnail preview + six info lines.
- [ ] **(never tried)** Load/save screen with the mouse and with a controller.
- [ ] Blake Stone / Planet Strike load and save screens (menudefs `load-save:` layout, TinyFont):
      13 boxed rows inside the LINC screen, preview with the level name wrapped, bstone's
      instruction line; typing a save name shows the block cursor. **(never tried)** Planet
      Strike, scrolling past 13 rows, the empty list, a save with no picture, a long name typed
      to the edge of the box, a save from another pack (skill with its note).
- [ ] Blake Stone loading and saving from the menu show bstone's screen (load-save
      `progress-message`): "-- SAVING --" / "-- LOADING --" on the top bar, the view black and
      "Saving Game" / "Loading Game" in the message box over the status bar. Wolf3D keeps its
      "Saving..." box with the disk. F8 quicksave shows the same Blake screen, then fades back
      into the level. **(never tried)** Planet Strike, a save that fails.
- [ ] **(never tried)** Left/Right filter "All games" shows saves from another pack.
- [ ] F8 quicksave (no prompt), F9 quickload (confirm), F9 with no quicksave opens the list.
- [ ] Autosave on level entry has a picture; not written after a load, a death restart or a demo;
      off in netgames.
- [ ] **(never tried)** Spear autosave through `A_ChangeMap` (secret level trips).
- [ ] Load a save made with a different mod set: warning, then it loads; the list shows
      "(other mods)".
- [ ] Save and load in the middle of: a door held open by a switch, a zone light fading, a
      strobe, a scroller, a moving pushwall, a boss fight, an animated switch texture.
- [ ] **(never tried)** Save/load mid-raise (medic), mid-follow (faction followers), with
      faction targets and translations, with a script's `temp1`.
- [ ] An old save (older version) is refused cleanly or converted (v7 tall-wall save → v8).

## 1.8 Spear of Destiny (S, SD)

- [ ] Blue menus, single episode skips the episode menu.
- [ ] Spear's weapons/items, Spear bosses, Angel of Death, ending (MAP21) with BJ collapse,
      end screens and captions, won-Spear high score.
- [ ] Secret levels via the elevator.
- [ ] **(never tried)** SD: plays to its last level and ends; map end-message; attract loop skips
      missing demos.
- [ ] Moody Lights's RedLight in Spear is separate (mod is wolf3d-only: check it isn't offered).
- [ ] God mode face (`god`, statusbar.yaml `god`) at every health, BJ's own back with it off; the
      bored face after 30 seconds without walking (`waiting`; turning doesn't count as moving);
      the "How tough are you?" picture over the skills. All three seen 2026-12-25 in scripted runs
      of S at full health; **(never tried)** by hand, in SD, or god mode at low health.
- [ ] I+D easter egg (game-info `menu-easter-eggs`): main menu → View Scores, leave it by
      pressing I and D together → the id guys picture in its own palette, held until I and D
      are let go and another key is pressed, then the main menu again. Pressed by hand on a real
      keyboard: **(never tried)** (tested 2026-11-04 with posted key messages only). **(never
      tried)** XJAZNAZI playing over it and menu music after (by ear); from the in-game menu (Esc
      during play), then back to the game; SD has no egg.

## 1.9 Blake Stone: Aliens of Gold (B)

- [ ] Mission select, briefing after skill pick (Esc back to skills), "Get Ready, Blake!".
- [ ] Status bar: score LED, ammo over weapon, charge gauge, card squares, ECG heart, info area.
- [ ] Weapons: ACP charge light, SFP, RAW, DND, PDU grenades (4 ammo/shot, explode on walls).
- [ ] Grenade and hitscan damage on enemies. Grenades checked headless 2026-11-22 (summoned
      grenade, angle set by Lua, into a large canister alien pinned with speed 0, skill 4): 20
      throws averaged 228 damage, 1 killed it, as bstone's 40-167 hit + 50-177 blast. An enemy
      that hasn't noticed Blake takes double, so a grenade then usually kills one.
- [ ] Enemies: rent-a-cop, pro guard, SWAT, bio-tech, aliens, pods/eggs, gurney mutants, spit.
- [ ] **(never tried)** Novice (B and PS): hits take a quarter, a crate or volatile transport
      blowing up beside Blake doesn't hurt him at all, a floating bomb's blast does (5). Checked
      headless only (BlakeNoviceGameTests).
- [ ] **(never tried)** Weapon keys and running out (B and PS): a weapon key says "SELECTED WEAPON
      ACTIVATED AND READY." or, for one not held or without the energy, "...NOT CURRENTLY
      AVAILABLE."; firing an energy weapon dry goes to the charge pistol with "ENERGY PACK
      DEPLETED" (or "NOT ENOUGH ENERGY" for the plasma discharge unit with 1-3 left), up twice as
      long as other messages. Energy picked up then: B keeps the pistol, PS takes the weapon back.
      Picking up a weapon above the one in hand takes it up, even if it isn't the best held.
      Checked headless only (BlakeWeaponSwitchingGameTests).
- [ ] **(never tried)** The LED score counts up (B and PS; statusbar.yaml score `count-up`):
      points scored climb in fast, then 8 a tic (`give points 100000` takes about 3 seconds to
      show in full); dying or a new game drops it at once, a loaded game shows its score at once;
      past 9,999,999 the "-ROLL-" text, then the last 7 digits. Wolf3D's score still jumps.
      Checked headless only (BlakeScoreCountUpGameTests, StatusBarDrawingTests).
- [ ] **(never tried)** Door messages (B and PS): using a door says "OPERATING DOOR." in the
      info area, opening or closing it; a carded door opened with its card says "ACCESS GRANTED /
      DOOR UNLOCKED." instead, then "OPERATING DOOR." after; without the card only "... ACCESS
      DENIED!". Wolf3D's doors say nothing. Checked headless only (BlakeDoorMessagesGameTests).
- [ ] **(never tried)** Bodies that don't slide (B and PS; actordefs NOSLIDE): a genetic guard,
      either mutant human, a large canister alien or a gurney mutant drops where it stands; a
      small canister alien, the bosses and the humans slide back from the shot, further with
      bigger guns; in Planet Strike a mutant human out of a statue slides too. Checked headless
      only (BlakeNoSlideGameTests).
- [ ] **(never tried)** Enemies go on while Blake's view turns (B and PS; game-info
      actors-during-turns): dying with enemies about, they keep walking, chasing and shooting
      while he turns to face his killer, their shots fly, and nothing more hurts him (no red
      flash, no second death). The same while a teleporter wall warps him out and while he turns
      toward the shuttle at the end of a mission. Wolf3D's death turn still holds everything
      still. Checked headless only, the death turn alone (BlakeTurnActorsGameTests).
- [ ] **(never tried)** "Get Ready, Blake!" after a death (B and PS; game-info
      level-start-message-after-death): after the red fizzle, the floor's bars come back with the
      view black and the "Get Ready, Blake!" box over it for half a second, then the screen fades
      out and the floor fades in (not a fizzle), the info area saying "ALL SYSTEMS READY.". The
      last life's death goes to the lose screen with no box. Wolf3D's restart still fizzles in
      with no "Get Psyched". Checked headless only (BlakeDeathRestartGameTests).
- [ ] **(never tried)** Use at a wall thuds (B and PS; game-info use-wall-sound): pressing use
      at a plain wall, a barrier switch or the elevator panel thuds (the switch or panel still
      works), held down it thuds again as each one ends; use at a door, open floor or an
      informant doesn't. Wolf3D's use at a wall stays silent. Unit tests only (PlayerUseTests).
- [ ] **(never tried)** Attack info ends with its attacker (B and PS): with Attack Info on, a
      rent-a-cop shooting Blake shows "ATTACKING:" in the info area; killing it (or any rent-a-cop)
      clears it at once and the idle text and dim light come back, where killing an enemy of
      another kind leaves it up. Checked headless only (BlakeAttackInfoGameTests).
- [ ] **(never tried)** Blasts as bstone's (B and PS; game-info blast-player-damage,
      blasts-through-moving-doors, actordefs blast.damage): standing next to a projection
      generator as it blows up costs Blake 20 health (not 35-50) on any skill but Novice; shooting
      one crate or transport beside a floating bomb or another transport sets them off one after
      another; a grenade bursting just as a door starts to open (or closes) hurts what's on the
      far side, where a shut door still stops it. Checked headless only (BlakeBlastRulesGameTests).
- [ ] **(never tried)** Grenades hit what they fly through (B and PS; game-info
      missiles-step-each-tic): in Aliens of Gold's demo 1 (floor 9) the PDU's grenades burst on
      Goldfire and hurt him, rather than flying past; in play, a grenade thrown past the edge of an
      enemy's tile bursts on it, and one thrown at a broken canister bursts on it. Checked headless
      only (BlakeGrenadeHitsGameTests).
- [ ] **(never tried)** Grenades blow up as bstone's (B): in Aliens of Gold's demos 0 and 1
      Blake lives to the end of the demo (demo 1: Goldfire goes down); a grenade that hits
      something shows the orange explosion (EXPL) and its blast hurts what's round it at once, not
      a moment later; one that meets nothing blows up about eight tiles out with the grenade's own
      burst (GREN E-I); one flying past a lamp or plant beside its path flies on unless it goes
      right through the middle of that tile; a grenade bursting in an open doorway hurts nothing.
      Saving mid-explosion and loading keeps its speed. The shareware plays one explosion sound.
- [ ] **(never tried)** Blast flashes and explosion noise (B and PS; game-info blast-flash): each
      enemy or crate a blast hurts shows a small bright burst on it for a moment; a floating bomb,
      transport or armed detonator caught in one doesn't (they blow up instead), nor does a PS
      cloaked enemy. A crate shot with the silent charge pistol wakes enemies in the same area
      that can't see Blake, as do the PS detonator, charge and anti-plasma shot going off (grenades
      and the generator don't, as bstone's). The burst
      doesn't show on the automap or count toward anything; a game saved mid-burst loads.
      Wolf3D's blasts show nothing new. Checked headless only (BlakeBlastFlashGameTests).
- [ ] **(never tried)** Projection generators shrug off blasts (B; actordefs blast.immune): a
      grenade bursting beside one, a crate or transport blowing up next to it, or a neighbouring
      generator going up leaves its health as it was, with no burst on it; a grenade thrown
      straight into one still hurts it, and the level is still won once the last one is gone.
      Checked headless only (BlakeGeneratorBlastGameTests).
- [ ] **(never tried)** Enemy shots stop on their own side's solid things (B and PS; actordefs
      BURSTONSOLIDS / PROJECTILETRANSPARENT): with a rent-a-cop, crate or canister between Blake
      and a spitting alien (or electro or liquid alien), the spit bursts on it and nothing is hurt;
      with another alien or a boss in the way it flies through and reaches Blake. Wolf3D's enemies'
      shots (Hans' and Schabbs' and the like) are unchanged. Checked headless only
      (BlakeShotBlockingGameTests).
- [ ] **(never tried)** Three small ones (B and PS): the vent drips (blood and water) drip
      unevenly, each frame 5 to 14 tics, no two drips in step (actordefs `random-tics`); Goldfire
      on floor 9 (MAP10) takes sixteen times as long to shoot down as elsewhere; info-area
      messages stay up 300 tics (about 4.3 seconds). In the editor, the actor window keeps a drip's
      random-tics when a frame's edited and saved. Checked headless only
      (BlakeSmallParityGameTests, StateFramesTests).
- [ ] **(never tried)** Barrier switches for another floor's barriers (B): on mission 1 floor 4
      (MAP05) the switch at 15,9 says "DEACTIVATING BARRIER / ON FLOOR 7" and the one at 17,11
      "... ON FLOOR 6"; taking the elevator there, the posts at 30,6..8 on floor 7 (and 34,59..61
      on floor 6) are dead and can be walked through. Back on floor 4, throwing it again says
      "ACTIVATING BARRIER ON FLOOR 7" and floor 7's posts crackle again, also when floor 7 was
      visited in between. Mission 4 floor 2 (MAP48) 51,1 for floor 1's arcs at 54,52, if it can
      be reached. A save made after the throw keeps it; dying on floor 4 after throwing it leaves
      floor 7's posts on. Checked headless only (BlakeOtherFloorBarrierGameTests).
- [ ] **(never tried)** A barrier switch with no link (B): mission 2 floor 1 (MAP17), the switch
      at 35,61, used from 36,61 facing west, says "WALL SWITCH NOT OPERATIONAL!!" with the no-way
      sound and doesn't flip, every time it's used. Other switches still work and say ACTIVATING /
      DEACTIVATING BARRIER. Checked headless only (BlakeUnlinkedSwitchGameTests); not heard.
- [ ] **(never tried)** An enemy chasing or patrolling right up against Blake steps aside or
      backs off rather than flickering through every facing on the spot until he moves away
      (STEPBACK actors are now only stopped walking nearer the player). Checked headless only
      (BlakeBumpGameTests: a cop chasing a standing player). Try also walking into a patroller.
- [ ] **(never tried)** Enemies in a room that runs across several floor codes with no door
      between notice Blake as soon as he steps into their part (game-info areas-mark-player,
      bstone's Thrust); before, they stood blind and still until a shot or a door woke them.
      Unit-tested only (AreasFollowPlayerTests). One enemy firing still wakes every enemy in
      connected areas, as bstone's T_Shoot does.
- [ ] **(never tried)** Rent-a-cops join in as soon as any cop near them opens fire, even ones
      walking away from Blake (game-info noise-carries-over: a shot is heard through the next
      tic, so an enemy earlier in the actor list hears it too). M1F1: walk west from the start;
      the cop patrolling west along row 54 should turn and chase once the others shoot.
      Checked headless only.
- [ ] **(never tried)** Floor bonuses (game-info level-bonuses, bstone's pinball bonuses): the
      last enemy killed shows "ALL ENEMY DESTROYED! 50,000 POINT BONUS!" in the info area with
      the roll-score sound; the last points item (or kill) taking the points ratio to 100% shows
      "ALL POINTS COLLECTED!"; with both and every informant still alive, "ALL INFORMANTS ALIVE!"
      follows. Two at once show one after the other, 7 seconds each, and a pickup meanwhile
      doesn't replace one (hud-messages Bonus priority). Leaving the floor and coming back, or a
      saved game, doesn't give them again. The enemy one checked headless only (AOG MAP02 + PS
      MAP01 killall: BlakeLevelBonusGameTests); the rest unit-tested only (LevelBonusesTests).
- [ ] **(never tried)** Score bonuses: an extra life every 400,000 points up to 4 lives, "GREAT
      SCORE! EXTRA LIFE BONUS!" with the extra-man sound; reaching 500,000 gives "GREAT SCORE!"
      with full ammo and health and 1,000,000 points; passing 9,999,999 gives "ROLLED SCORE
      DISPLAY!" (the same rewards) and the LED shows " rOLL " for about 8 seconds (the data
      files' dash picture is blank). Killing a mission's guardian alien (Aliens of Gold only)
      shows "GUARDIAN ALIEN DESTROYED! FIND THE EXIT..." ("...DESTROY ALL PROJECTION
      GENERATORS!" on mission 6). Headless with `give points` and summoned spiders
      (BlakeLevelBonusGameTests); the LED seen once in a window screenshot (2026-11-23).
- [ ] **(never tried)** Electro-aliens fire a burst of five bolts, not a stream of about 14.
- [ ] **(never tried)** Pushwalls slide at the original's speed, a tile every 32 tics (about half
      a second; game-info pushwall-speed 4); Wolf3D's still take 128. Unit-tested only.
- [ ] **(never tried)** Enemies behind a secret wall wake as it starts to move (game-info
      pushwall-joins-areas, bstone's TransformAreas). Planet Strike floor 1 (MAP02): push the
      wall at 10,58 from 9,58 and stay there; the cyborg warrior at 17,55 comes out within a
      second. Before, it stood still until Blake stepped off the area 0 floor. Checked headless
      only (BlakePushwallAreasGameTests, with the new `use` console command).
- [ ] **(never tried)** Planet Strike's charge units and packs blow up in an explosion on their
      tile or next to it (bstone's ExplodeStatics; actordefs `blast.becomes`): a grenade into a
      row of them sets off a chain, each a small CEXP burst that hurts Blake nearby. Floor 1
      (MAP02) has a row at 12-16,59. Aliens of Gold's stay put, as in the original. Checked
      headless only (BlakeChargeBlastGameTests).
- [x] Hanging turrets, as bstone's: a PDU grenade flies under one and bursts beyond it, and no
      blast (grenade, floating bomb, Planet Strike's APC) hurts it, even with the grenade next to
      it. The auto-charge pistol and slow fire protector's shots go past it to an enemy behind;
      the rapid assault weapon and dual neutron disruptor destroy it. Grenades also fly through
      electro-spheres (their blast still hurts them). Tested in-game 2026-11-25 (Planet Strike
      floor 1), plus headless BlakeTurretGameTests.
- [ ] **(never tried)** Planet Strike's teleporter walls to another floor come out at that
      floor's start (game-info teleport-to-floor-start): floor 1 (MAP02) teleporter 11,42 →
      secret floor 1 at 49,4, beside its own teleporter; that one back → floor 1 where Blake left
      (10,42). Before, Blake kept his x/y on the secret floor. Aliens of Gold still keeps the tile
      (floor 4 13,6 ↔ secret 1 13,6). Checked headless only (PlanetStrikeTeleportGameTests).
- [ ] **(never tried)** Wounding, blowback, pain attack, SMART running away, interrogating an
      informant (hint text), killing an informant warning.
- [ ] Barriers: switch toggles linked barriers, walk through when off.
- [x] Arc barrier shock (4 points, 1 in 16 a tic from each barrier in reach, none while off),
      re-activated barrier blocks again, barrier state after save/load both ways (2026-11-06,
      headless on AOG MAP02's row at 11..21,27..28: BlakeBarrierGameTests, toggled by
      game.trigger as a switch would). **(never tried)** the player standing in a barrier's tile
      as it comes back on.
- [ ] **(never tried)** An enemy in a barrier's tile as it's switched back on (M1F1's canister
      aliens): it's killed (barrier.damage 500, 127 in 256 a tic, as bstone's DoActor), and the
      barrier blocks again once it's dead or gone. Headless only (2026-11-23,
      BlakeBarrierGameTests, a held LcanAlien on 11,28).
- [ ] **(never tried)** Electro-sphere touch damage feels right: 4 at most every 3 tics
      (monster.touchtics; bstone zaps every 70 Hz frame and killed Blake in under a second).
      Headless only (2026-11-23, BlakeElectroSphereGameTests: 18 zaps in 60 tics).
- [ ] Food units: full, no token, vend, out of order.
- [ ] Elevator floor select; red card unlocks the next floor; teleporters; hub floors keep their
      state when revisited.
- [ ] Linked doors (floor 8 cell doors open together), walk-on color changes darken corridors.
- [ ] Machines: spheres, turrets, crates, floating bomb, generators → victory, outlets spawning
      electro-aliens, liquid alien, Goldfire warp.
- [x] Security light alert, steam, oozes, all six mission bosses (2026-10-27, headless:
      BlakeMachinesGameTests). Steam never hurts (bstone's doesn't); it only puffs while seen.
      **(never tried)** by hand: a boss fight to the death with real weapons, the bosses' attack
      info pictures, a level's own steam vents and oozes by eye.
- [x] End movie after a real win (2026-11-06, in the window, `--warp` + `killall`/`god`, walked
      onto the win tile): mission 1 (MAP10 20,8) ran Blake to the shuttle, played the shuttle
      movie, then "Mission 1 Successful"; mission 3 (MAP40 56,60) the Goldfire movie, then its
      briefing. **(never tried)** missions 2, 4, 5 and 6 (6's own movie).
- [ ] Lose screen ("Goldfire Transmission") typed out, scrolling up as it fills.
- [x] High-score name entry with a placing score (ratio column), 2026-11-06 after the wins above:
      the row is typed into with bstone's help line "ENTER YOUR NAME AND PRESS ENTER" (game-info
      high-scores entry-frame) and its block cursor (fonts.yaml BlakeSmall `cursor: "@"`; it was
      invisible before, Blake Stone's fonts having no character 128); Enter goes to the main menu,
      and High Scores there shows it (ratio 82), kept in config.cfg. Planet Strike's the same
      after its ending. Known: the name is kept as typed (bstone upper-cases it as it's typed;
      ours shows capitals either way), and a save's name has no cursor yet (Font5, no "@" cursor).
- [ ] Weapon charge after save/load.
- [ ] Charge packs give 1–8 units, the message says how many.
- [ ] Elevator panel: the floor's overhead map (seen tiles, keys, Blake); **(never tried)** a
      hidden area in the darker green.
- [ ] **(never tried)** The elevator doors on the elevator panel's map and the TAB popup shimmer in
      the cycling color 253, open or shut, as other doors stay plain; Planet Strike's teleporter
      map shows its doors plain (only the colour choice is unit-tested, RadarTests).
- [ ] **(never tried)** Ride the elevator off a floor with its door left open, then come back:
      the door beside the panel is shut and solid, and enemies behind it don't hear you through
      it (BlakeElevatorDoorGameTests checks the shut door headless, via `map`).
- [ ] Elevator stats: total points rises with kills and treasure (`count` shows Points).
      **(never tried)** an informant at 97–99% points saying where an enemy or treasure is left.
- [ ] Flickering lights: on for seconds, then a flicker, its dim frames plain and darker
      (`lighten lamp-dim -20` exaggerates the darker one). Lamps lit a little (side by side with
      an unlit and a bright copy, AOG floor 1: a small difference, as bstone's math gives).
      `lighten partial-bright N` retunes every lamp live (game-info lighten-levels); with
      Lighting, Show Floors and Show Ceilings on.
- [ ] Attack info: a bio-tech's animated picture beside "ATTACKING: BIO-TECH". **(never tried)**
      other enemies' pictures and texts (bosses, ooze, arc barrier, explosions, Planet Strike's
      own). Standing in ooze hurting is tested headless (BlakeMachinesGameTests).
- [ ] Status bar text as bstone's: health and ammo numbers plain (no shadow) with the ECG grid
      behind the health; the attack info's text with one shadow; the console keeps "ATTACKING:
      ..." as words, once while it's up. **(never tried)** Planet Strike's ammo number and the
      top bar's black shadow by eye.
- [ ] An electro-alien firing a stream of bolts (about 14) each volley.
- [ ] A new mission's first floor: "You must find the RED access card..." over the view, then
      with "Press a key." after ~2 seconds; not after loading a game. **(never tried)** Planet
      Strike's (area 0) text.
- [ ] The info area says "R.E.B.A. / AGENT: BLAKE STONE / ALL SYSTEMS READY." as a game starts
      and after a death, until the first message; then "NO MESSAGES.". **(never tried)** going
      on to the next floor keeps "NO MESSAGES.".
- [ ] Info area messages laid out as bstone's (centered lines, item picture, colored heading):
      seen for NO MESSAGES, a food token (TOKENS: 01), the slow fire protector, interrogating
      an informant (hint indented, gift) and the killed-informant warning. **(never tried)** the
      door, barrier, food unit, generator, transporting and Planet Strike detonator/teleporter
      messages, and the status bar hidden (they show as plain words over the view).
- [ ] Aliens of Gold's idle info area has a blank line above "NO MESSAGES." and above "FOOD
      TOKENS: n" (matched to DOS screenshots headlessly), and a food token says "FOOD TOKEN: /
      1 CREDIT" with no count; Planet Strike's keep bstone's tighter idle text and "TOKENS: nn".
      An AOG barrier switch adds "ON FLOOR n" under (DE)ACTIVATING BARRIER (seen on MAP02, game-info
      floor-text). **(never tried)** "ON SECRET FLOOR 1/2" on a secret floor's switch, and
      Planet Strike's in-game (no floor line).
- [ ] Palette cycling (game-info palette-cycles, bstone's CycleColors): the elevator map's
      player dot flashes black/white (seen). **(never tried)** keys flashing red on the elevator
      map, anything cycling in the menus, briefings and Planet Strike's teleporter map, and
      Wolf3D's menus unchanged (it has no cycles).
- [ ] TAB's popup map (game-info stats-popup, bstone's PopupAutoMap): Aliens of Gold shows the
      FloorStats picture with the whole floor map and quick stat bars, Planet Strike the stats
      only; any key closes it and play goes on (seen for both). The rotated map about Blake was
      seen with the default flipped. **(never tried)** Shift+TAB with a real keyboard (posted
      Shift didn't reach the game), a smaller view size's border after closing, the `automap`
      console command still opening the automap in Blake, and Wolf3D's TAB unchanged.
- [ ] **(never tried)** The auto charge pistol on WAIT: fire does nothing (no animation, flash or
      sound); held through, it fires as soon as READY lights.
- [ ] **(never tried)** Doors beside a floor trigger join their rooms: mission 2 floor 1's doors
      at 18,4 and 18,8 (west of them is door trigger 158); enemies through them hear shots, and
      their sound plays when the player's area is joined.
- [ ] **(never tried)** Explosions (floating bomb, transport, turret, generator) unshaded at a
      distance and the bomb's and transport's fading back as they burn; a generator lit a little
      before it blows; a distant guard a little brighter just after firing.
- [ ] **(never tried)** A broken alien canister (or an empty gurney) stays solid once its alien
      is out: Blake can't walk through it, nor an enemy. Planet Strike's morphing posts stay
      solid while they change.
- [x] Walking past an alien canister on the next tile over doesn't catch Blake (M4F1's large
      canister at 21,52, tried 2026-11-24): it blocks only its own tile, as a static thing does
      (BLOCKSTILE, bstone's FL_FAKE_STATIC).
- [ ] **(never tried)** The same past a gurney, pod egg, crate or Planet Strike morphing post;
      head-on, Blake still stops at its tile's edge, and each can still be shot.
- [ ] **(never tried)** Mission 4 floor 2 (MAP48), the elevator lobby: the volatile transport at
      38,29 stays parked on the elevator floor (as bstone's), and the one at 39,36 too. Before,
      it started inside the wall at 39,29, came out onto the canister at 39,30 and blew up there.
      Elsewhere transports and guards still go their patrol routes.
- [ ] Planet Strike's floors lit as bstone's per floor: area 0 from 1.07 tiles up to 57%
      (`fog`), area 3 to black far off. **(never tried)** the others by eye against bstone; a
      security cube's explosion slightly shaded on areas 2-3.
- [ ] **(never tried)** A water puddle only drunk at 15 health or less, healing past 16.
- [ ] Game Options → Switches: Lighting off (no shading), Show Floors / Show Ceilings off (plain
      colors), REBA Attack Info ("ATTACKING:" and the enemy when hit). **(never tried)** Show
      Ceilings by eye; the switches kept in config.cfg after a restart.
- [x] Enemies never step onto an area 0 floor (code 108, bstone's ElevatorFloor), nor off one.
      Checked 2026-10-27, headless on AOG MAP01 (BlakeKeepOutGameTests): row 18 of the room at
      6-20,14-22 is all area 0, and the guards chasing the player across it stop at row 19; with
      the rule off they step onto it. `actors` marks an enemy on such a tile "keep-out", and
      `where` shows plane 0's code. Area 0 isn't just the elevators: MAP01's start is area 1.
      **(never tried)** an enemy that starts on area 0 staying put.
- [x] Wall outlets and Goldfire's warp-in keep their timers through a save and load (2026-10-27,
      headless on AOG MAP04: BlakeLevelAIGameTests; `levelai` shows the waits). **(never tried)**
      with Goldfire already warped in once (last/chosen site, the later wait).
- [x] Goldfire's next wait (30 s to 4 minutes) starts as he's shot down and runs while he warps
      out, on floor 9 too (2026-11-06, headless on AOG MAP04 + MAP10: BlakeLevelAIGameTests).
      Outlets try their sides north, south, west, east, and can let an alien out onto a solid
      static, as bstone (LevelAIOutletTests). **(never tried)** by eye: Goldfire back on floor 9
      after a real fight, not a second after he warps out.
- [ ] Help pages (Instructions): ^AN animations (posts, arcs, turret, transport, guards) run
      while the page is up.
- [ ] Quit, End Game and new-game questions in bstone's words.
- [ ] Warp walls: on the same floor (MAP21 60,39) "transporting out", the view turns away and
      fizzles out, then "transporting..." where it leads; to another floor (MAP01 13,7) the
      same, arriving on the new floor. **(never tried)** Saving right after a warp. Checked
      2026-10-27 to another floor (MAP01 13,7, from 13,6): after "Get Ready, Blake!" the new
      floor's view fizzles in from black with "transporting...". Before that fix it faded in.
      The info area now shows "transporting..." on the black view and through the fizzle
      (checked by the PS teleporter, which takes the same warp in); a warp wall's not rechecked.

### Aliens of Gold v3.0 shareware (`--game blake-shareware`, the BS1 files)

- [x] Intro without the anti-piracy screen, v3.0's LINC screen in the title loop and menus (the
      terminal cleared in its color 4), missions 2-6 greyed and skipped by the cursor, mission 1's
      briefing, floor 1 plays; F10 quit shows the two order screens, then closes; Ordering Info's
      Planet Strike pages. Checked 2026-10-27; `--game blake` with only BS1 files plays it.
- [ ] **(never tried)** Logoff from the main menu shows the same order screens (same hook as F10).
- [ ] **(never tried)** Instructions' H_L / H_Shift key pictures; no `--game` with only BS1 files.
- [ ] **(never tried)** Mission 1 to its end: the shuttle movie, end briefing, high scores.
- [ ] **(never tried)** A mod's presenter text with `^DS00` (a texts/ end briefing, or game-info
      level-start-message for the next game): the last game's score printed in place, the text
      going on after it, and centered with `^CE`. `^PMnn` is play-tested headless
      (PresenterCodesGameTests); by ear, the song switches.
- [ ] **(never tried)** By ear: each enemy's one death sound, no SWAT wound sound; the digitized
      sounds the shareware left empty (8 bytes) stay silent.
- [ ] **(never tried)** A fresh high score table's order line reads " 1-800-APOGEE1" (v3.0's;
      the registered v1.0 says GAME123).

### Aliens of Gold's releases (`blake` = v3.0, `blake-v1`, `blake-v2`: the same BS6 names)

The checks above were made on v1.0's files, which `--game blake` now plays as `blake-v1`.

- [x] `--game blake` picks by md5: v3.0's files run blake (no message), v1.0's blake-v1, v2.1's
      blake-v2; `--game blake-v1` with v3.0's files plays blake. Checked 2026-11-15 in a window:
      v3.0's anti-piracy screen, Apogee logo, 1994 title, LINC menus with the price tag (terminal
      in color 4), Ordering Info's Planet Strike pages and adverts and 1-800-APOGEE1, Instructions'
      L and Shift keys, Switches' checkboxes, floor 1 and the status bar; v1.0's dark terminal and
      1-800-GAME-123 ordering page; v2.1's title, menus, L and Shift keys, MAP20's status bar;
      Planet Strike's menus still dark, its high scores still 1-800-GAME123. Headless: every floor
      passes the level checks and every thing shows on each release (BlakeReleasesGameTests and
      the blake cases, with PFWOLF_GAMEDATA on a folder of one release's files).
- [ ] **(never tried)** A play-through of the floors v2.1 changed (v3.0 has the same maps): the
      redesigned secret floors (MAP12/13 "Game1_Space/Secret2", MAP28, MAP87), MAP20's new room
      at 61,17, MAP33/34's objects at 11-12,29, and riding the elevators (its tile's area changed
      on most floors).
- [ ] **(never tried)** The fluid alien and slime glob frames v2.1 redrew (LIQS A-C, SPT1 D-F).
- [ ] **(never tried)** A v1.0 save loaded under v3.0 (they share the BlakeStone folder): it should
      load, with the newer maps on the floors that changed.
- [ ] **(never tried)** A fresh high score table: v3.0's order line reads " 1-800-APOGEE1", v1.0's
      and v2.1's " 1-800-GAME123".
- [ ] **(never tried)** Planet Strike's Instructions draw its own Shift key (shape 215, H_KSHIFT;
      it had none before).
- [ ] **(never tried)** Pause in Blake (AOG and PS): a bevelled box over the view, "Game Paused /
      Press any key to resume." in the bigger presenter font; the music and any sound playing
      (a door, an alarm) stop, and go on from where they were after a key. Wolf3D still shows its
      "PAUSED" picture.
- [ ] **(never tried)** F1 in play in Blake opens the Instructions; after starting a mission the
      main menu's INSTRUCTIONS is drawn plainly, no longer highlighted. F5 in play opens the main
      menu (no Change View). In Wolf3D (Apogee files) F1 still shows Read This!, F5 Change View.
- [ ] **(never tried)** The JAM cheat in Blake (registered AOG and PS): hurt, type J, A, M, then
      Enter: "YOU CHEATER!" in the info area, a "NOW you're jammin'!!" box; after a key, full
      health, every key card, every weapon, full charge, score 0. Holding M+L+I or B+A+T does
      nothing in Blake (still works in Wolf3D); the AOG shareware has no JAM.
- [ ] **(never tried)** "Auto Quick Load?" in Blake: start a mission, quick-save (F8), die with
      lives left: the question shows over the view; Y loads the quicksave and play goes on from
      it, N restarts the floor as usual (the border clean). Without an F8 or F9 this mission, a
      death doesn't ask. Wolf3D never asks.
- [ ] **(never tried)** Blake's Game Switches (AOG and PS): under the list, the highlighted switch's
      description ("TOGGLES LIGHT SOURCING IN HALLWAYS"...), changing as the cursor moves and as
      the list scrolls; the list's last row clear of it. The editor's menu preview shows it too.
- [ ] **(never tried)** Blake menu fades: leaving the control panel fades through dark red (AOG)
      or grey (PS), not black.
- [ ] **(never tried)** Blake top bar: "-- LOADING --" alone on it as a floor is entered (may only
      flash); Backspace+LShift+Alt puts "-- DEBUG MODE ENABLED --" in the floor name's place at
      once, with FLOOR and LIVES still there. Wolf3D's bar unchanged.
- [ ] **(never tried)** Blake presenter `^BE` (briefings, info screens): the beep rings out before
      the text goes on, each one heard on its own rather than overlapping.
- [ ] **(never tried)** Console `winmission` (cheats on) in Blake AOG and PS, and in Wolf3D:
      the game ends won, with its victory screens and high score (in Blake, the refusal below
      instead); `unlockfloors` then the elevator/teleporter lets you pick every floor.
- [ ] **(never tried)** Blake high scores with the debug keys on (Backspace+LShift+Alt, or
      `--cheats`): a finished game plays the "no way" sound and goes back to the menu without
      ranking or showing the high scores. A score over 9,999,999 (`give points` several times)
      shows in a brighter colour, its ratio too. Names stay as typed. Wolf3D unchanged.

## 1.10 Planet Strike (PS)

- [ ] **(never tried, no demos exist)** A real play-through of the first floors.
- [ ] Sector guard / tech warrior / alien protector names and sprites; bosses (giant stalker,
      spector demon, armored stalker, crawler beast); security cube.
- [ ] Morphing posts → spider mutant; killing a linked reptilian drops its posts.
- [ ] Cloaked cyborg shimmer and hit frame.
- [x] Door triggers 158–160 (smart switches) in play, 2026-11-06 in the window (walked onto with
      the arrow keys; `tp` doesn't set them off): AOG MAP04's 158 at 14,22 opened prison door
      14,19 and stayed; PS MAP03's 160 at 42,48 turned the switch at 37,50 on ("ACTIVATING
      BARRIER", v-spikes 39-41,50 up), more 160s left it on, the 159 at 44,52 turned it off, a
      159 with it off did nothing; PS MAP01's 158 at 28,26 woke the pro guard on 25,34 (it came
      for the player) and the trigger went. Known difference: bstone checks these each tic the
      player moves on the tile (a door held open while standing there); ours once, on entering.
- [ ] Teleporter, detonator, gold morph, ending. (Ending seen 2026-11-06: Goldfire morphed killed
      on MAP20, "You've defeated Dr. Goldfire!", the end movie, the closing transmission, then
      the high scores.)
- [x] New Mission from the menu during a game asks "Continuing past this point..." over the main
      menu (it was a black screen: the one-mission path skipped the menu that fades back in).
      Checked 2026-11-06 in the window: No goes back to the menu, Yes on to the skills; Spear's
      question shows over its main menu the same way; AOG's still comes over the mission menu.
- [x] The teleporter map warps you out and in, as a warp wall does (bstone's ex_transported).
      Checked 2026-10-27, floor 0 (panel 29,63) to Bio-Tech Labs: the view fades back in after
      the map, "transporting out", it turns and fizzles out, "Get Ready, Blake!", then the new
      floor fizzles in with "transporting...".
- [x] Shooting a dropped detonator sets it off at once (and breaks the cube); no "your ally"
      message (2026-10-27, PS floor 1: dropped by the cube at 8,44, shot from 2-3 tiles off
      well before its timer). It's small and on the floor, so it sits behind the gun when
      straight ahead.
- [ ] A detonator blows the closed doors round it open for good (`doors` says "blown open").
      Checked 2026-10-27 headless on PS MAP01 (`summon PlasmaDetonatorArmed` beside doors): the
      doors beside two went open for good, one left rubble; the locked door 54,36 stayed shut,
      and a door two tiles off wasn't touched. Only the detonator blasts doors, as in bstone
      (its only BlastNearDoors call). 2026-11-06, headless with the Detonator Demo mod
      (DetonatorDemoGameTests): a plain door beside it blown open, a one-way and a red-locked one
      left shut, one two tiles off untouched, the cube broken, and the blown door still open after
      a save and load. **(never tried)** by eye: the doorway's explosion and rubble, dropping it
      with the 7 key, and walking through the blown door.
- [x] No firing while Goldfire morphs; firing again once he's morphed. Checked 2026-10-27 on
      PS MAP20 (summoned, `killall`, fire tapped throughout): no shot from his death until
      GoldfireMorphed came on, 139 tics (2 s at 70 a second, as bstone's 60 + 8 x 10), then
      the first tap fired. A game saved mid-morph loads with firing still off until he's done
      (save v36, headless: BlakeLevelAIGameTests; `levelai` shows "Player fire"); bstone
      doesn't save its noShots. **(never tried)** by hand, in the window.
- [ ] Radar at 4x shows pushwalls seen beside somewhere seen (cyan), not at 1x or 2x.
- [ ] Radar turned so the way you face is up: a thing on the tile ahead shows above you, the
      room in front at the top; facing east, what's south of you is on the right.
- [ ] Help pages and story: Planet Strike's own pictures (keys 6 and 7, cannon, detonator,
      the story's pictures, the cube animation).
- [ ] **(partly checked)** A detonator caught in another's blast goes off 20 tics later.
- [ ] **(never tried)** Planet Strike enemies as bstone's (headless: PlanetStrikeEnemiesGameTests):
      the dog-boy mutant fires blue electro bolts, not green spit; a cyborg warrior, reptilian
      warrior or bio-mech guardian leaves a charge pack; a fission detonator's blast kills the
      enemies round it outright, and still hurts Blake 20.
- [ ] **(never tried)** Planet Strike's anti-plasma cannon (headless: PlanetStrikeCannonGameTests):
      a shot into a shut, unlocked door blows it open for good; a shot into an arc barrier makes
      it flicker out (crackling) and stay out; standing close, its second blast hurts Blake.
- [ ] **(never tried)** Planet Strike's machines and crates (headless: PlanetStrikeDeathsGameTests):
      a crate shot to pieces breaks quickly with no blast; a floating bomb or transport blows up
      in quick frames; with no fission detonator, key 7 says "NO FISSION DETONATOR AVAILABLE."
      Oozes bubble quicker than Aliens of Gold's, the electro-sphere flickers, the cyborg walks
      without the servo whir.
- [ ] **(never tried)** Planet Strike's idle info area (StatusBarIdleGoalTests): standing still
      on a floor whose next floor is locked, the info area adds "FIND THE DETONATOR!", or
      "DESTROY SECURITY CUBE!" with a detonator held, or "DESTROY GOLDFIRE!" on floor 19.

## 1.11 Rendering features

Use `--cheats` and the console (`tp`, `summon`, `where`) to get to them quickly.

**Tall walls, arches, sky** (`tall-walls-demo`)
- [ ] 2- and 3-story walls, tall textures, door lintels, arches with textured undersides, sky.
- [ ] Arch underside uses the ceiling flat when the tile has one.
- [ ] A tall door's lintel is flush with the wall, with an underside over the doorway (shut, open,
      opening); **(never tried)** standing in the doorway looking up, and a door set into no wall.
- [ ] **(never tried)** A pushwall carrying its height; diagonals with heights.

**High-res textures** (`hires-demo`; docs/dev/hires-textures-plan.md)
- [ ] Brick, emblem, tall windows, marble, runner, coffers and the door each sharp at 128 or 256
      next to their 64s, each one picture a story (two for the windows); the 64 side looks as the
      game always has (headless screenshots, 2026-12-13).
- [ ] **(never tried)** Walking the gallery: no shimmer or seams at tile edges on the 128/256 walls
      and floors; the 128 door sliding open and shut; `pitch` up to the windows' arches and down to
      the floor; `vid_render 1920 1080` and a small window; switching it off and on in Options → Mods.
- [ ] **(never tried)** A 128 or 256 texture on: a scrolling wall and flat, a wall patch, a
      see-through door, an animdefs animation, a diagonal wall, a flipped face, a pushwall, an
      arch's face and underside, a raised block's sides and top, a tile sky; a 128x64 wall (half a
      story, repeating) and a 128x32 patch.
- [ ] **(never tried)** A 128 wall on the automap (it shows the bottom story scaled to 64).
- [ ] Sprites by their spritedefs scale: the vase (64 | 256), chalice (64 | 128) and banner wall
      sprite (64 | 128) each the size of its 64 twin and sharper; picking up both chalices gives
      1,000 points (headless screenshots, 2026-12-13). **(never tried)** Walking round the vases
      close up and through the banners; the 128 chalice and banner from far off (no flicker); the
      sharp sprites with `vid_render 1920 1080`; a scaled enemy (spritedefs `GARD: 2` on blown-up
      guard art) walking, shooting and dying; a scaled weapon in hand; a scaled particle sprite;
      a scaled sprite in Blake's presenter; a scale that isn't a power of 2 (1.5, 3).
- [ ] **(never tried)** A mod's spritedefs with a bad scale (`GARD: 0`, `GARD: big`) or a name no
      sprite has: warned in the log and the signon panel, and the sprite left at 1.

**Stories** (plane-3 blocks with a start and stop, game-info `story`; docs/dev/story-level-plan.md)
- [ ] **(never tried)** `story 3` in E1M1 (cheat): its walls (up to story 1) are walked through,
      `wallheight 3` makes them solid again; `height 3-5` on a wall, then `story` 1, 4 and 6: solid
      only on 4; `where` says what each is.
- [ ] Drawn at stories 2, 3 and 8: walls going down to the ground, a bridge of floor blocks over
      drops, a raised row's sides and top, an overhead block's underside under a sky, rooftops
      from above (headless screenshots, 2026-11-08). **(never tried)** walking along a bridge and
      off its end, turning round over a drop, a very low eye height, high `vid_scale`, a level
      with a colored ceiling and blocks taller than it (hidden).
- [ ] Upper stories' edges and texture rows run straight, not in steps of 5 pixels or so: Rooftops
      Demo's outer walls and sign at 960x600 and 1080p, E1M1 unchanged (headless screenshots,
      2026-12-17). **(never tried)** in motion: walking along a tall wall, a tall pushwall sliding,
      a see-through door in a tall level, a guard on the street seen from a roof, rain over tall walls.
- [ ] **(never tried)** A pushwall pushed and stopped, then `story` changed and back: it's still
      there (its wall id is on plane 0 where it stopped).
- [ ] **(never tried)** A floor tile with a block solid at the player's story, drawn with its
      flats `sides:` texture, else a wall beside it's.
- [ ] Two blocks on a tile (`height 1-1,3-4`): a window at story 2 in E1M1's start corridor,
      its lintel's ceiling flat and the floor flat under it; a slab at the player's floor on
      story 5 with a gap below it (headless screenshots, 2026-11-08). **(never tried)** walking
      through a window in a wall (`height 1-1,3-6` on a wall at story 2), looking down through a
      gap at a lower block's top, two overhead blocks one above the other, `removewall arch` on
      a wall with two blocks, `where` on one.
- [ ] Pushwall stories: E1M1 on story 2 with `wallheight 4`, wall 31,55 tagged and pushed north
      with `lua game.trigger(7, 'A_MoveWall', 'north', '', '', '', 'story')`: a one-story hole
      with the floor and lintel left, the piece two tiles on (headless screenshots, 2026-11-08).
      **(never tried)** a secret pushwall with `A_PushWall(..., "above")` pushed by hand, game-info
      `pushwall-stories`, a push refused for needing three blocks (blocked sound), a piece
      stopping on a floor block and joining it, saving and loading mid-push, a pushwall at story 1
      in a multiplayer game.
- [ ] Stories, the rest: a door on story 2 over a drop sitting on a frame, rain falling into a
      drop, the automap's drop marks, the architecture demo on story 2 with `wallheight 1`
      (headless screenshots, 2026-11-08). **(never tried)** walking through a door on story 2, a
      see-through door on story 2, a diagonal walked over (story 2) and under (`height 3` on it,
      story 1), its slanted face and that enemies behind it still show, snow and splashes on a
      rooftop, particles bouncing into a drop and off a block's top, the automap's overhead
      line under an arch, a floor sky on a tile below the player's floor.

**Diagonal walls**
- [ ] Slide along a diagonal face; automap both styles.
- [ ] **(never tried)** Enemy sight and hitscan through the open half; rockets hitting the face;
      area number while standing in a diagonal tile.

**Wall sprites (fences, gates)**
- [ ] Seen from front, behind, oblique; collision and slide; guard can't see through a gate but
      can through a fence.
- [ ] **(never tried)** Rockets hitting a panel; knife reaching through a panel (expected to).

**Flats**
- [ ] Level-wide and per-tile floor/ceiling flats; see-through (0xFF) pixels.
- [ ] **(never tried)** An ECWolf map with flats; flats in Spear; high `vid_scale` frame rate.

**Footsteps** (`footsteps-demo`)
- [ ] **(never tried)** By ear: stone, dirt and metal steps sound right and sit under the other
      sounds; the walking and running cadence feels right (`stride` 2.5, `mintics` 12).
- [ ] **(never tried)** Another player's steps heard from where they are (network game).

**Movement Demo level** (`movement-demo`, Floor 1; MovementGameTests covers the boost pads and a
body riding the belt; seen 2026-11-15: the ice and belts render, the belt guard stands on them)
- [ ] **(never tried)** Playing it through by hand: the rink (sliding round the pillars to the
      cross, the guards skidding, a shot guard sliding), the mud pit's food and clip, both belts
      and the wind tunnel to the exit, the boost pads to the crown, the thud sliding into a wall;
      whether the belts' chevrons and scrolling match the way they carry you.

**Minecart Demo level** (`minecart-demo`, Floor 1; MinecartGameTests covers a whole lap, rolling on
through Path, Fire, Pain and Death, being held up by the player, and a dead cart blocking the
player and the other cart; seen 2026-12-17: the rails
meet at the bends, the cart from the front and side, shot and killed on the move)
- [ ] **(never tried)** Playing it through by hand to the exit; whether the two carts are fair;
      the cart from behind and at the diagonals as it turns.
- [ ] **(never tried)** Getting round two wrecks on the way in and at the exit; saving and loading
      with the carts rolling, and with a wreck (still in the way); a network game.

**Puzzles Demo level** (`puzzles-demo`, Floor 1; seen 2026-11-06: every panel opens and draws,
the keypad's note and code open its closet)
- [ ] **(never tried)** Solving each by hand and finding them fair: pipes (the valve's 8 s),
      safe dial, lockpick, wires, sequence, lights out, sliding picture, frequency (keys and
      mouse), power routing (each of vault / medbay / armory).
- [ ] **(never tried)** The needle failed: the barracks' three ambush guards come out; the shock.
- [ ] **(never tried)** The sequence won: the prisoner's door opens and he follows and fights.
- [ ] **(never tried)** The lockpick failed twice: it breaks (the smashed terminal), the
      retry message between.
- [ ] **(never tried)** The auto-hack tool picked up, then the wires terminal thrown with no puzzle.

**Puzzles in the editor**
- [ ] **(never tried)** Right-click a Puzzles Demo terminal → Try this puzzle (needle...): the
      game starts in front of it, facing it, the puzzle open (the launch itself was run by hand
      2026-11-06 from the command line it builds; the menu click wasn't).
- [ ] **(never tried)** Definitions: a wall's switch `puzzle` suggests the demo's puzzles,
      `fail` / `cancel` / `actions` suggest switch actions and stay one row each.
- [ ] **(never tried)** Check level on a switch with a misspelt puzzle: the warning.

**Puzzles** (`puzzles-demo`, `puzzle needle` with cheats on)
- [ ] The needle's panel in Wolf3D's menu window over a dimmed, stopped level; use on green
      bypasses, red fails, Esc backs out and the next Esc opens the menu (seen in Wolf3D 2026-11-06).
- [ ] **(never tried)** The panel in Spear (blue) and Blake Stone (green on black, BlakeHud title).
- [ ] **(never tried)** A controller: the stick's push as left/right/up/down, its Esc button
      backing out without opening the menu while held.
- [ ] **(never tried)** By ear: the needle's hit, miss and short sounds.
- [ ] **(never tried)** Wide screens and UI Scale above 1: the panel centered on the view; a small
      view size (the panel bigger than the view).
- [ ] **(never tried)** `A_Puzzle` on an actor's Use state; dying in a `pause = false` puzzle
      (it closes as backed out of).
- [ ] **(never tried)** Saving with the needle open from the menu (F2) and quick save, then
      loading: the panel's back with the needle where it was; a switch's puzzle then won
      throws that switch.
- [ ] **(never tried)** A switch's `puzzle:` by hand: the `retry-message`, `broken` wall shown,
      `skip-item` used up, a patch switch's puzzle, saving and loading in a lockout.
- [ ] **(never tried)** With others (LAN): one player hacking while the other plays on, the
      "is hacking" line, someone joining mid-game while it's open (it stays open for everyone,
      and the joiner sees the line), no desync (GameChecksum).
- [ ] **(never tried)** Recording a demo through a puzzle switch and playing it back the same.

**Wall patches + mirrored textures** (`patch-demo`)
- [ ] Ammo/button/lever/first-aid patches on the right faces; patch switches give items.
- [ ] **(never tried)** `flip:` mirrored faces (truck sides), patches stay unflipped, lintels and
      arches follow.
- [ ] **(never tried)** See-through door jambs.

**See-through doors** (`grate-doors-demo`)
- [ ] **(never tried)** A shut gate shows the room, floor, ceiling and guards behind it; a gate
      sliding open; two gates in a row; a guard standing in front of a gate and one behind it.
- [ ] **(never tried)** A guard behind a shut gate sees you, comes and opens it, but doesn't shoot
      through it; your shots stop at it; with `shoot-through: true` both get through.
- [ ] **(never tried)** Gates under a tall door's lintel; rain and snow behind and in front of a
      gate; a gate on the automap; save and load beside one.

**Shading** (`switch-demo` stations 6/7, `moody-lights`)
- [ ] `fog`, `light`, night levels; zone lights and tints; fade, strobe, pulse, flicker.
- [ ] **(never tried)** Zone effects set in game-info YAML; actions from actor states; a fade
      saved half way; arches/undersides and wall sprites in zones.

**Halo lights**
- [ ] Lamp halos, chandeliers, flickering lamp, colored lights, `lights` listing, muzzle flashes
      lighting a dark corner.
- [ ] **(never tried)** Doors opening/closing changing the spread; lights near diagonals;
      SwitchLight on/off in the dark; BareLightBulb.

**Weather**
- [ ] `weather rain/heavy-rain/snow/blizzard/none`: covered under ceilings, flats, arches, doors;
      splashes; gusts.
- [ ] **(never tried)** Weather with look up/down, widescreen, Blake/Spear palettes, fog/night
      levels, high `vid_scale`.

**Scrolling and animated surfaces** (`switch-demo` scroll room, stations 8/9)
- [ ] Scrolling walls and flats; switch starts/stops them; animated switch textures
      (STICKYLEVER, ALARMLEVER).
- [ ] **(never tried)** Scrolling on pushwalls, tall upper stories, diagonals, hub floors;
      save/load mid-scroll; animations by eye in general.

**View**
- [ ] Y-shearing: look up/down, centre, pitch reset on death; sprites and walls stay put.
- [ ] `eyeheight 6/32/56`; death drop from a mod with `death-drop-height`.
- [ ] **(never tried)** Eye height with diagonals, wall sprites, pushwalls, enemies close up.

**Big levels**
- [ ] **(never tried)** A real map using wall ids 65–255.
- [ ] A large (up to 256×256, non-square) UWMF level: plays, automap, save/load.

## 1.12 Gameplay features

**Switches** (`switch-demo`)
- [ ] Every station: doors open/close/hold, pushwall move, set wall, lights on/off, locked switch
      message, toggles, door-frame switches.
- [ ] **(never tried)** `A_MoveWall` with several tagged walls at once.
- [ ] **(never tried)** A switch with `locks:` (all of them, and `locks-needed` any-N): refused
      with the first missing key's message, or "locked" for an any-N one; `takes-key: true`
      using the keys up (status bar redrawn); the same on a patch switch.

**Removing walls** (`removewall`, `A_RemoveWall`)
- [ ] **(never tried)** A switch and a walk trigger running `A_RemoveWall` on tagged walls; an
      actor state's (its own tag).
- [ ] **(never tried)** Walking and shooting through the hole; enemies on the far side hearing
      shots once it joins two areas; the automap showing open floor there.
- [ ] **(never tried)** A diagonal wall, a wall beside a door (its jamb), a patched wall and a
      wall with an in-wall shooter removed; a removed secret pushwall counting as found.
- [ ] A tall wall removed with `arch` (the upper stories stay as an arch) and without.

**Destructible walls** (walls.yaml `destructible:`)
- [ ] Pistol, knife, an enemy rocket of a listed damage type and a blast break a wall (seen with a
      scratch mod); a type it doesn't list does nothing.
- [ ] **(never tried)** Health adding up over several hits, then a save, a load, and the rest of
      the hits; `to` stages; `spawn` rubble; `actions` opening a tagged door.
- [ ] **(never tried)** players-only walls ignoring enemy rockets; `secret` adding to the ratio;
      `objective` counting; floor/ceiling flats left behind; shotgun pellets (A_FirePellets).
- [ ] A wall with an `animation` crumbles, solid, then goes; saved mid-crumble and loaded, it
      finishes (seen headless with `breakwall`).
- [ ] A door's side wall broken takes the door with it; the other side goes back to a plain
      wall; still gone after a save and load (seen headless with `removewall` on E1M1's first
      door, never by shooting a breakable jamb by hand). **(never tried)** with `leaves: arch`
      on a tall-wall level (the lintel stays as an arch), a see-through door, a locked door.
- [ ] **(never tried)** A switch running `A_BreakWall` / `A_DamageWall`; a script's
      `game.onwallbreak` keeping a wall standing; a `to` stage after an animation.
- [ ] `destructible-demo` played through: glass, boards, cracked wall and secret, lever and arch,
      floor trigger, then the elevator (each seen in pieces with posted keys; never in one go
      by hand, nor heard).
- [ ] Editor: destructible-demo's MAP01 opened; the status bar's "breaks" text, the palette's
      "(breaks)", Check Level clean; the "B" badges, the lines from the floor trigger with Tags
      on, and the orange-red tint in 3D (all seen through UI Automation, not by hand).
- [ ] Editor: right-click a plain wall → Make breakable…, fill in the block, save it into a
      mod, play it, and shoot the wall down (the menu was only driven by UI Automation and
      reverted, never saved or played).

**Multi-key doors** (`key-demo`)
- [ ] **(never tried)** Open doors 80 (red+blue), 81 (all four), 82 (any two) in play; refusal
      messages name the missing key; the 2×2 key block on the status bar.

**Factions** (`faction-demo`)
- [ ] Allies fight axis; your shots don't wake allies; neutral brute only fights back.
- [ ] Prisoner: Use → joins and follows, steps aside to let you pass.
- [ ] **(never tried)** Followers through doors and across areas, fighting while following,
      retargeting to a nearer foe, `A_Follow`, ally-killed message, projectiles/blasts sparing
      allies, patrollers giving up.
- [ ] **(never tried)** No doorway soft-locks: an idle squad medic/guard in or near a doorway
      steps aside when you walk into it (squad bunched in a corridor shoves on along it,
      through the door); followers never stop on a door's tile; a stood-still neutral or
      prisoner beside you doesn't wander off until you walk into it.
- [ ] **(never tried)** After a fight where the squad (or a medic) lost sight of an enemy, walking
      into your followers: they stop against you rather than walk through you; enemies after
      one of your squad don't walk through you either. Dead allies stay down once the last
      enemy dies. A prisoner used just as it steps aside stops rather than gliding on.

**Medics** (`medic-demo`)
- [ ] **(never tried)** A real play-through by hand: medic revives corpses, bosses never raised,
      revive sounds by ear.

**Player classes**
- [ ] Class menu; damage/speed/ammo factors felt in play.
- [ ] **(never tried)** `damagedealt` in combat, `sidemove`, `restrictedto` items, armor placed
      in maps, armor reset on respawn.

**Holster Demo** (`holster-demo`)
- [ ] Switching weapons lowers the old one and raises the new one.

**Bob Demo** (`bob-demo`)
- [ ] **(never tried)** By eye, each weapon's style as the README's table says (only the pistol's
      U and the gatling gun's heave have been screenshotted); `give` the blue guns and Knife2 for
      the rest; a bogus `weapon.bobstyle` warns once; with Holster Demo on too.

**Camera and spectating**
- [ ] `spectate`: cycle actors, player body sprite.
- [ ] **(never tried)** Automap while spectating; save/load while spectating; spectating in Blake.

**Scripting** (`fireball-demo`)
- [ ] Fireball wall, `onlevel` messages, eruption every 840 tics.
- [ ] **(never tried)** A `game.message` from `game.onlevel` seen on screen (lost until 2026-12-15;
      LevelStartMessageGameTests checks it's up, headless, in a new level, a loaded game, a demo and
      a Planet Strike warp): the greetings of boat-demo, secrets-demo, fonts-demo and
      transitions-demo after "get psyched", and Blake's warp between floors still saying
      TRANSPORTING OUT, then TRANSPORTING...
- [ ] **(never tried)** Recording + playing a demo with hooks; hooks in a netgame (join reason
      "loaded"); hub return reason "returned" (Blake).
- [ ] **(never tried)** Event hooks in real play (`ondamage`/`onkill`/`onsight`/`onspawn` "new" are
      covered by ScriptHookGameTests): `ontrypickup` refusing an item and `onpickup` amounts;
      `onsecret` on a pushwall; `onuse` taking a door or switch press; `onplayerdeath` from a
      shot, time running out and being caught (stealth); `onspawn` "restarted", and "respawn" and
      "join" in a netgame.
- [ ] **(never tried)** The second batch of hooks in real play (`onactorspawn` at level start,
      `onfire` refusing, `onenter` for the player and `onhud` drawing are covered by
      ScriptHookGameTests): `ondoor` keeping a door shut against the player and an enemy;
      `onpushwall` and `onswitch` refusing; `onexit` holding a level open; `onteleport` on
      A_Warp/A_TeleportTag (and an enemy on a "monsters" pad); `onenter` for enemies; `onrevive`
      (medic-demo); `onfactionchange` (faction-demo prisoner); `onweaponswitch`, `ongive`,
      `onpowerup`; `onobjective`, `onchain`, `onstealthkill` (Midnight Assault-style mods);
      `ontimeup` on a timed level; `onfrag`, `onflag`, `onmatchend` in a netgame; `onmusic`
      and `game.music` by ear; `ontally` text on the Wolf3D tally (intermission.yaml `script`,
      top centre) and how it looks; a `game.command` typed in the console.
- [ ] **(never tried)** A* chasing in real levels (`game.onchasedir` returning `monster:pathto(target)`;
      ScriptHookGameTests covers one guard round one wall): many enemies at once (frame time with
      `perf`), locked doors and NOLOCKEDDOORS/NEEDSPLAYERKEY/NODOORS enemies, dogs (they dodge), Blake Stone's
      enemies, a 256x256 UWMF level, a pushwall moving across a path, and a netgame staying in step.
- [ ] **(never tried)** Enemies waking each other by a script (`actor:alert`, `actor.alerted`,
      `actor:canhear`; ScriptHookGameTests covers one guard behind a wall, in ambush or not): one
      asleep out of reach, a stealth-only level (the player's caught), `notarget`, an ally of the
      players, Blake Stone's enemies, and a netgame staying in step.
- [ ] **(never tried)** An enemy asleep (`think: T_Sleep`; ScriptHookGameTests covers one in sight,
      one hearing a shot and one right beside the player): knifed or shot asleep, on an ambush tile
      (no noise wakes it), a disguised player, two sides fighting beside it.
- [ ] **(never tried)** `actor:move(dx, dy)` in play (ScriptMoveGameTests covers the player against
      walls and a living guard's 3/8-tile limit): a dead body sliding (and staying on the tile it
      ends on), a walk-over trigger or floor code stepped onto by a move, `onenter` told of it, a
      riding player, pushwalls and doors in the way, diagonals and wall sprites, a netgame in step.
- [ ] **(never tried)** Setting an enemy's `angle` in play (ScriptHookGameTests covers a standing
      guard turned round to see the player): the sprite turning on screen, a diagonal way, one
      walking (it keeps its way), Blake Stone's enemies, a wall sprite's panel, a netgame in step.
- [ ] **(never tried)** movement.lua (movement-demo; MovementGameTests covers a player on ice, mud
      and a conveyor in a straight hall): how ice feels (turning, strafing, running), a `kick` pad
      (facing and fixed), `onbump`, guards skidding on ice, a body shot on ice sliding on, a
      riding player, a save/load mid-slide (they stop), a netgame in step.
- [ ] **(never tried)** `weapon-limit` by hand (TwoWeaponsDemoGameTests covers taking, swapping, the
      rounds left in a weapon, and a save): `swap: never` and its message, Blake Stone and Planet
      Strike with a limit (the auto-charge pistol kept, enemies' drops), swapping while a power-up
      holds the weapon, on a story, beside a door (Use opens it) and beside someone to talk to, a
      vending machine selling a weapon with no room for it.
- [ ] **(never tried)** `weapon-limit` in a netgame: co-op (each player's own hint, one taking what
      another put down, staying in step) and deathmatch (the weapon stays, the old one vanishes).
- [ ] The loadout menu (Two Weapons Demo): picking, a third pick, Ready greyed with one, Esc from the
      skill menu, starting. Done 2026-12-21 with the keyboard, in Wolf3D only.
- [ ] **(never tried)** The loadout menu with a controller and the mouse, with player classes before
      it (a class that can use fewer weapons), in Blake Stone, Planet Strike and Spear, and with
      more than ten weapons (it scrolls).
- [ ] The lobby's Weapons row. Done 2026-12-22 on one PC: stepping through the sets, each player
      starting co-op with their own, one dropping a weapon with G, the two staying in step.
- [ ] **(never tried)** The Weapons row with a change of class, dying and joining mid-game with picked
      weapons, two real PCs.
- [ ] **(never tried)** The drop weapon key by hand: on a story, beside a wall, another player
      taking it at once in co-op, its Customize Controls row only with a limit, and bound
      to a controller button.
- [ ] **(never tried)** `other-weapons` with several weapons (`spacing-x`), on a full-screen HUD.

## 1.13 Sound and music (by ear)

- [ ] AdLib music in each game, incl. drum re-strikes; PC speaker and AdLib sound effects;
      digitized sounds.
- [ ] Sound and music volume sliders; music off/on.
- [ ] **(never tried)** Mod `music/` OGG/MP3/WAV/IMF: loudness next to IMF, loop seam, long MP3
      start-up time.
- [ ] **(never tried)** Mod `sounds/` WAV/OGG/MP3/.pcs/.adl.
- [ ] `playsound`, `changemus`.
- [ ] Sounds of new features: CTF/heist/domination cues, taunts, medic raise, switch sounds.
- [ ] **(never tried)** Held chaingun (and MG, fast pistol) against Wolf4SDL: each shot cuts off
      the last (the weapon channel) rather than piling up; Hans/Hitler/Spear bosses' bursts the
      same (sound-seq `channel: boss`); in a long fight, death screams and boss sightings play to
      the end instead of being cut off by gunfire (shared voices: free first, then the oldest).

## 1.14 Mods

- [ ] `--file` with a folder, a `.pk3`, several at once (later wins).
- [ ] `mods/` folder next to the exe; Options → Mods: toggle, the list scrolls past 8 (6 in
      Blake) with arrows and "4 of 52", other-game mods greyed, restart prompt, `mods.cfg` written.
- [ ] With a stand-alone game running, a mod for it switched on in Options → Mods loads over the game, not under it
      (`mods` in the console lists them in load order).
- [ ] The highlighted mod's description under the list follows the cursor, "..." when it's long; F1
      opens its details page (whole name, version, author, needs, all of the description): arrows,
      PgUp/PgDn/Home/End scroll it, Enter switches the mod on and off, Esc goes back to the list.
- [ ] **(never tried)** The same with a controller: Y opens and closes the page, the stick scrolls.
- [ ] **(never tried)** Options → Mods: Tab, the middle mouse button and controller X open the
      mod catalog in the browser ("opening in your browser" message, then back to the list).
- [ ] PgUp/PgDn move a screenful and Home/End to the first/last item in any menu (episode and
      level select, lobby, Options); in a menu that doesn't scroll PgUp/PgDn go to the ends.
- [ ] **(never tried)** Options → Mods restart inside a stand-alone game.
- [ ] **(never tried)** High scores per mod set (`modscores.dat` in the config folder): a score
      made with a mod shows only with that set of mods (any order), not without mods or with
      another set; switching the mods off brings back the game's own table from `config.cfg`.
- [ ] A mod with `key: !remove` takes base keys out.
- [ ] Mod `texts/` replaces HELPART / an end text; **(never tried)** Blake texts from `texts/`.
- [ ] Mod `maps/` `.wad` and `.uwmf` levels replace and add levels.
- [ ] Mod `graphicdefs/` crops (multiplayer-pk3 class faces).
- [ ] Pictures in nested `textures/…/` and `sprites/…/` folders load.
- [ ] Stand-alone game (SA): boots with no Wolf3D data, plays MAP01.
- [ ] **(never tried)** A mod game built on `wolf3d`; two game mods at once; saves and
      multiplayer in a stand-alone game.
- [ ] **(never tried)** A real WDC/ChaosEdit mod through `--make-mod <folder>`: the base game it
      picks, the report, then `--file` the made mod and play a few levels (new walls, sprites,
      pics and sounds by their placeholder names; an edited data file gives the "changed since"
      warning).
- [ ] **(never tried)** A mod whose actordefs use one-line frames (`- GARD A -1`, `frame: GARD B
      10` with an action, `goto Chase`): it loads and its actors play as the long form did; a bad
      line (`GARD A ten`) stops the load with the file and line.
- [ ] **(never tried)** `--make-mod` on Spear, Blake and Planet Strike files; `--overwrite` after
      renaming chunks keeps the names.
- [ ] **(never tried)** Hub Demo (`--file hub-demo`), played by hand: each elevator lever and the
      pool go to their level and the lever flips; each level's elevator comes back in the right
      spot facing out; the emblems survive the trips and the vault door names the missing one,
      then opens with all three; the vault elevator wins (victory tally, no end text). Also:
      dying in a level and in the hub, saving and loading mid-hub (kept levels, entrance), and a
      second trip into a finished level (back at its elevator, enemies still dead, its elevator
      switch up again and taking you back to the hub; the hub's lever up again too).
- [ ] A hub kept between missions (game-info `keep-while-away`, the Midnight Resistance
      prototypes' safehouse): it's as it was left after a mission of another cluster, the mission
      starts afresh (headless, 2026-12-16). **(never tried)** by hand: the panels, dying in a
      mission, a new game forgetting the hub.
- [ ] Things behind a wall on another story (a plane-6 story that's open there: the prototypes'
      snipers) are placed and drawn (headless screenshot, 2026-12-16). **(never tried)** by hand:
      shooting them in their windows, them shooting back, none showing through a wall.
- [ ] **(never tried)** Mission Demo: the elevator used with objectives left stays up (refused),
      then works once they're done. Floor 2 (The Transmitter): the gold-key elevator tried before
      the transmitter's wrecked says so and keeps the key (status bar), then takes you out (and
      the key) once it's down. MissionDemoGameTests plays this by demo; by hand it's unplayed.
- [ ] **(never tried)** A mod with misspelt keys (`deathcam: true` in its game-info.yaml, a
      `helth:` actor property, an `SOILD` flag): the signon screen lists each as "isn't read" with
      its file and line, at most three a file then "N more ... (listed in the log)"; the log has
      them all, and the mod still loads. The example mods and multiplayer.pk3 give no such warning.
- [ ] **(never tried)** YAML short forms (2026-12-14): the first-switch tutorial's mod (a switch
      on wall 7, which pfwolf.pk3 now writes `'7': [BSTCELB1, BSTCELB2]`) works and wall 7 keeps
      its cell textures; a mod of your own giving `108-111: { class: Officer }` puts officers
      where E1M1's standing guards were, facing their own ways. (Every demo still plays
      trace-identical, so the game's own walls and things read as before.)
- [ ] **(never tried)** game-info split into game-info/maps.yaml (Wolf3D, Spear, Blake, Planet
      Strike): every episode's levels, names, music and par times as before; the editor's
      Definitions window lists the levels and its Edit YAML opens game-info/maps.yaml; a mod with
      its own game-info/maps.yaml has a level's properties saved there by the map editor, not into
      its game-info.yaml.
- [ ] **(never tried)** A menudefs component written `params: { x: 68, ... }` in the menu window:
      dragging it moves it and saves it as one mapping still; a list-form menu saves as a list.

### Example mods (`examples/mods`, built 2026-10-29)

Each was checked headless (it loads with no warnings, and the parts console commands and `lua`
can reach), not played by hand.

- [ ] Boat Demo (`--file boat-demo`), driven windowed: boarded from the pier; the throttle meter
      filling on the status bar; `vehicle.dockmessage` kept up beside the pier; on foot, stopped
      at the dock's edge, not walking into the river (`blocktile: all`). **(never tried)**: the
      motor sound, the throttle dying away with back, steering down the river, the boat stopping
      at the docks, getting off (the thud, the boat left where it was) and back on; standing on
      the boat's mooring tile once it's gone. Guards on the banks don't wade in. The gun nest's
      use message going while you man it, facing the yard, fire (no ammo used, half damage
      taken), step off behind it; the yard's enemies flanking through the door. Save and load
      while riding and while manning the gun.
      2026-11-11, with Midnight Assault's boat, nest, gun, docks and sky, driven windowed: the
      dinghy rocking at the pier; the slat docks; the river-valley sky; the nest manned, MA's gun
      in hand, firing and killing the officer. **(never tried)**: the boat rocking while you
      ride it (or hidden); the nest gun's two shot sounds by ear; MA's boat sound as the motor.
- [ ] Vehicles Demo (`--file vehicles-demo`), driven windowed (`tp` to place the vehicle):
      both board; the jeep's throttle and meter, stopping dead at a wall, braking into reverse
      (the meter full in reverse), coasting to a stop; use opening the motor pool's door from
      the seat; running a guard and a dog down (their clips picked up on the way); getting out
      at the side with the jeep left beside you; in the tank, 2 not changing from the cannon, a
      shell killing a guard, guards crushed, the pistol back on climbing out; saving in the tank,
      getting out and loading it again (riding, cannon in hand; out after, the pistol back).
      **(never tried)**: "No room" boxed in; a quarter of each hit in the tank (god mode was on);
      crushing in reverse; dying in the tank (the cannon gone); the bunker's door; the sounds by
      ear. Seen: the use message of the vehicle you just got into stays up a moment.
      2026-11-11, with Midnight Assault's tank, shell, flats, sky and sounds, driven windowed:
      the tank (front view) in the motor pool, boarded, its icon on the bar's blue; the beamed
      ceiling; the day sky over the courtyard; a shell's red blast killing the dogs. **(never
      tried)**: the shell seen in flight from the side (its 8 views) and the quake; the tank's
      engine, gun and blast by ear.
- [ ] The mech in the Vehicles Demo (2026-12-22; `vehicle.movement: walk`, `vehicle.strafespeed`,
      `vehicle.eyeheight`, `A_Quake(7, 7, "own")`). Seen, with console commands and a held arrow key:
      boarding, the view up at 54 and back to 32 on climbing out; walking and running forward,
      back and sideways at the actordefs' speeds, stopping at walls; a guard stopping it at a
      walk and trodden down at a run, ahead and sideways; the guns firing and killing; 40% of a
      hit taken; saving and loading aboard. **(never tried)**: how it feels to drive by hand
      (mouse, controller, diagonals); the footfalls and guns by ear; whether the footfall's shake
      is too much or too little; the wreck (single player starts the level again too soon to see
      it); its walking frames from another player's view; a real netgame, only the rider's view
      shaking; the view easing up and down as it's boarded and left.
- [ ] Weapon layers and the mech's twin chainguns (2026-12-23; `A_Overlay`, `A_OverlayOffset`,
      `A_OverlayFlags`, `A_ClearOverlays`, `A_ReFire("State")`; save version 49). Seen headless in
      the Vehicles Demo: both guns at rest and firing in turn, the left one mirrored, at 640x400
      and 960x540; a save and load mid-burst with the left gun still firing; the made-over mech
      standing, its wreck's blast and scrap. **(never tried)**: by hand and by ear; the guns
      with the weapon bob on; climbing out mid-burst; a layer behind the weapon (below 1), "nobob"
      and "nolower" in a game; layers on a weapon with Deselect/Select states; someone joining a
      netgame while a player fires them; the mech walking, from another player's view.
- [ ] The mech's view bob (2026-12-22; `vehicle.eyebob`, Game Options → Vehicle View Bob,
      `vehiclebob`). Seen, frame by frame headless: the view 4 down as each foot lands and level
      between, level again once stopped, steady with `vehiclebob 0` (kept in config.cfg).
      **(never tried)**: how it feels in motion, capped and uncapped, and with the footfall's
      shake on top; the menu row in Wolf3D's, Blake Stone's and Planet Strike's Game Options.
- [ ] Vehicles in multiplayer (2026-11-15; the Vehicle Arenas pack outside the repo, `D:\projects\Wolf3D\Vehicle Arenas (PFWolf)`,
      or any map with a vehicle). Seen headless with `addplayer` + `gamemode deathmatch` (Lua
      `jump('Use')` boarding): a rider drawn to the other as the vehicle (Ride state), the
      wreck where a rider was killed, another jeep back on the free spot after
      `vehicle.respawntics`. **(never tried)**: a real netgame, the guest boarding with the use
      key (Actor.UsedBy: before it, every machine boarded its own player); RideSee/RideMissile
      animating as the rider drives and fires; running a rival down at speed (a frag, the kill
      feed) and never a teammate in team deathmatch; a tank shell's blast fragging a rival (and
      hurting the crew a little); someone joining mid-game while another rides (net state v20);
      a dead rider coming back on foot; a vehicle barrier (docktile) keeping vehicles off a door.
- [ ] Who's riding a vehicle (2026-11-16; `vehicle.ridersprites`, Vehicle Arenas' jeep, tank
      and boat with multiplayer.pk3's "Play as" classes). Seen headless (`addplayer GuardPlayer`
      etc., Lua `jump('Use')` boarding, `controlplayer 1` to look): a Guard and a Dog at the
      jeeps' wheels, a Mutant in a jeep and an SS up out of the tank on VA01, an Officer in the
      boat on VA02; an Officer up out of the tank's new art (Midnight Assault's, 2026-12-23) on
      VA06. **(never tried)**: a real netgame lobby's "Play as" then boarding; B.J. and the other
      classes in every vehicle; the driving and firing frames (RideSee/RideMissile) with someone
      really driving and firing.
- [ ] Vehicles seen from 8 sides (2026-11-16; Vehicle Arenas' jeep drawn from all 8 since
      2026-12-23, and its tank, boat and mech). Seen headless on VA06: a parked jeep, one
      with a Guard at the wheel, and a killed rider's wreck, each walked round in 8 steps; boarding
      a parked jeep on VA01, VA05 and VA06 turning you its way, with open ground ahead; a parked
      tank (VA01) and mech (VA08) walked round, and a tank and a boat with B.J. in them.
      **(never tried)**: a jeep driven past you in a real match (the views changing as it turns,
      the tyres rolling, the rider's shot);
      getting out leaving it facing the way you faced, then walking round it; a deathmatch
      respawn facing as the map has it; every class's head from every side in the game (looked at
      as pictures only); a jeep's 1.75-tile side view and the
      tank's 2-tile one against walls, doorways and other vehicles; the tank's, boat's and mech's
      firing and wreck frames from the side (looked at as pictures only).
- [ ] Boats and gun nests in multiplayer (2026-11-16; Vehicle Arenas' VA02 River Crossing,
      `--warp VA02`). Seen headless: a boat rider drawn to the other player as the boat, its
      dock prompt by the island, the boat's wreck and another back at its mooring after 20 s,
      domination's three points (B taken from the island), a gun nest manned. **(never tried)**:
      driving a boat by hand round the lake and through the ferry stretches (it should stop at
      every dock, bridge rail and the island's ring); getting off onto a bridge rail; a jeep or
      tank on a bridge (not off its sides, not onto a shore dock); the guest manning a nest in a
      real netgame (A_Mount through Actor.UsedBy); being shot off a nest; the river's current
      scrolling south.
- [ ] Tank shells breaking walls in multiplayer (2026-11-16; Vehicle Arenas' VA03 Ruined Town,
      `--warp VA03`). Seen headless: a shell fired at a house wall cracks it, a second brings
      down the 3 walls in its reach (rubble, the way through open), King of the Hill's 5 spots
      and holding the church. **(never tried)**: firing the tank's cannon by hand at houses; walls
      breaking alike on both machines in a real netgame (lockstep), and for someone joining
      mid-match after walls are down; driving a jeep over the rubble; whether the town opens up
      too fast over a 10-minute match (each shell hits every house wall within 2 tiles).
- [ ] Ice in multiplayer (2026-11-16; Vehicle Arenas' VA04 Frozen Depot, `--warp VA04`, its
      scripts/vehicle-arenas-ice.lua keeps each player's slide in actor temp2/temp3). Seen
      headless: a push on the pond glides on after it stops and on snow it doesn't; a save made
      mid-slide loads with the slide carrying on; CTF starts with both flags home. **(never
      tried)**: driving a jeep and the tank onto the pond by hand (feel, steering, the thud
      into a boxcar); someone joining a real netgame mid-match while a player slides (it should
      stay in step: no desync); the night's darkness and the lamps by eye.
- [ ] A map's own Horde waves and vehicles in Horde (2026-11-16; Vehicle Arenas' VA05 Last Stand,
      `--warp VA05`, `addplayer; gamemode horde`). Seen headless: wave 1 sends VA05's guards and
      dogs (not the game's mutants), a wrecked jeep comes back at its spot, the lobby's mode
      logic (GameModeTests). **(never tried)**: the lobby offering VA05 for Horde only; a whole
      10-wave match to Hans and the win; DM01-DM04 with the pack on still sending mutants;
      running enemies down and the gun nests against a wave; a real netgame.
- [ ] Heist with vehicles (2026-11-16; Vehicle Arenas' VA06 Gold Rush, `--warp VA06`,
      `addplayer; gamemode heist`). Seen headless: a jeep's rider picking up a cross (the rope
      moves to Red) and a silver key; the counts (34 crosses, 8 chalices, 8 chests, 4 crowns, 6
      keys, 17 guards). **(never tried)**: the silver and gold doors opened with keys carried
      from the posts and towers; a key lost on a rider's death and coming back at its post; the
      vehicle barriers keeping jeeps out of the bank; a whole Heist match to 100.
- [ ] Tall rock and speed strips with vehicles (2026-12-23; Vehicle Arenas' VA07 Canyon Run,
      `--warp VA07`, its scripts/vehicle-arenas-boost.lua). Seen headless: a jeep pushed round
      both diagonal bends, through the tunnel, over the bowl and under the bridge, stopping at a
      cave mouth its rider can walk into; its rider taking blue's flag home; a strip 1.6 times as
      fast as the sand beside it; all four modes starting; a save loading. **(never tried)**:
      driving the roads and strips by hand (feel, the bends, a tank in the tunnel); a boost in a
      real netgame, and for someone joining mid-match (no desync); the caves' and the canyon's
      echoes by ear; the frame rate full screen on a slower machine.
- [ ] A mech in multiplayer, conveyors and a three-door gate (2026-12-23; Vehicle Arenas' VA08 Iron
      Foundry, `--warp VA08`, its scripts/vehicle-arenas-belts.lua). Seen headless: boarding the
      mech, other players seeing its guns flash, its rider dying (one wreck, gone after 15 s, a
      new mech after 90 s); the gate opened from the mech and from a jeep, and going through; both
      belts carrying a player and the mech; the molten metal's damage; a flag brought home, the hill
      held, all four modes starting; a save made on a belt in the mech loading; dying alone in the
      jeep, tank or mech starting the level again on foot (it used to leave you "in" it: Vehicles
      Demo too). Seen over loopback, three machines with scripted controls, every check matching:
      the mech boarded, walked, firing, killing and killed, a belt, the gate, and someone joining
      while it fires and while its rider stands in the metal (that one went out of sync until
      damaging floors stopped remembering the last frame's clock). **(never tried)**: walking the
      mech by hand (feel, its view height in the hall, its stomp); a whole king of the hill match;
      a netgame between two real computers; the hall's echo by ear; the
      frame rate full screen on a slower machine (its walls take up to 14 ms a frame at 1920x1200
      here, against Canyon Run's 10).
- [ ] A harbor fought over by land and by boat (2026-12-23; Vehicle Arenas' VA09 Harbor Raid,
      `--warp VA09`). Seen headless: domination's three points each taken, the hill held in the
      crate yard, a flag taken and brought home. Seen over loopback, two machines with scripted
      controls, every check matching: king of the hill, domination, capture the flag and team
      deathmatch starting; a boat boarded, sailed round the barge and left on the islet's dock while
      the other player walks to the yard. **(never tried)**: driving a jeep and the tank between the
      crates and under the cranes; bringing a boat up to the ship's three doors by hand; whether the
      islet is too easy to hold; a whole match; how dark the night and the rain are by eye; the
      frame rate full screen on a slower machine (its walls take up to 13 ms a frame at 1920x1200
      here).
- [ ] **(never tried)** Weather Demo (`--file weather-demo`), Floors 1-3 by hand: no rain under
      the porch, the gallery, the arches, the doorways and the elevator room, and its splashes
      on the courtyard floor only; looking up and down in it; Floor 2's squalls thickening,
      thinning and stopping over a few minutes (and whether flakes show over the barn's inside
      walls next to its open side: a headless shot had a few there); Floor 3's fires flickering
      and the ash on the smoke sky; speed with heavy rain at a high `vid_scale`.
- [ ] **(never tried)** Secrets Demo (`--file secrets-demo`): the gallery's three pushwalls
      pushed quickly so they slide at the same time, side by side (how they draw), and their
      treasure still there after; saving and loading while they move; the nook's walk trigger
      (counted as a secret, the extra life appearing); "Secret n of 5" for each; the ambush
      guards staying put on a shot while the others come; the secret elevator going to MAP10
      and MAP10's elevator to Floor 2; the tally's secret count. (Headless: the vault lever's
      four walls were seen sliding together through `game.trigger`, nothing else.)
- [ ] Arsenal Demo (`--file arsenal-demo`), driven windowed: the shotgun fired from its tube and
      reloaded a shell on R; a grenade cooked, thrown, landed and blew up (hurting the thrower
      close by); the rifle zoomed with Z and its zoomed shot killed an SS at the far end; the
      silenced pistol fired. **(never tried)**: picking each one up in turn and its message;
      the shotgun's shell-by-shell loop to full and fire cutting it short; grenades bouncing off
      walls and the throw's distance with a short and a long cook; whether the barracks guards
      stay put when one is shot with the silenced pistol; the pickups' and icons' looks, and every
      sound by ear. Seen fixed: the status bar back after zooming out, and the power meter
      filling green, yellow, red as a grenade cooks.
      2026-11-11, with Midnight Assault's art and sounds and the new bazooka, driven windowed:
      the shotgun's pump frames and a shell reloaded on R; the bazooka's rocket blowing up on the
      door and its reload; 8 going from the bazooka to the grenades; a grenade thrown and going
      off by the door; the rifle's bolt and the scope picture over the middle of Wolf3D's view;
      the silenced pistol firing; the icons opaque on the bar's blue. **(never tried)**: the
      bazooka's blast hurting you close up (no god mode) and the quake; the rocket's smoke trail
      and its 8 sides seen from the side; a grenade's low blast on the floor against its air
      blast; picking up the bazooka and rockets (objects 867/868) and their sounds; whether MA's
      view weapons, drawn smaller than Wolf3D's own (the shotgun's at rest is just its tip),
      look right at every screen size; every new sound by ear.
- [ ] Mission Demo (`--file mission-demo`): seen working (headless and windowed): the HUD's panel,
      clock and compass; the radios breaking (`game.breakwall`) and counting; the documents
      picked up by walking onto them; "That's everything" once both are done; reinforcements at
      time-up (a scratch mod cut the limit to 6 seconds); the `objectives` command. **(never
      tried)**: playing it through by hand, shooting the radios; the elevator refusing until both
      are done; the tally's "Mission: ..." line; the compass turning as you do; dying and
      restarting (the documents objective added again); saving and loading mid-mission; the
      documents picked up now they're `parent: Inventory` (were CustomInventory when seen).
      2026-11-11, with Midnight Assault's comms console and papers, driven windowed: the console
      on the comms room's wall, shot with the pistol into its wrecked stage ("Radios 1/2"); the
      papers on the office floor. **(never tried)**: picking them up with MA's files sound.
- [ ] Architecture Demo (`--file architecture-demo`): headless shots showed the mosaic diagonal
      corners, the checkerboard, the lattice and skylight (looking up too), the mirrored arrows
      pointing east from both sides, and the 45 degree corridor. **(never tried)**: walking the
      corridor and sliding along its walls, shooting and being shot along it, the automap of
      the diagonals, and a wide screen.
- [ ] Wall Sprites Demo (`--file wallsprites-demo`): headless shots showed the cobwebs, banners,
      fence and gate with guards behind, the bars over the cell and the diagonal fence. **(never
      tried)**: walking through the cobwebs and banners; being stopped by the fence, gate, hedge
      and bars and sliding along them; shooting the guards through the mesh and over the hedge
      (and their shooting back), and the gate stopping both; the banners' backs reading the same
      way round; the panels on the automap.
- [ ] Teleport Demo (`--file teleport-demo`), driven windowed: a pad took me to its partner; the
      ladder climbed up; a warp pad brought me out in the arena facing south, killing the guard
      there; the vending machine refused with no token, refused at full ammo, and sold a box of
      ammo for a token. **(never tried)**: the second pad pair and both pairs back the other way;
      climbing back down; the fizzle as you warp in; walking the level end to end; saving and
      loading with tokens; the sounds by ear.
- [ ] Classes Demo (`--file classes-demo`): seen with `playerclass`: each class's start health,
      the Heavy's face, machine gun and ammo; the Scout passing up the gatling gun; only the Medic
      using a field medkit. **(never tried)**: the class menu after the episode; the speeds and
      eye heights by feel; the Heavy's armor taking half (`hurt` shows it) and the vest; the
      faces' grin, wince and death; damagedealt in a fight.
- [ ] Stealth Demo (`--file stealth-demo`), driven windowed: the coat rack's uniform and papers;
      seen with the pistol out, the cover blown and the alarm (red strobing lights); with the
      papers out, a patrolling guard's "Papers!" and, shown them, his walking on. **(never
      tried)**: the knife's back-stab killing outright and "A silent kill."; the officer refusing
      the papers; the dog ignoring the uniform; the alarm's music; the tally line; the rack
      refusing while you're hunted; the guards' patrol loop round the ring; the suspicion meter
      on the status bar running down while a guard waits for papers.
      2026-11-11, with Midnight Assault's rack and papers, driven windowed: the rack with the
      uniform, bare once it's taken; the papers low in hand, raised and held out on fire, put
      away. **(never tried)**: showing them to a guard with MA's frames and rustle. Seen: the
      bare rack still says "Press Use to put on the uniform" (it was so before).
- [ ] Boss Demo (`--file boss-demo`), driven windowed: the health bar; the gatling gun taking the
      Warden to half, his enraging into the red phase (rockets, its bar full again); killing it
      opening the exit; the end-of-level kill ratio 100% with the Warden counted once (the
      enraged phase takes his place in the total). **(never tried)**: the fight played fair (no
      god mode); the quake on his steps; the music change and back; saving and loading in either
      phase (the bar's full health is kept on the boss); dying and restarting mid-fight.
- [ ] Hunters Demo (`--file hunters-demo`): headless, with everyone set chasing, the hunters closed
      to about half their starting distance in 30 seconds against the plain guards' two thirds,
      and the hook raised no errors. **(never tried)**: watching a hunter come round the maze's
      corners while a guard sticks in a dead end; the dogs; speed with many hunters at once.
- [ ] Hazards Demo (`--file hazards-demo`): headless, lava, acid and the live water hurt at their
      rates; `A_ChangeTexture` turned the water plain; the suit's 30 seconds kept lava from hurting
      and its countdown showed. **(never tried)**: the switch thrown by hand and back; the
      animations playing; the warnings on stepping in; picking the suit up (not set by `lua`);
      saving and loading with the suit on and the current off.
      2026-11-11, the water now Midnight Assault's, driven windowed: the live water's four frames
      and its sparks (scripts/hazards.lua, particles.yaml); the switch thrown by hand turning it
      to the dark water and the sparks stopping. **(never tried)**: the sparks back after
      switching on again; the live water still hurting (by its animation's name, HZSHOCK);
      whether the dark water reads as water in a lit level.
- [ ] Music Demo (`--file music-demo`): headless, `changemus` showed the calm song at the start,
      the fight song with guards chasing, and the calm one again six seconds after they died.
      **(never tried)**, by ear: the songs themselves and their loops' seams, their loudness
      against Wolf3D's, the switch mid-song, the generators' hum starting and stopping at the
      room's edge, and the song after the menu and after loading a game.
- [ ] Ambience Demo (`--file ambience-demo`, 2026-11-19): headless (AmbienceDemoGameTests, OpenAL's
      null device), `ambient` showed the hall's hush, the courtyard's wind half faded in over it,
      the hum, silence with the generators off (Lua `game.ambient("none")` over the zone) and the
      hum back, the guard post's tense loop then the alarm once a guard saw the player, the radio
      room silent, and the hall's hush carried into the elevator room. Seen in screenshots: the
      courtyard, the generator, the radio room. **(never tried)**, by ear: every sound (all
      synthesized) and the loops' seams; the fades between rooms; drips and birds placed left and
      right and fainter far off; the drips' and clanks' pitch and volume varying; the thunder;
      Use on a generator (wind down, silence, wind up) and on the radio (two stations, the click
      cutting the tune off, off); the ambience after the menu and after loading a game (the
      level has no music); `ambient` in the console while fading.
- [ ] Looping sounds on things (actordefs `loopsound` / `loop-sound`, Ambience Demo's generators and
      sewer outflow, 2026-11-19): headless (AmbienceDemoGameTests), `loops` showed both generators
      at full in their room, none once switched off (`loop-sound: none`) and both again on, and
      the water at its radius's edge (level 0.67) and full beside it. **(never tried)**, by ear:
      the drone panning as you turn and walk round a generator; the water growing as you walk up
      the sewer and fading out (no click) at its edge; no seam in AMGEN and AMWATER; two
      generators not in step; the drones pausing with the menu and coming back after it, after
      loading a game and after dying; a loop on a moving thing (none in the demo yet); the Sound
      volume setting changing them.
- [ ] Ambient layers (game-info `ambient-2`, `game.ambient(sound, tics, 2)`, the Ambience Demo's
      courtyard rain, 2026-11-19): headless (AmbienceDemoGameTests), `ambient` showed the wind and
      rain fading in together over the hall's hush, both at full, and the rain gone in the
      generator room. **(never tried)**, by ear: the rain over the wind and no seam in AMRAIN; the
      rain fading out as you step into the hall; both going on through the courtyard's doorway;
      both after the menu and after loading a game; a script holding layer 2; the editor's Map
      Properties "Ambient 2" column saving and loading.
- [ ] Sound muffling (Game Options → Muffle Thru Doors, `s_muffle`, game-info `sound-muffle`, on in
      the Ambience Demo, 2026-11-19): headless (AmbienceDemoGameTests), `loops` from the hall by
      the generator room's shut door showed the drone muffled to 0.35, unmuffled with `s_muffle
      0`, and nothing muffled in the room. Seen windowed: Wolf3D's Game Options scrolling to the
      new row with its marks clear of the text, wrapping both ways, Enter toggling it; Blake
      Stone's Game Switches likewise (11 rows shown). **(never tried)**, by ear: the drone
      dropping as the door shuts and swelling as it opens (no click); an enemy's shots and
      sighting yell behind a shut door; two doors quieter than one; a pushwall-only area; the
      setting off in stock Wolf3D sounding as before; spectating (the watched player's doors);
      Planet Strike's Game Switches (12 rows, no scrolling) not checked.
- [ ] Muffled sounds dulled (EFX low-pass, `soundinfo`, 2026-11-19): headless, `soundinfo` on the
      null driver said EFX 1.0, and `loops` from the hall showed the generator "muffled to 0.35
      and dulled", the filter gone with `s_muffle 0`; `soundinfo` on this PC's own device: OpenAL
      Soft 1.23.1, EFX 1.0, 4 sends a source. **(never tried)**, by ear: the drone behind the shut
      door duller as well as quieter, brightening as it opens; a guard's shot through a door; no
      dulling with Muffle Thru Doors off; a sound started next to you after a muffled one on
      the same voice not left dull.
- [ ] Reverb zones (game-info `reverb`/`reverb-fade`, sound-seq `reverb`, `game.reverb`, Options →
      Sound → Reverb `s_reverb`, the `reverb` command; the Ambience Demo's rooms, 2026-11-19):
      headless (AmbienceDemoGameTests, EAX reverb on the null driver), `reverb` showed the hall's
      hallway, the courtyard's castle-courtyard, the sewer's sewer-pipe, the setting off, a held
      underwater crossfading in and back out, and the sewer's carried into the elevator room.
      Seen windowed: Wolf3D's and Blake Stone's Sound menus with the Reverb row. **(never
      tried)**, by ear: every preset choice in the demo; the pistol in each room; a shot's tail
      ringing on as you step out of the sewer; the crossfade at each doorway; menu clicks dry
      (paused); dry after the level ends (intermission); the ambient loops and music dry; a
      muffled sound's reverb dulled too; `s_reverb 0` saved in config.cfg; the editor's Map
      Properties Reverb field and zone Reverb column (not looked at).
- [ ] Episode Demo (`--file episode-demo`): seen windowed: Episode 7 and its picture on the menu
      (scrolled into view, "1 more" marks above and below), the briefing article before MAP61;
      each map loads. **(never tried)**: a Blake Stone episode menu or a level select long
      enough to scroll, and the mouse on a scrolled menu. **(never tried)**: playing the episode through from the menu, the rain on the docks,
      the gold key and door, the victory run on MAP63, the tally and the ending text (two pages).
- [ ] Big Map Demo (`--file bigmap-demo`): headless, the 128x96 UWMF level loads, the streets run
      to the horizon, a house's floor and roof match the pack's flats. **(never tried)**: walking
      through a house door; the far corner's elevator; the automap of a map this size; speed
      looking down the long streets; saving and loading on it; opening it in the editor.
- [ ] Attract Demo (`--file attract-demo`): seen windowed, the title loop's card and then its demo
      on MAP64; `demotrace` showed the demo kill both guards and take both treasures. **(never
      tried)**: the rest of the loop (Wolf3D's title, the scores, its next demo) and round again;
      a key during the demo opening the menu; the demo in the editor's demo browser.
- [ ] Blake Demo (`--game blake --file blake-demo`, B): headless, the floor loads with its name on
      the status bar, every actor spawns, and the switch's action turns the barrier off. **(never
      tried)**: talking to the bio-techs, buying from the food units, throwing the switch by hand,
      the red card opening Floor 2 on the elevator panel, and the level's colors.
- [ ] Detonator Demo (`--game planetstrike --file detonator-demo`, 2026-11-06): headless
      (DetonatorDemoGameTests), the detonator picked up, dropped on the red spot, and only the
      plain door beside it blown open, still so after a save and load. **(never tried)**: the
      whole thing by hand in the window (pick up, 7 to drop, run, the blast and the doorway's
      explosion), the briefing before it on a new game, and the teleporter after the cube breaks.
- [ ] Arena Demo (`--file arena-demo`): headless with `addplayer`, `match` found both flags at
      their bases, the four control points and the two hill spots. **(never tried)**: picking
      Twin Keeps in the lobby; a real game over the LAN in each mode (Horde's enemies at the
      corridors' ends); the team starts and the keeps' colors.
- [ ] Skies Demo (`--file skies-demo`, multiple skies, 2026-11-04): headless screenshots showed
      the meadow's day sky and the night garden's night sky through their ceilings with the hall's
      roof between, the lattice over the night sky, the level's dusk sky and the cloud floor sky
      at the bridge, and `game.trigger(1, 'A_ChangeTexture', 'SDDAY', 'SDNIGHT')` turning the
      meadow to night (`where` shows each tile's sky). The editor's 3D view (2026-11-05)
      showed the meadow's day sky, the garden's night sky and the cloud floor sky at the bridge
      in screenshots. **(never tried)**: throwing the meadow's
      switch by hand (the zone dimming with it), walking the bridge (the CloudsEdge markers
      keeping you on it), looking up/down with y-shearing at the tile skies, an animated tile
      sky, saving and loading after the switch (the sky should stay night), widescreen, and
      in the editor: the lattice over the night sky up close, a mirrored floor sky, and a
      level's game-info floor-sky (not editable in Level properties; it's only kept).
- [ ] Particles Demo (`--file particles-demo`, particle effects, 2026-11-05): headless
      screenshots showed the braziers' flames, light, embers and smoke, the steam out of the grates,
      the fountain's jet, the magic orb's trail round the pillar, a rocket down the gallery with its
      white smoke trail and light, blood and gibs from `killall` on a summoned guard, and the HUD's
      particle count; `game.trigger(1, 'A_StopEmitter', 'SteamJet')` stopped the vents (as the
      valve does) and a save and load kept them stopped. **(never tried)**: throwing the valve by
      hand and back, shooting the guards (blood each hit, sprayed away from you), picking up the
      treasure (sparkles), the barrels' smoke coming and going, the rockets' sparks on the east wall
      up close, Options → Video → Particles Low/Off with the count, uncapped frame rates, and the
      editor's map of the level (the particle badges on the braziers, vents, fountain and barrels).
- [ ] Fonts Demo (`--file fonts-demo`, every font setting, 2026-11-06): driven windowed, Options →
      Font Gallery (the item and the taller Options window), its index (FdGold title, shaded
      items) and all six pages through to the article's two pages, then Escape back page by page;
      headless shots of the fonts down the left of the view, the LED clock, the FontsDemo
      greeting and a `msg` pickup line in the outlined HudMessage, and `fonts` hiding the samples.
      **(never tried)**: the gallery from the in-game menu (Esc while playing), Spear
      (`--game spear`, its blue BKGDCOLOR under the glows), widescreen and UI Scale, a real pickup
      message, the clock running past a minute, the greeting after loading a save and after
      dying, and the fonts in the editor (Ctrl+F in fonts.yaml, F11 Definitions).
- [ ] Animated Title (`--file animated-title`, animated title screens, 2026-11-06): timed
      windowed screenshots showed the spotlight intro from its first frame after the fade-in,
      held on its last frame, then the title's searchlights sweeping, banners, torches and the
      blinking "press a key". **(never tried)**: a key during the intro (skips to the title) and
      during the title (the menu); the loop coming round to the title again (it should start
      from frame 1 again); the title at widescreen, with UI Scale and at an uncapped frame rate;
      `until-animation-ends` with music off; the animations in the editor's art browser.
- [ ] Transitions Demo (`--file transitions-demo`, every fade style, 2026-11-06): driven windowed
      with `fadetics 140`, burst screenshots of a crossfade and an iris cut (Hall of Cuts), a burn
      out through black (Hall of Fades), the death melt into red, and opening the control panel
      (burn out, crossfade in); every new style rendered off-screen at five points, picture to
      picture and out to black. **(never tried)** in-game: the other 13 panels in each hall
      (palette's plain cut, wipes, blinds, doors, CRT, clock, spiral, dither, fizzle, melt,
      mosaic), the level-start iris after Get Psyched and after a death, the guard room, the
      elevator's intermission and the burn between screens, the styles at a high resolution
      and with UI Scale (chunky dither/spiral/burn), widescreen, uncapped frame rates during a
      `game.fade`, the `fade <style>` console command with the new names, and a game.fade in a
      network game (it blocks every machine together).
- [ ] Swarm Demo (`--file swarm-demo`, 1,000 / 5,000 / 20,000 enemies, 2026-11-11): headless
      with `perf`, all three floors load (1,024 / 5,040 / 20,072 actors), the chain gun and 999
      bullets on a three-digit counter, and the army waking and charging when `tp` puts you
      outside the fort; windowed with fire held (posted key messages) Floor 3's whole army woke
      and it ran at ~16 ms a frame (it was ~4 s a frame before the fixes: wall-sprite and item
      lists, no per-think garbage, the nearest 1,024 sprites drawn). **(never tried)**: playing
      it by hand (opening the door, moving and shooting through the crowd, the elevator at the
      far side), killing a large part of an army (dropped clips, the score past six digits on
      Floor 3), saving and loading with thousands of actors, a high resolution (the sprite
      cost grows with it), and the levels in the editor (2D, 3D view and the actor list).
- [ ] **(never tried)** Mods written for 0.9.5 or earlier, before the YAML renames, still load (2026-12-14, checked
      only by tests and by reading pfwolf.pk3's old files through the new loader):
      - a mod whose gamepack-info.yaml names `base-pack: blake-aog` or `blake-ps`, and
        `--game blake-aog` / `--game blake-ps` on the command line (read as `blake` /
        `planetstrike`); a saved game and high scores from before still load and show;
      - a mod's own game with gamepack-info's old `file-loaders:` block (Wolf3DVgaFileLoader and
        the rest, JamMovieFileLoader's movies) starts and shows its movies;
      - a mod's game-info.yaml with the old flat keys (`death-fade-style`, `menu-music`,
        `demo-skill`, `menu-easter-eggs: !remove`...) does what it did: the transitions-demo
        mod's fades as they were in 0.9.5's copy of it, Spear demo's I+D egg still gone.
- [ ] **(never tried)** Two Weapons Demo (`--file two-weapons-demo`) played through by hand: the hint
      at each weapon in the armory, holding Use not swapping back, picking what to carry room by
      room, whether the ammo laid out is enough, the exit, and the sounds.

## 1.15 Multiplayer

Loopback first (`--host` / `--join 127.0.0.1`, several windows), then LAN, then internet.

- [ ] Lobby: name, class, color, team rows; ready; chat; "N more" when scrolled; rules row;
      host's LAN/net address note.
- [ ] **(never tried)** Two real PCs on the LAN: find the game, join by address.
- [ ] **(never tried)** Internet: Check Internet Port, UPnP Open Port success, a friend joining.
- [ ] **(never tried)** Laptop docked with Ethernet + Wi-Fi both up: the right local address.
- [ ] Streamer Mode: IPs hidden, masked join field, Copy Address works.
- [ ] Co-op: shared kills/secrets, doors, any player's exit ends the level, intermission at
      different times, death + respawn.
- [ ] **(never tried)** Secret exit and victory in a netgame; Spear netgame.
- [ ] Mid-game join; leave with Esc+Y; host leaving shows a message to clients.
- [ ] `net_status` checksums match throughout.
- [ ] **(never tried)** 3–4 players over a real network; **5–8 players** at all.
- [ ] Deathmatch on DM01–DM04 (`multiplayer-pk3` on): frags, frag/time limit, scoreboard, item
      respawn, rocket/flamethrower frags **(never tried over the network)**.
- [ ] **(never tried)** Ammo counter follows the weapon in hand: with the gatling gun, rocket
      launcher and flamethrower held, switching by slot key and next/previous shows bullets,
      rockets and gas right away (before the first shot); also on getting off a mounted gun.
- [ ] Game modes: TDM, CTF (drop/return), Heist, Domination, KOTH, Horde (HE01 too).
- [ ] **(never tried)** Mid-game join into an objective mode; TDM/Domination/KOTH over a network.
- [ ] Objective markers (Game Options → Objective Markers, `hud_markers`; seen headless 2026-11-14
      on DM02): KOTH hill and Domination points in view through walls and pinned to the view's
      edges when off to the side or behind. **(never tried)** the Game Options menu's new row;
      the hill marker flashing after a move and counting down its last 10 s; CTF in real play
      ("Kill" on an enemy carrying your flag, "Escort" on a teammate, "Capture"/"Base" while
      carrying, "Return"/"Flag" on a dropped flag); while dead watching another player; a wide
      screen and other UI scales.
- [ ] Objective markers on the automap (seen headless 2026-11-14 on DM02, color and graphic
      styles, overlay): zones outlined in the holder's color, diamonds and labels on unseen parts
      too, ones off the map's view pulled in to its edge. **(never tried)** a rotated or panned
      map, zooming in and out, a carried flag moving with its carrier.
- [ ] Objective markers polish (seen headless 2026-11-14): hollow when the spot's behind a wall,
      Horde's last enemies marked (game-info `horde: mark-last`), down arrows for enemies in the
      Rooftops Demo's street, a mod's game-info `objective-markers:` colors and show-distance.
      **(never tried)** an up arrow (a marker on a roof seen from the street), a mod font,
      default mark-last 3 in a real Horde game.
- [ ] Objective markers in single player (seen headless 2026-11-14 in the Mission Demo): radios and
      officers (game-info `marker: true`), the documents and then the exit (`game.marker`), each
      going as it's done. **(never tried)** playing it through by hand, saving and loading
      (the script marks them again in game.onlevel), co-op, a level with patch switches.
- [ ] Prop Hunt on PH01: disguise with Use, hide timer, hunt, decoy penalty, snap when still,
      taunts, lamp light, chase cam, lobby hide/hunt times.
- [ ] Prop Hunt on PH02 (The Prison): **(never tried)** a full round with real players, its light by
      eye (cells dark, failing lamps flickering), deathmatch on it.
- [ ] Play as enemies: lobby class pick, dog bite **(never tried: damage)**, enemy class faces on
      the status bar; **(never tried)** class menu in single player with the mod.
- [ ] Player colors in a real netgame and after a mid-game join.
- [ ] Messages on, two windows: only the player who picks up an item, bumps a locked door, dies
      (obituary) or makes a kill chain sees its message; objective progress, "joined the game",
      CTF/Domination announcements and network notices show in both. Tried 2026-11-11 on
      loopback with a Lua `game.onuse` message (only the presser saw it, both ways) and "left the
      game"; **(never tried)** the stock pickup/door/obituary/objective messages themselves.
- [ ] Kill feed (versus modes, top right, shown with messages off): seen 2026-11-11 on DM01 for a
      rocket suicide ("Client blew themselves up" on the host). **(never tried)** one player
      killing another ("Host killed Client"), an enemy's kill, team modes; on the dead player's
      own screen the scoreboard covers most of it.
- [ ] Announcer (game-info `announcer:`; Wolf3D ships empty slots): with a mod filling in
      messages, a 5-minute DM on loopback 2026-11-11 ended with "you won" on the host (0 frags)
      and "you lost" on the client (-1). **(never tried)** a streak cue (needs one player killing
      another), `to: others`/`all`, a draw, team modes, Horde, any sound heard, `game.onstreak`.

## 1.16 Demos

- [ ] All W and S demos play in sync in the attract loop.
- [ ] Record a demo (hold Tab leaving the title), play it back with `playdemo`.
- [ ] A mod's `demos/` demo plays by name; title loop cycles DEMO0–9.
- [ ] Demos stay in the classic loop with uncapped frames on.
- [ ] **(never tried)** B attract loop: demo 4 (MAP09) plays to its end like DOS v3.0's (score
  9650, Blake alive); demos 0, 1, 2 play through too.
- [ ] **(never tried)** B: shoot a floating bomb at normal speed: it blows up about a tenth of a
  second later (DOS's smart animation), its death frames play out, and a save made while it's
  dying loads with it still dying. A volatile transport the same, sometimes spilling ooze.
- [ ] **(never tried)** B: charge packs dropped by enemies give 1 to 8 units (the pickup message
  says how many).

## 1.17 Console sweep

- [ ] Console opens/closes, scrollback holds the signon warnings, history works.
- [ ] Spot-check each: `where`, `tp`, `summon`, `actors`, `count`, `doors`, `tag`, `height`,
      `wallheight`, `sky`, `fog`, `light`, `zone`, `zonelight`, `zoneeffect`, `lights`,
      `weather`, `scroll`, `eyeheight`, `pitch`, `spectate`, `setfaction`, `translations`,
      `playercolor`, `saves`/`save`/`load`, `exportmap`, `mods`, `perf`, `msg`, `scoreboard`.
- [ ] Single-player-only commands refuse in a netgame; cheats refuse without cheats on.

## 1.18 Performance

- [ ] `perf` during play at 960×600 and at the largest resolution: frame time and garbage per
      frame stay low; no GC hitches.
- [ ] Heavy scenes: many lights + fog + weather + tall walls together.

---

# Part 2: The editor

## 2.1 Start-up and loading

- [ ] Splash shows the Little A Games logo under the editor's and the load status, closes when loaded; `--nosplash` skips it.
- [ ] Command line `PFWolf.Editor.exe <game folder> [mods...]` opens that folder and those mods.
- [ ] Each game loads: W, A, S, SD, SW, B, PS, SA; *By the data files or mods* picks right.
- [ ] Mods list: Add pk3…, Add folder…, Remove, right-click menu; pfwolf.pk3 can't be added.
- [ ] Changing mods shows the reload banner; *Load the game again* applies it.
- [ ] A newer version (2026-12-22, `updates.json` as in 1.2) shows the blue banner.
- [ ] **(never tried)** Its What's new, Download, Skip this version (stays hidden next time) and ✕
      (back next time); Help → Check for updates now, online and offline; Check as the editor starts off.
- [ ] A mod with `pfwolf: ">=99"` is listed once in Problems loading.
- [ ] Problems loading panel lists a broken picture / bad YAML from a scratch mod.

## 2.2 Map view

- [ ] Level list; open each level; Blake hub names "M1 F2" and dimmed unused slots.
- [ ] Plane toggles (walls, patches, things, flats, heights, tags, zones) draw their layer.
- [ ] Hover info in the status bar for walls, things, codes, links.
- [ ] Zoom; pan with middle/right/Alt drag.
- [ ] **(never tried)** Shift+wheel and Alt+wheel pan; letting go of Alt doesn't focus the menu.
- [ ] Things show facing notches, skill badges, ambush "A"; wall sprites; switch → tag lines.

## 2.3 Tools

- [ ] Select (S): Shift adds, Ctrl subtracts, drag to move, arrow-key nudge.
- [ ] Magic wand (W), joined only on/off.
- [ ] Paint (P) brush sizes 1–9, square/round; Erase (E); Scatter (A) density and random set.
- [ ] Line (L), Rectangle (R), Ellipse (O) with Shift and outline; Room (M); Fill (F).
- [ ] Stamp (T) click and drag; Pick (I).
- [ ] Free thing (G): place, drag, turn, Delete; Shift snaps to tile middle.
- [ ] Copy/cut/paste (paste follows the pointer, Esc drops), Ctrl+D duplicate, Delete,
      Ctrl+A / Escape, Invert selection, Ctrl+H Replace.
- [ ] Rotate `]` / `[`, flip Shift+H / Shift+V: enemies, doors and starts turn with it; status
      line counts what couldn't turn.
- [ ] Undo/redo every tool, many steps deep.
- [ ] **(never tried)** The new tools used while the 3D view is open.

## 2.4 Palette and properties

- [ ] Palette groups per plane; thing variants (facing, skill, patrol).
- [ ] Right-click a palette entry → edit its map definition / actor class opens Definitions.
- [ ] Level properties (F4): name, music, par, colors, sky, wall height, fog, zones, weather
      picker, scrollers grid; saved to the mod's `game-info.yaml` as only the changed keys.
- [ ] **(never tried)** Blake Floor number and Cluster fields.

- [ ] Floor codes layer (Show → Floor codes, or picking a floor code): colors, numbers zoomed in,
      A/X/T/E codes, the pink line between areas that meet, the outline of the hovered code, the
      palette's swatches the same colors (Wolf3D MAP01, Blake floor 0's hatched hidden areas and
      Planet Strike floor 1's enemy codes seen, 2026-12-29). **(never tried)** the layer with Flats or
      Heights showing too, a 256x256 level staying smooth.

## 2.5 Checks, saving, new levels

- [ ] F7 checks: problems listed, click goes to the tile; stock levels give no errors.
- [ ] Ctrl+S into the level's mod; Ctrl+Shift+S into another; into a folder and a `.pk3`
      (`.bak` kept, no `.tmp` left).
- [ ] Unsaved-changes prompt on reload and on close (levels, palettes, definitions).
- [ ] Known gap: closing the main window with a dirty pixel editor open; check whether it asks.
- [ ] Ctrl+N new level; resize a level (things move with it); UWMF as default save format.
- [ ] Ctrl+I import WDC `.map` / `.wad` planes onto a level or as a new one;
      **(never tried)** a `.map` written by WDC itself.
- [ ] **(never tried)** Ctrl+I import a UWMF `.wad` / `.uwmf` made for ECWolf, onto a level and as a
      new one: its own walls show in the palette, Ctrl+Z takes them out again, save and play it.

## 2.6 3D view (F3)

- [ ] Split view; camera keys; V puts the camera marker.
- [ ] Walls, doors, flats, tall walls, sky, wall sprites, patches, extra things.
- [ ] **(never tried)** Arches, fog, tag highlight under the pointer, patch quads, scroll
      animation by eye, see-through doors (`grate-doors-demo`) clear between the bars.
- [ ] **(never tried)** `hires-demo` in the 3D view: the 128x128 brick one story (not stretched
      over two), the 128x256 windows over both stories, the 128/256 flats one a tile, next to the
      game at the same spot. Its sprites (vase 256, chalice and banner 128) the size of their 64
      twins (EditorHiResSpriteTests checks the mesh, not the picture).
- [ ] Shading and markers toggles.
- [ ] Shading as the game's palette rows (2026-11-11): Blake AOG MAP01 from the start looks like
      the game's first view (far wall darkened alike); Wolf3D + moody-lights dim alike (but the
      game's halo lights aren't in the editor: a lamp-lit door is brighter in the game).
- [ ] **(never tried)** A tinted zone (switch-demo's alarm) and a fogged level (weather-demo)
      in the 3D view next to the game at the same spot; a bright thing (Wolf3D FloorLamp) staying
      lit far away under fog; a Blake lamp (partial-bright) darkening less than a crate; a flat's
      see-through pixels in the floor color; a level with no color (the game's palette 0x19/0x1d).
- [ ] Halo lights in the 3D view (2026-11-11): Wolf3D + moody-lights MAP01 from the start, the
      lamp-lit door teal as in the game.
- [ ] **(never tried)** A coloured pool of light on a floor next to the game at the same spot;
      light stopped by a wall and a shut door; switch-demo's light room lamp (amber); a set
      light (`light.mode: set`) darkening a full-light room; a thing standing in a pool lit by it.
- [ ] Effects in the 3D view (2026-11-11): switch-demo's light room, the amber lamp's light on
      the wall and ceiling flickering (camera still).
- [ ] **(never tried)** A pulsing or strobing light zone (a mod's game-info zone effect); a
      pulsing coloured light; the 3D view staying smooth on a big level full of flickering lights;
      "3D: shading" off stopping the effects.
- [ ] Blake AOG floor 1: octagon floor + panel ceiling from its codes.
- [ ] Pick and edit from the 3D view; **(never tried)** clicking an extra thing.
- [ ] Enemies turned the way they face (2026-11-13): E1M1's corridor guards at (21–23, 46–48)
      show their front from the west and their backs from the east (screenshots). **(never
      tried)** walking round one to see all 8 views; a Spear or Blake enemy; a mod enemy whose
      views differ in size; a UWMF extra thing at an odd angle; the view matching the game's
      from the same spot (the editor works it out from the camera's position, the game from the
      enemy's screen column, so near the screen's edges they can differ by a view).
- [ ] **(never tried)** Level properties' Story saved to the mod's game-info (`story:`); the flat
      brush listing floor-sky and sky indices with no texture.
- [ ] Rooftops Demo (`--file rooftops-demo`): the roofs, the street below from the bridge, the
      building's upper story, the automap's drop and overhead marks (headless screenshots,
      2026-11-08). **(never tried)** walking the whole level, off the bridge's south side (on air),
      through the window, the door, pushing the crate (story mode), the exit.
- [ ] Pits Demo (`--file pits-demo`), rebuilt for stories 2026-11-19: the hall, the bridge, both
      pits from the bridge, the grate walkway and its metal sides, the pillars (headless
      screenshots). **(never tried)** walking it: the PitEdge markers keeping you (and a summoned
      guard) off the pits, the grate, the door, the exit; the cloud pit's floor sky (looking down
      shows only its bottom color).
- [ ] **(never tried)** The editor's 3D view showing a thing on a roof (a wall tile under the
      player's story): the Rooftops Demo's vase on its sign (fixed 2026-11-12, EditorThingStoriesTests).
- [ ] **(never tried)** Converted arches: tall-walls-demo's colonnade and gate, weather-demo's
      colonnade, DM02's alcoves and Midnight Assault's CAMP02 look as they did; the editor's Level →
      Convert old arches on a level with some, and its warning in Check level.
- [ ] Things on stories (docs/dev/story-things-plan.md): `where` and `thingstory` in E1M1 on
      story 3 (headless, 2026-11-08). **(never tried)** an item on the street under a roof not
      picked up, a save and load keeping an actor's story, a UWMF level with a thing's `story`.
      Drawn at their story (headless, 2026-11-08): a corpse at the bottom of a drop, lamps on the
      Rooftops Demo's street hidden behind the bridge. **(never tried)** a wall sprite off the
      player's story, a thing over the player's head (`thingstory 5`), the automap's outlines,
      a see-through door in front of a thing below.
- [ ] Enemies on their own story (story-things-plan phase 3): E1M1's patrollers on story 1 under
      the player on story 2 (`wallheight 1`) walking as on the player's story, stopped by a door
      (headless `actors`, 2026-11-08). **(never tried)** a guard on the
      Rooftops Demo's street (`thingstory 1`) walking under the roofs and the bridge and not through
      a door, the player walking over it on the roofs, a barrel on the street not blocking the
      player above, `story` changed with guards on two stories, a save and load with a guard on the
      street (it's marked there again), a guard killed on the street dropping its clip there.
- [ ] Fighting across stories (story-things-plan phase 4): a guard on the street shooting the
      player a story up, one behind a wall not seeing them (headless, 2026-11-08). **(never tried)**
      the player shooting down at a street guard on the Rooftops Demo (auto-aim, its blood puff on
      the street), the knife and a dog's bite not reaching across stories, an officer's rocket
      (Spear, A_SpawnProjectile "aim") climbing to a roof and stopping against a roof's edge, a
      rocket's blast reaching the roof from the street, the arsenal-demo's grenade still arcing as
      before.
- [ ] Thing stories in the editor and the Rooftops Demo (story-things-plan phase 5): the demo's
      guards on story 1 in the street, the patroller seeing the player and chasing, the vase on the
      sign (headless, 2026-11-08). **(never tried)** the editor: painting "Thing stories (plane 6)",
      View → Thing stories' labels, the green "s1" badges on the demo's guards, the tile info's
      story line, the 3D view's guards in the street and vase on the sign, Check level's warnings (a
      medkit in the street, a thing set inside a wall's block, a story of 12), a thing on a roof no
      longer said not to be placed; in the game, playing the demo through with the guards shooting
      from the street (and not through the bridge's deck from under it).
- [ ] Stories in the editor: the 3D view of MAP01 on story 2 (a mod's game-info), the door and
      things a story up on the door's frame (UI Automation screenshot, 2026-11-08). **(never
      tried)** typing 3-5, 1-2,4-8, 9 and 5-3 in the heights plane's Stories box (the value and the
      error), the heights layer's labels, the tile info line, Level properties' Pushwall stories
      saved as `pushwall-stories`, blocks with a gap and a raised floor in the 3D view (tops in the
      floor flat at or under the player's floor), the camera at the player's story, the checks
      for a start in a block and walls under the player's story.

## 2.7 Playing from the editor

- [ ] F5 saves a dirty level and launches the game on it; skill picker remembered.
- [ ] Shift+F5 starts on the hovered tile.
- [ ] Play into B floor 1 and PS floor 2.
- [ ] **(never tried)** Play a Blake hub floor after another floor of the same mission was played
      in the same run (hub state leak).

## 2.8 Blake level codes

- [ ] Level codes panel lists codes; picking one goes there; Edit… (Ctrl+E), Delete,
      Colors…/Flats….
- [ ] Badges (C, F, H, L, V, #, +) and link lines; door links drawn.
- [ ] **(never tried)** Paint a code from the palette by hand with a real click; "Pick on the
      map…" for a link's target with a real click.
- [ ] Copy/move a selection keeps code + value pairs together; Delete clears the value too.
- [ ] Save an edited Blake level with the editor's own Save and play it.

## 2.9 Textures and sprites (F6)

- [ ] Grid, search, origins, "used by", Use in palette, animation playback, cropped pictures tab.
- [ ] **(never tried)** Export PNG; Copy name (clipboard); flats from a real mod; Spear art.
- [ ] **(never tried)** Add / replace / rename / delete / offset art into a mod through the
      dialogs.
- [ ] **(never tried)** Edit outside with a real paint program, Bring in at once.
- [ ] Colors the game palette hasn't: a Spear sprite (Trans or the Ubermutant) added to a Wolf3D
      mod warns in the Add dialog and names SPEARPAL's 166 and 167; Replace… asks first.
      **(never tried)** Several files at once; the status line after Bring it in; a BMP wall.
- [ ] Pixel editor: draw, undo, close prompt, save into a mod.
- [ ] **(never tried)** `hires-demo`'s textures: the details under each (HRWIN128 "2 stories
      tall, 128 texels a story (2× sharper)", HRBRK128 no stories line), the note under the Add
      dialog's kind; the pixel editor on a 256x256.
- [ ] **(never tried)** `hires-demo`'s sprites: HRVBA0's details "Scale 4 (spritedefs HRVB):
      drawn 64 × 64, 4× sharper", its offset 128, 256; a bad scale in a mod's spritedefs shown
      under the sprite; the actor browser's preview of HiResVase256 the size of HiResVase64's,
      "(scale 4)" on its picture line; the demo overlay with a scaled sprite.
- [x] A sprite file for two views in the game: round a guard standing still, sides 2, 3 and 4 and
      their mirrors 8, 7 and 6 match and don't jump sideways (2026-12-15, in the window: marked
      `GARDA2A8`, `GARDA3A7` with an off-center offset and `GARDA4A6`, `summon Guard` and `tp` to
      each side; not watched walking).
- [ ] **(never tried)** A sprite file for two views in the browser: Add a picture as `GARDA2A8` to
      a Wolf3D mod. Sides 2 and 8 name each other in the details; Edit pixels on side 8 saves
      `GARDA8.png` and leaves side 2 alone; deleting it brings the mirror back; Delete on side 2
      says both go; Rename starts from the file's name.

## 2.10 Sounds and music (F8)

- [ ] **(never tried by ear)** Play digitized, AdLib and PC sounds and every song; loudness.
- [ ] Go to sound → its sound-seq entry; variants list.
- [ ] **(never tried)** Export WAV; Copy name; music files from a mod; Spear's sounds.
- [ ] **(never tried)** Export file… on a song (.imf), an AdLib sound (.adl) and a PC sound (.pcs); the files play in another IMF player / load back with Add.
- [ ] **(never tried)** Add song to mod… with an .imf and with an .ogg named like a game song (e.g. CORNER): the list shows it as the mod's, it plays in its place in the game, and adding the other one takes the first out of the mod.
- [ ] **(never tried)** Add sound to mod… with a .wav, an .adl and a .pcs of one name: all three stay (one each kind); a bad file says why and writes nothing; a pk3 mod.
- [ ] **(never tried by ear)** Import MIDI… with a few real MIDI files (a busy one, one with drums): Play sounds like the tune, notes in the right octave, drums recognisable; Save to mod… named like a game song plays in the game.
- [ ] **(never tried)** Import MIDI… → Load GENMIDI bank… with a real .op2 (Doom's GENMIDI lump or DMXOPL): instruments sound right and in the right octave.
- [ ] **(never tried by ear)** Song editor (Edit song… on a Wolf3D song): Play from the cursor, Loop these, mute/solo while playing, the playhead follows; a drawn or dragged note sounds as it's placed; Try it on the Instrument tab.
- [ ] **(never tried by ear)** AdLib sound editor (Edit AdLib sound… on ALHITWAL, a sound-seq entry's AdLib variant, New AdLib sound…): Play sounds like the game's; a drawn sweep, Up/Down, Longer/Shorter, Block ± same pitch sound as they should; right-drag erases, Shift-drag picks; Save to mod plays in the game (sound-seq or by name); Export .adl / WAV.
- [ ] **(never tried)** F8's menus by mouse: New ▾ and Add to mod ▾ (top right), Edit… (opens the right editor for a song, AdLib or PC sound, and for a sound-seq entry's picked variant; Ctrl+E), Export ▾; the list's right-click menu with its Export / New / Add to mod submenus.
- [ ] **(never tried by ear)** PC speaker sound editor (Edit PC speaker sound… on PCHITWAL, a sound-seq entry's PC variant; New PC speaker sound… with an AdLib sound shown is named as its PC version): Play sounds like the game's; Make it from the AdLib version (octaves higher 0/1/2) sounds right; drawing, right-drag erasing, Shift-drag picking by mouse; Save to mod plays in the game with Sound Effects on PC speaker; Export .pcs / WAV; closing with changes asks first.
- [ ] **(never tried)** Song editor by mouse: drag notes (time and pitch), drag a right edge, Ctrl-click, Shift-box, Ctrl+wheel zoom, arrows/Delete/Ctrl+Z/Ctrl+S; a Blake song's pitch-change lines; New song… drawn from scratch; Save to mod plays in the game; Export .imf / WAV; closing with changes asks first.

## 2.11 Palettes (F9)

- [ ] List, grid, gradient, edit R/G/B, undo, "only the colors picked", Show filter.
- [ ] **(never tried)** Save / Save to dialogs; Import / Export; Copy/Paste by keyboard;
      Spear and Blake palettes.

## 2.12 Texts (F2)

- [ ] Article pages, HELPART warnings jump, live edit, Revert, click a word.
- [ ] **(never tried)** Save (Ctrl+S), Save to…, New… (Ctrl+N) through the dialogs; Spear and
      Blake texts; palette recolor of the open page.

## 2.13 Definitions (F11)

- [ ] Pages for game-info, game packs, actors, mapdefs, factions, animations, Blake extras.
- [ ] Field edit → saves a one-key overlay into the mod; raw YAML tab; Edit YAML jumps to the line.
- [ ] New / Delete / Take out (`!remove`) and restore.
- [ ] pfwolf.pk3 and the pfwolf-pk3 folder refuse every save.
- [ ] "This level's own" read-only tab for UWMF levels.
- [ ] Ctrl+F in the YAML files text, the level's own tab and the Texts (F2) text opens the find panel
      (matches highlighted, Enter / F3 / Shift+F3, Esc closes it); Ctrl+F elsewhere goes to the list's
      filter. YAML files "Search inside" lists files with the text in them and opens each at the first.
- [ ] **(never tried)** Ctrl+H replace / replace all in a mod's YAML file and in a text, then Save;
      Undo after a find-and-replace.
- [ ] Sprite scales tab with `hires-demo`: HRVB, HRCB, HRBB with their sprites, "×4, 1 frame",
      from hires-demo's file, the frames each scales (UI Automation screenshot, 2026-12-13).
      **(never tried)** by hand: New… (GARD, a frame like GARDA1, a name no sprite has, one with a
      scale already), changing a scale and saving (the game loaded again draws it so), a bad
      scale (0, `big`) refused, Delete of a mod's scale, Take out, a `!remove` of another mod's.
- [ ] Sidebar (docs/dev/definitions-sidebar-plan.md): grouped pages in place of tabs; clicking a
      heading keeps the page shown; Elevator and Presenter listed for Blake only; an edit shows
      "● 1" by its page and goes once saved or reverted (Game info, PostMessage screenshot
      2026-12-13). **(never tried)**: "⚠ n" by a page when a mod's file of it doesn't read (and on
      YAML files), arrow keys skipping the headings, the map's Edit definition / right-click Create in
      mapdefs / Edit YAML landing on their page, Ctrl+S and Ctrl+F on every page.
- [ ] Dimmed rows for files with no page: Wolf3D lists Language strings … Colors with no Movies
      (PostMessage screenshot 2026-12-13; Status bar was one until it got its page). **(never
      tried)**: Blake lists Movies; a mod with its own intermission.yaml (or language/en-us.yaml)
      opens that one; a broken one shows "⚠ 1" by
      its row; Spear demo opens Spear's or Wolf3D's file (its base packs).
- [ ] Go to (Ctrl+P): `guard` lists Guard first, Enter shows it on Actors with the list at it;
      `walls 12` finds the mapdefs wall (PostMessage screenshots 2026-12-13). **(never tried)**:
      Ctrl+P itself (PostMessage can't hold Ctrl), arrows/PgDn and Esc in the box, a click on a
      result, a dimmed kind found and shown, results after saving a new entry, Blake's elevator
      sections.
- [ ] Status bar page: Wolf3D's 11 parts with "at x,y" and the face's picture; background shows
      its 5 fields, the face its faces/dead/grin/ouch and box; New… lists every part, `icon-` asks
      for a name and starts icon-1 at 0,0 with its 6 fields (PostMessage screenshots 2026-12-13;
      saving covered by DefinitionSetGameTests). **(never tried)** by hand: saving a change into
      a mod and the game drawing it (a health color, an icon-heart); New… on a part the bar has
      already (picks it); Blake's and Planet Strike's parts (heart monitor, info area, radar);
      an example mod's own statusbar.yaml (arsenal-demo, key-demo) shown over Wolf3D's; a
      misspelt part showing "⚠ not a part the game draws"; Delete and Take out of a part.
- [ ] Full-screen bar page: Wolf3D's shows 0 parts and what the page is for (PostMessage
      screenshot 2026-12-14); New… copying the status bar's health and a background with only
      pic/height/pin-edges is covered by DefinitionsSidebarGameTests. **(never tried)** by hand:
      New… from the window (the parts list has no border), saving a health into a mod and the
      game drawing it over the view at view size 21 (and the bar gone again with the file taken
      out); a background picture with a height lining the parts up; a mod's `border` part shown
      with "⚠ not drawn in full screen".
- [ ] Sounds page: Wolf3D's 402 sounds with "DSDROPN · ALDROPN · PCDROPN" details, "every game",
      doors/open "Played by Door 90 opening…", ▶ Play saying "played DSDROPN (Digitized)"
      (PostMessage screenshots 2026-12-14). **(never tried)** by hand: Play heard by ear (as
      edited: a pitch change, a random list, an alias, AdLib/PC with digitized sound off); the
      … pickers on digitized/adlib/pc/alias; saving a pitch into a mod and hearing it in the game;
      New… and a mod's new sound played by a class; Blake Stone's doors/open under "blake" saved into
      the mod's gamepacks/blake/sound-seq.yaml (covered by DefinitionSetGameTests) and heard in the
      game; an example mod's (ambience-demo) sounds/sound-seq.yaml shown over the shared one.
- [ ] Movies page: Blake Stone's 4 movies with first frames and "142 frames, 6.1 s, 3 sounds",
      ShuttleMovie "Played after Mission 1, Mission 2 and Mission 4 are won", its sounds 42/58/81,
      ▶ Play opening the art browser on it playing, and the Menus row opening the menu window
      (PostMessage screenshots 2026-12-14). **(never tried)** by hand: Planet Strike's EndMovie
      under "planetstrike" in EndPAL; New… for a movie the game has no file of (the warning);
      saving a frame-tics change into a mod (covered by DefinitionSetGameTests) and seeing the
      movie slower in the game (after mission 1, or the title intro); a changed sound number heard
      in the movie; game-info's end-movie … picker offering the movies.
- [ ] HUD messages page: Wolf3D's styles with "← Center, White, 5 s" details; Obituary's
      description names obituary-style, *From its parents* lists Center's anchor and Default's
      font (DefinitionsSidebarGameTests). **(never tried)** by hand: the page itself; New… (built on
      the picked style); a changed duration or color saved into a mod and seen in the game
      (`msg Center hello`); Blake's `Status` anchor; parent's … listing the styles; fonts-demo's
      FontsDemo style shown over the game's; game-info pickup-style's … offering the styles.
- [ ] Intermission page: Wolf3D's sections set, Midnight Assault's stars and unlock-pics not
      (DefinitionsSidebarGameTests). **(never tried)** by hand: the page itself; Spear's
      sections showing Wolf3D's fields under its own; a changed BJ place, label or tally sound
      saved into a mod and seen at the next level's end; sounds' … offering sounds; stars' gold
      and silver … offering pictures; standalone-demo's own intermission.yaml shown over the
      game's; the font window's "used by" for IntermissionFont opening this page (and the Status
      bar and HUD messages pages for theirs).
- [ ] Colors page: Wolf3D's colors with "#890000  (palette n)" and a swatch, BORDCOLOR's
      description, a color field offering the names (DefinitionsSidebarGameTests). **(never
      tried)** by hand: the swatches themselves; a changed TEXTCOLOR or AutomapWall saved into a
      mod and seen in the game; New… starting as the picked color; a bad color ("grey") refused
      on Save; Planet Strike's MENUBACK over Aliens of Gold's; a color field's … in the font,
      menu and actor windows offering the names (and #RRGGBB still typed).
- [ ] Color translations page: Wolf3D's translations with "2 ranges, 26 colors" lines, the
      player colors drawn on the player, allies on a guard, carriers and grayscale as strips
      (checked once, 2026-12-14). **(never tried)** by hand: a range changed and the picture
      redrawn; a bad range ("96:111") refused on Save; New… starting from the picked one's ranges;
      a mod's translation seen recoloring a guard in the game; game-info's player-colors **…**
      offering the names; the example mods' translations (boss-demo, hub-demo...) with the mod open.
- [ ] Language strings page: Wolf3D's 366 strings, "every game" and "wolf3d" groups, $MENU_QUIT
      named in menudefs/main-menu.yaml, the multi-line box (checked once, 2026-12-14).
      **(never tried)** by hand: typing Enter in the box and saving (written "…\n…" in the mod's
      language/en-us.yaml); the changed string seen in the game's menu or quit message; New… with
      and without the $; Blake Stone and Planet Strike (their pack's strings over the shared ones);
      key-demo or hub-demo open (their strings listed under the mod); Delete of a shared string from
      a mod (written !remove, but the shared one still shows: the game does the same).
- [ ] A mod's files for one game in the definitions window: multiplayer-pk3's
      gamepacks/wolf3d/game-info.yaml arenas (DM01…) listed in Game info's maps (checked once,
      2026-12-14). **(never tried)** by hand: saving a change to an arena (goes into
      gamepacks/wolf3d/game-info.yaml, not the root file); Spear with the mod (Wolf3D's folder
      applies, spear's own over it); the shareware's own file taking the arenas out; a Blake Stone
      mod's gamepacks/blake/ (left out before the loader fix) seen in the game; *Take out the mod's
      change* with the root file and a pack file both setting it (the note, then a second take out).
- [ ] **(never tried)** A mod's game-info.yaml with the flat keys of 0.9.5 and earlier (`death-fade-style: melt`,
      `menu-music: X`) in Game info: the values show under Fades → death and Music, marked as the
      mod's; saving any change to that file writes them the grouped way (`fades: death: style`)
      with the note saying so, comments kept; *Take out the mod's change* on one of them.
- [ ] **(never tried)** *Copy to mod* of Menu in a standalone game with none: the mod gets
      `menu:` with the stripe's defaults (height 24 and its colors) to fill in.

## 2.14 Scripts (F12)

- [ ] Actions list, callers (click goes to the actor state in Definitions), hooks, problems.
- [ ] Highlighting, autocomplete, hover tooltips, F12 go to definition / Alt+Left back.
- [ ] A syntax error shows live; sandbox-missing names flagged.
- [ ] **(never tried)** Save / Save to / New dialogs; scripts in a `.pk3` mod.

## 2.15 Demos (Ctrl+Shift+D)

- [ ] Timeline, traced path, ghost replay for W demos.
- [ ] Watch in PFWolf.
- [ ] **(never tried)** Spear and Blake demos in the window; `.dmo` open dialogs; Add to mod…;
      replay scrubbed into a fight by eye.

## 2.16 Menus, right-click and delete

- [ ] Every menu bar item; tool strip tooltips (name, what it does, key).
- [ ] **(never tried)** Right-click on every list selects the row under the pointer first.
- [ ] **(never tried)** Right-click → Delete in each browser: confirm dialog, mod files only,
      the browser reloads.
- [ ] **(never tried)** Map grid: a right-drag still pans and shows no menu; a right click shows
      Create in mapdefs (greyed out on a tile with nothing unknown). On a red plane-0 tile it
      offers Wall/Door/Floor code, on a red "?" thing Thing/Trigger/Player start (plus Diagonal on
      a wall), and on a "?" patch badge the Patch. Picking one opens F11 on a new entry with that
      number (an existing one is just shown); Floor code opens floors. Save it into a mod and the
      red mark goes away.
- [ ] **(never tried)** Map grid and 3D view right click → Go to map definition (greyed out on a
      tile the mapdefs know nothing of): lists the tile's wall/door (or the floors codes), patch,
      and its object value's thing/player start/trigger/diagonal/door lock/map-info entry; picking
      one opens F11 on it. In 3D a right-drag still looks around with no menu, and the menu is for
      the surface clicked (a wall face is the wall's tile, not the floor in front of it).

## 2.17 New mod

- [ ] File → New mod… → stand-alone game: it plays at once in PFWolf.
- [ ] File → New mod… → mod of Wolf3D / Spear / Blake: modinfo only, levels editable.
- [ ] File → New mod from data files… (or From data files… under the mods): a folder typed or
      browsed to fills the base list, title and mod folder follow its name, Make it shows the
      report and loads the game; again on the same mod folder asks to write over and keeps the
      names. **(never tried)** Browse… (the folder picker) and the base list's other choices.
- [ ] New mod from data files… with renamed files (FOXTROT1.WL6...): Which file is which… opens by
      itself, sizes and "looks like" shown, a file can't be picked twice, the made mod plays.
      **(never tried)** a real mod's renamed files (Spear's, Blake's); a mod with only some files.
- [ ] New mod from data files… Palette: a .pal beside the data files fills it in, with a swatch;
      the mod's game is drawn in it. **(never tried)** Palette Browse…, a raw VGA palette and an
      .act; a palette that won't read stops Make it with its reason.
- [ ] Art browser: Show → Needs a name lists the made-up names; Name… renames one
      (raw-data-map.yaml and mapdefs walls follow); a level using an unnamed wall gets the F7
      check warning.

- [ ] **(never tried)** The level tutorials (docs/manual/tutorials: first-level, doors-keys-tags,
  your-own-episode, textures-and-sounds), followed by hand in the editor from an empty folder. Their
  finished mod was generated and played by a script; the clicks weren't.

## 2.18 Fonts (Ctrl+Shift+F)

- [ ] Wolf3D: every font listed, previews and character grids look as in the game; text,
      colors and zoom change the preview; the hover line names codes.
- [ ] **(never tried)** Blake and Planet Strike in the window (Font1-5, Font1's note, presenter
      uses); the Fonts Demo mod loaded (its sheet fonts, FDITALIC.fnt, Defined in with the mod's
      fonts.yaml over the game's); Go to on a Lua use (opens the script browser at the line);
      Export font file (.fnt)… and the file loading from a mod's fonts/ folder.
- [ ] Style tab: change a shadow/outline/glow field (preview redraws, ● in the list), Undo/Redo,
      Revert; change Type (other fields come); Save into a mod (the game reloads, the change is in
      the game: HudMessage's shadow over the view).
- [ ] **(never tried)** Save into a pk3 mod; New font… (a copy, then saved; a font chunk's copy;
      a name with a space refused); Take out the mod's change…; closing the editor with a changed
      font asks to save; the Definitions window's Fonts tab New… / Delete / Edit YAML.
- [ ] Glyph editor (Characters → Edit glyphs… on SmallFont): pick a character on the grid, draw
      and erase by mouse, width and height buttons, move/flip/clear, Undo/Redo; In use redraws.
- [ ] **(never tried)** Save to mod… (fonts/SmallFont.fnt; the game prints with it: menus, HUD
      messages); New font file… then used by a fonts.yaml `source`; Copy/Paste between two glyph
      editors; "Copy them in" from LargeFont; a too-big font refused; Export .fnt…; closing with
      changes asks; Edit glyph picture… on IntermissionFont (pixel editor opens on FONTL065).
- [ ] Files → Bring in a sheet… with the Fonts Demo's FDGOLD.png: 13 x 17 cells guessed, the
      magenta left out, the characters listed (ABC…Z0…9!?.,:-) drawn right as a sheet font and
      as a vga font.
- [ ] **(never tried)** Its Save to mod… (graphics/NAME.png + fonts.yaml, the game prints in it);
      Open in the glyph editor… then saved; Add font file to mod… with a .fnt and a .wsf (the
      game prints in it by name); Export as a PNG sheet… (the PNG opens in a paint program; the
      clipboard's entry and the PNG in a mod print like the vga font).

## 2.19 Actors (Ctrl+Shift+A)

- [ ] Wolf3D: the Guard plays Chase in a loop; Attack goes on into Chase with Follow next-state
      (and starts over without it); views 1-8 turn it; Next frame, Restart, ½× and ¼×, Space to
      pause; a click on a timeline frame shows it.
- [ ] The Pistol plays Ready from below the box; Used by on the Guard: the mapdefs things line
      and a level's Go to (the level opens with the first guard's tile picked).
- [ ] **(never tried)** Blake and Planet Strike in the window (BlakeMonster classes, Informant,
      their weapons); a mod with its own classes (an example mod: its file in Defined in, an
      extend over a game class); a class with a ⚠ (a misspelt action or sprite in a mod);
      Go to on a mapdefs use (the Definitions window at the thing), a Lua use (the script
      browser at the line) and a game-info use; Show sprite (F6 on the frame's sprite); Open in
      Definitions; a state with an A_Jump action (the preview waits, Go on).
- [ ] Fields: change the Guard's health (● in the list, the numbers line, still playing), Undo /
      Redo / Revert; Add property (monster.chasespeed comes up empty; a Blake-only one isn't
      offered); a parent that's no class (the problem, no timeline).
- [ ] **(never tried)** Save into a mod (the game reloads; the Guard in a level has 50 health and
      still its states); Take out the mod's change…; New actor → Built on this one… with thing
      numbers (saved: the map palette has the eight things, one placed plays as the class);
      A copy of this one…; closing the editor with a changed class asks to save; a pk3 mod.
      Saving Monster (say a radius) asks first, naming the classes built on it; no saves nothing.
- [ ] Frame tab: pause on the Guard's Attack, change a frame's tics, letter (the picker's
      pictures), think and action (the pickers; what they do shown); + Frame, Duplicate, Take out,
      ←/→; the ending (loops, stops, goes on to); + State…, Rename…, Take out state; a parent's
      state changed on a class built on the Guard; Raise shown but not changeable.
- [ ] Timeline drags by mouse: a frame's right edge (its tics; the Guard's first Chase frame
      10 → 20), a frame dropped on a state's name under the timeline (moved to its end; with Ctrl
      copied).
- [ ] **(never tried)** Dragging a frame along the timeline to another place in its state;
      saving a state change (the game plays it: a guard shooting slower); light and particles
      typed as YAML.
- [ ] Put it on the map (the Guard: things plane, "Guard (24 ways)" picked); Edit picture… on a
      paused frame (the pixel editor on its sprite).
- [ ] **(never tried)** Sounds ticked, by ear: the Guard's Attack (its shot), Death (its scream),
      Spawn to Chase (its sight); Edit picture… on a view a sprite lacks (a blank one, saved into a
      mod, then shown in the preview).
- [ ] Seen from the player, Blake: FloorLamp darkens with the distance slider, the line under it
      saying its fade step less its lighten (+6); the caption at 2, 8 and 24 tiles.
- [ ] **(never tried)** Seen from the player on an explosion (lighten(explosion): nearly unshaded),
      a frame with `bright` (unshaded at any distance), a flickering light's lamp-dim frame
      (darker), a Blake weapon's Ready/Fire (lit, never faded); Wolf3D (says it has no default
      shading); Planet Strike; the same thing in the game at about that distance looking alike.
- [ ] Seen from the player, Wolf3D with the switch demo: Shading from MAP01, Zone 1 (light 24):
      the Guard near black, "no fade, light level 3 of 31 (zone 1)".
- [ ] **(never tried)** A zone with an effect (a mod's flicker or strobe zone: the preview
      flickers with it while playing); a tinted zone; Set by hand: a fade color and max fade on
      Wolf3D (fades), a bad value (said, left out), Clear; a Planet Strike floor's own fade-start.
- [ ] Seen from the player with a light of its own (2026-11-11): a mod's guard with a green
      pulsing `light.*` on moody-lights' dim default map is tinted green and brightens and dims.
- [ ] **(never tried)** A set light (`light.mode: set`) on a full-light level (darkens it); a
      frame's `light: none` (its light goes out on that frame); a weapon in hand with a light
      (lit at the player's spot); a flickering class light by eye.
- [ ] **(never tried)** Map Properties → Fade curve: inverse saved into a mod (game-info
      `fade-curve: inverse`), the 3D view and the game both fading the inverse way; a zone with
      only ambient sound keeps the level's light in the 3D view.
- [ ] **(never tried)** One-line frames in the actor window: a mod class written with `GARD IJK
      15` lines, `frame:` entries and `goto` lines shows its frames and plays; editing a frame,
      moving one to another state and adding a state save it back in one-line entries (a `goto`
      line at the end); a mod class written in the long form (`sprite:`/`frames:`/
      `tics-per-frame:`) edited the same way stays long. Write states short (button or the
      class list's right-click) turns a long class into one-line entries as one undo step, plays
      the same, and says "short already" the second time. F11 shows a one-line entry as text, and
      a `frame:` entry with its frame field.

## 2.20 Menus (Ctrl+Shift+M)

- [x] Wolf3D (2026-11-17, driven): main-menu drawn as the game's; a click on Load Game picks it
      (outlined, cursor there), Down twice skips Save Game to Back to Demo; Sound with Wide on
      (checkboxes, sliders, the margins); YAML tab: a click on the title picture selects its
      entry; Edit… on pfwolf.pk3's file opens F11's YAML tab with the menu beside it.
- [x] A mod's menudefs/sound.yaml (2026-11-17, driven): listed as changed by a mod, both files
      under Files and uses; Edit… on the mod's, then typing a new title y redraws the menu at once.
- [x] Blake (2026-11-17, driven): its own menus marked, the multiplayer ones faded, ⚠ on
      jukebox, new-class and new-level (Wolf3D's legend picture), the bar flashing.
- [ ] **(never tried)** Home/End and an item's letter in the preview; In a game (Back to Game,
      Save game open); Checkboxes on off; Rows on new-game and new-class (fit-items grows the
      window, then scrolls with marks past max-rows); 3x and 4x zoom.
- [ ] **(never tried)** Double-click: an item that opens a menu (Options → its menu), a Graphic
      (the art window on it); Go to on an Opened by line; the list's filters (the game gets to,
      the pack's own, mods', problems) and search by file or mod.
- [ ] **(never tried)** Planet Strike and Spear menus; a mod's own new menu (a CP_Menu item names
      it); a problem typed into a mod file (an unknown action, a misspelt picture) shown under the
      F11 preview and, saved and reloaded, in the menu window; the palette window changing colors
      redraws the menu.
- [x] Fields (2026-11-17, driven): sound's Indent 56 → 80 drawn at once (● in the list, Changed,
      not saved); a click on the window in the picture opens its entry (#3); Ctrl+S into a scratch
      mod already changing sound wrote only `indent: 80` beside its title entry, the game reloaded.
- [x] New menu… (2026-11-17, driven): +my-test opened from options: a window and a Back row,
      "new, not saved"; options gets a my-test row (●).
- [ ] **(never tried)** Saving a new menu (the mod picker), then options (its row: `after:`); the
      game opening it from Options; + and ✕ and ↑ ↓ on rows and components; a component's type
      changed (its params change); Undo / Redo / Revert; a Window with no id changed on main-menu
      (asks before writing components whole with !replace); closing the editor with a menu changed
      asks to save; a pk3 mod; Blake (a highlight bar's cursor fields).
- [x] Laying out (2026-11-17, driven): sound's Window dragged +20, +10, then its bottom edge −10;
      Ctrl+Z undid the resize alone; a row dragged moved the rows (position 24,62 → 14,72).
- [ ] **(never tried)** Ctrl+arrows (Shift: 8) on a picked part; Snap to 8; Alt-drag on main-menu's
      centred title (horizontal-orientation goes, x set); Shift-drag a row (indent, row height); the
      bar's edges on Blake; the highlighted picture on new-game (a selection-pic made); Esc while
      dragging; the guides on a wide picture; a drag saved (only the params changed written).
- [x] Extras (2026-11-17, driven): the game with `--exec "menu sound"` on Sound, Esc to the main
      menu; As pfwolf.pk3 has it on a mod's sound; Rows 7 on new-game (window outlined green and grown,
      title orange); F5 on new-game started the game on its episode screen.
- [ ] **(never tried)** Save picture… (a PNG at the zoom shown); F5 on a mod's own menu (opened as
      a CP_Menu row would) and on a changed menu (asks to save first); the menu command typed in the
      console during a game (opens when the menu next does).
---

# Part 3: Linux and macOS

See docs/dev/mac-linux-plan.md; phase 1's changes were only run on Windows.

- [ ] **(never tried)** Windows still: F8 plays sounds (winmm, as before); Edit outside → Pick a
      program… offers `.exe` files; the menu's other item reads "The system's own program for PNGs".
- [ ] **(never tried)** Linux: with Steam/GOG's upper-case `VSWAP.WL6` etc. beside the game, it
      finds them (no "missing data files"); settings and saves land in
      `~/.config/PFWolf/<game>/configs` and `savegames` (folders, not one long file name).
- [ ] **(never tried by ear)** Windows: sound and music in the game on the bundled OpenAL Soft
      (`soft_oal.dll`, no OpenAL32.dll beside the exe) and on SDL 2.32.10: window, fullscreen,
      mouse, a controller as before.
- [ ] **(never tried by ear)** Linux (x64 and an ARM board if there's one) and an Apple Silicon
      Mac, with nothing installed: the game opens a window on the bundled SDL2, and sound and
      music play on the bundled OpenAL Soft.
- [ ] **(never tried by ear)** Editor on Linux/macOS: F8 plays sounds and songs through OpenAL
      (Play, Stop part way, loop, the position counter); without OpenAL the window says so.
- [ ] **(never tried)** Editor on macOS: Pick a program… offers apps (GIMP.app) and Edit outside
      opens the picture in it; on Linux any program file.
- [ ] **(never tried)** Linux tarball (Package workflow's artifact): unpack, `./PFWolf` starts;
      `./install-desktop-entries.sh` puts PFWolf and the editor in the application menu with their
      icons and both start from there; `--remove` takes them out.
- [ ] **(never tried)** Data files only in `~/.local/share/PFWolf` (none beside the game): the game
      finds them; a missing one's error names both folders.
- [ ] **(never tried)** The game folder read-only (`chmod -R a-w`): a mod in
      `~/.local/share/PFWolf/mods` shows in Options → Mods and loads; `--make-mod` and the editor's
      New mod default to that folder; a crash writes `crash.log` there.
- [ ] **(never tried)** Windows: data files only in `%LOCALAPPDATA%\PFWolf` are found; a mod there
      shows in the Mods screen.
- [ ] **(never tried)** Mac zip (Package workflow's artifact), Apple Silicon and an Intel Mac:
      both apps show their icons; the first open asks, right-click → Open gets past it; with the
      data files in `~/Library/Application Support/PFWolf` the game plays with sound and music;
      settings and saves land in `~/Library/Application Support/PFWolf/<game>`; the example mods
      inside the app show in Options → Mods.
- [ ] **(never tried)** Editor on a Mac: with no folder remembered it opens PFWolf.app beside it;
      picking PFWolf.app as the game folder works; Play starts the game; the 3D view (F3) draws;
      the Definitions window (F11) shows the fields' descriptions.
- [ ] **(never tried)** Windows: the published single-file editor's Definitions window (F11) shows
      the fields' descriptions (the docs XML lookup changed).
- [ ] **(never tried)** Retina Mac, Auto resolution: the game is sharp (drawn at the window's pixel
      size, not scaled up), the UI scale picks a size that reads well, the mouse still aims at
      the menus, and `perf` shows a playable frame rate in a window and fullscreen. A set
      resolution (e.g. 640x400) looks as before.
- [ ] **(never tried)** Linux AppImage (x86_64, and aarch64 if there's a board): `chmod +x`, run it:
      the game, with data files in `~/.local/share/PFWolf`; `--editor` opens the editor on the
      AppImage's own game folder and Play starts the game; the desktop entry's Editor action
      (through AppImageLauncher or similar); a new mod goes to `~/.local/share/PFWolf/mods`.

---

## When done

- Move each failure into an issue or `docs/dev/todo.md`.
- Restore the backed-up `%APPDATA%\PFWolf` and `editor.json`.
