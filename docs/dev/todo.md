# To do

Ideas and follow-ups for later, newest last. Move an item out (or delete it) once it's done.

## Example mods as downloads on GitHub Releases

The docs site's mod catalog (website repo, `docs-site/catalog/`, added 2026-10-21) lists the
example mods as `bundled:`: they come with PFWolf in its `mods` folder, so their pages say to
switch them on, and link their folder in this repository, with no file to download. Publishing
each as a `.pk3` on the GitHub release would let someone with an older or newer PFWolf, or just
the catalog, get one on its own.

- On each release, zip each `examples/mods/<id>` folder's contents (not the folder itself) as
  `<id>.pk3` and attach them to the GitHub release, beside the game's own build. A script in
  `examples/tools/` (or a CI workflow on tag push, if pf-wolf gets CI) keeps it repeatable.
- Give the example mods' `modinfo.yaml` an `id` (their folder names) and a `pfwolf` range, now
  that a release pins them to a version.
- In the website repo, `docs-site/scripts/catalog.mjs`: a bundled mod's page also links its
  `.pk3` on the latest release (`<repo>/releases/download/<tag>/<id>.pk3`), alongside "comes with
  PFWolf". Decide whether a bundled entry gives the link itself or it's worked out from the tag.
- Check: the release has a `.pk3` for each example; each loads with `--file <id>.pk3` on that
  release (`mods` lists it, nothing warned); the catalog's links download them.

## Blake Stone: where PFWolf still differs from bstone

Checked against the code on 2026-10-23. bstone's source (the behaviour reference) is at
`D:\projects\Wolf3D\wolf4sdl sources\bstone-master`. The goal (decided 2026-10-27) is parity with
bstone as far as the engine allows, so every difference below matters. Untested items are
in `docs/dev/manual-testing.md` §1.9–1.10, not here. Fixed since the list was made: the random
charge pack, the quit and menu questions, ^AN animations, the lose screen's scrolling, the warp
out and in, no firing during Goldfire's morph, the shootable detonator, door blasts and the
radar's pushwalls, and security lights hearing a noise for a tic longer (bstone's `alerted`).
Then (2026-10-24): Planet Strike's help-page shapes, the points ratio (points earned out of what
the floor's counted enemies and treasure are worth), the random flickering light, lamps lit a
little (`lighten`) rather than drawn unshaded, the water puddle's 15-health rule, the detonator
caught in a blast waiting 20 tics (Death.Blast), the informant's last-points hint, and the
elevator panel's overhead map.

Then (2026-10-24, later): outlet and warp-site timers saved with the level, enemies kept off
the elevators' area 0 (floors monster-keep-out), and bstone's Game Switches (lighting, REBA
attack info, show ceilings, show floors) as Game Options settings on a Blake Switches screen.

Then (2026-10-24, last): the attack info shows each attacker's own bstone message with its
animated picture (actordefs `attackinfo`, info area ^AN/^SH/^FC/^BG/^DM/^LM), ooze hurts again
(it now parents BlakeMonster for A_HurtPlayerHere), and the lamps' `lighten` 6 checked against
bstone's shading: AOG's shade_max 51 / normalshade_div 6 is the same inverse curve as our
fade-start 4.52 / max-fade 80, and -12 of 63 levels is 6 of our 31 steps. A lamp is only a little
brighter than an unlit sprite in bstone too.

Then (2026-10-24, after that): the electro-alien fires a stream of bolts (bstone runs its T_Shoot
as a think, so one a tic for 14 tics); Goldfire and the liquid alien were checked and already
match bstone. Lighting as bstone's `lighting` field: a state modifier `lighten(N)`; explosions
(floating bomb, transport, turret, generator, security cube) lighten(26) for bstone's
EXPLOSION_SHADING, the bomb's and transport's dying back; a hitscan shooter's frame after it
fires lighten(5) (T_Shoot's -10); the generator and security cube lit as lamps (lighten 6)
rather than bright. Planet Strike's floors take bstone's per-floor shading (area number mod 6)
instead of all having Aliens of Gold's.

Then (2026-10-26): the flickering light's dim frames darken as bstone's (LAMP_ON_SHADING + 12
or + 16): lit is lighten(partial-bright), the first dim frame plain, the second lighten(lamp-dim),
-2 steps. A lighten level below 0 is darker; a frame's level counts alone when the actor has no
`lighten` of its own.

Then (2026-10-27): the outlet and warp-site waits checked through a save and load (headless,
BlakeLevelAIGameTests; the `levelai` cheat shows them). That found a hang: an electro-sphere
next to an elevator floor (hidden area 0, kept out since 2026-10-24) took a way TryWalk refused
and its move loop never ended (AOG MAP04). A refused walk now counts as blocked; every AOG and
Planet Strike floor was run headless for 400 tics without a hang.

Then (2026-10-27, later): security lights, steam, ooze and the six mission bosses played headless
(BlakeMachinesGameTests: each boss sees, hits, dies and drops the gold card). Two fixes: steam
vents never let off steam, as nothing standing still was ever flagged on screen (the renderer now
flags any drawn thing, as bstone's FL_VISIBLE). Ooze was also made to bite once a round, but
that misread bstone (2026-10-30): T_SmartThought is the think of a 1-tic state looping on itself,
so it rolls every frame of the third frame, and ooze is a think again.

Then (2026-10-27, last): Planet Strike's teleporter map warps out and in, as bstone's
`select_floor` (ex_transported) does; it had just switched floors. A floor arrived at by a warp
fizzles in from black after "Get Ready, Blake!", where it used to fade in, for warp walls too.
The info area says "transporting..." on the black view and through the fizzle, as bstone's
DrawWarpIn (a fizzle-in frame now draws the info area and messages before it fizzles).

Then (2026-10-29): the text presenter's last two codes, which none of the game's own texts use.
`^DSnn` prints display string nn in place (00, bstone's only one, is the score, set as the game
ends, won or lost); `^PMnn` plays music nn, its place in the game's raw-data-map music list, once
for a run of the same number. One difference on purpose: `^CE` centers a line with `^DS` by the
string's width, where bstone measures the code's digits.

Then (2026-11-25): a full audit of bstone's game code (3d_agent, 3d_play, 3d_act1, 3d_act2,
3d_state, 3d_game, 3d_main, 3d_inter, 3d_msgs, 3d_draw, 3d_menu, jm_tp, movie, 3d_debug) found
the gaps below. Items marked (checked) were confirmed in our code; the rest come from reading
bstone and grepping ours, not from play. bstone's own modern extras (renderer options, always
run, rotating automap...) are left out on purpose. Both games unless marked.

Done since the audit: Novice (2026-12-06) quarters what Blake is dealt (skill `damage-taken`
0.25, bstone's gd_baby points >> 2) and blasts don't hurt him (skill `blast-damage-taken` 0),
except the floating bomb's, an A_Explode `"attack"` (bstone's ExplodeRadius exception); Planet
Strike inherits it. BlakeNoviceGameTests. Weapon messages and switching (2026-12-07), game-info
`weapon-switching`: weapon keys say "SELECTED WEAPON / ACTIVATED AND READY." or "...NOT CURRENTLY
AVAILABLE." (CheckWeaponChange); running dry falls back to the auto charge pistol (`fallback`)
with "ENERGY PACK DEPLETED" or "NOT ENOUGH ENERGY FOR SELECTED WEAPON" for 600 tics (T_Attack,
hud-messages Warning); Aliens of Gold keeps the pistol after energy's picked up (`take-back:
false`; Planet Strike `true`, GiveAmmo); a pickup is taken up when its slot is above the weapon
in hand's (`pickup-switch: higher-slot`, GiveWeapon). Wolf3D unset, unchanged. Cheat `press`
holds a control down for scripted tests. BlakeWeaponSwitchingGameTests. The LED score counts up
(2026-12-07), statusbar.yaml score `count-up` (blake on, Planet Strike inherits, Wolf3D off):
the score box climbs to the score a quarter of what's left a tic over 1500, else 8 (bstone's
UpdateScore, which runs a frame); a score gone down shows at once. Only for show and the local
player's, so not saved (bstone saves tic_score): a loaded game shows its score at once. `give
points` also says what the box shows. StatusBarDrawingTests, BlakeScoreCountUpGameTests. The
info area's message light (2026-12-07), statusbar.yaml `message-light` (x, y, `lit`, `dim`) at
0,40: lit while a message is up, dim with the idle text, neither with the ready text (bstone
draws nothing for its untimed REBA message, so the bar's own picture shows). The pictures were
misnamed KeySlotOff/KeySlotOn; now MessageLightDim/MessageLightLit in every Blake pack (the same
place after N_DASHPIC in each, and before INFOAREAPIC in Planet Strike's). Seen lit and dim in
headless screenshots, AOG and PS. StatusBarDrawingTests, BlakeReleasesGameTests. Door messages
(2026-12-07), doors.yaml `use-message` ("OPERATING DOOR.", each use of a door that isn't locked)
and `unlock-message` ("ACCESS GRANTED / DOOR UNLOCKED.", in its place when a card opens a locked
one) on every Blake door, in the lock messages' style (bstone's OperateDoor, MP_DOOR_OPERATE =
the usual priority); the AOG exe has the same texts. Planet Strike inherits them.
BlakeDoorMessagesGameTests. No slide on death (2026-12-07), actordefs flag NOSLIDE (bstone's
FL_NO_SLIDE, checked in StartBlowBack) on the genetic guard, both mutant humans, the large
canister alien and the gurney mutant; the small canister alien, bosses and humans still slide.
The pod has the flag in bstone but its death never runs T_BlowBack, as ours. Planet Strike's
statue-born mutant human slides (bstone's morph keeps the statue's flags), so it's its own class,
MorphedMutantHuman2 with `~NOSLIDE`; ~FLAG now works through `parent:` (ActorInheritance), not
only in a mod's merged classes. BlakeNoSlideGameTests, ActorInheritanceTests. Enemies go on
while Blake's view turns by itself (2026-12-07), game-info `actors-during-turns` (blake on,
Planet Strike inherits, Wolf3D off): through the death turn, a warp out's turn and the victory
run's, every actor but the players thinks each step (MapManager.ActorsWhileTurning) and nothing
hurts Blake meanwhile (session TurningUnhurt, bstone's godmode in RotateView; the attack info
still shows). Playing alone only: those turns are each machine's own, outside the lockstep
frames. A warp or the victory run turns from inside the player's own think, so the actors think
again in the rest of that tic, as bstone's do. BlakeTurnActorsGameTests. "Get Ready, Blake!"
after a death (2026-12-07), game-info `level-start-message-after-death` (blake on, Planet Strike
inherits, Wolf3D off): a floor starting over shows the level-start-message over the blacked-out
view, then fades in, where it used to fizzle in (bstone's GameLoop: DisplayPrepingMsg on every
load, then DrawPlayScreen's fade). The ready-text "ALL SYSTEMS READY." is up under it, as before.
Playing alone only (deaths with others respawn in place). The "-- LOADING --" top bar is still
its own item below. BlakeDeathRestartGameTests (seen through the message's ^PM music). Use at
a wall thuds (2026-12-07), game-info `use-wall-sound: world/hitwall` (blake on, Planet Strike
inherits, Wolf3D unset): any wall tile ahead but a door, switches, panels and pushwalls too, each
tic use is held unless the last thud still sounds (bstone's Cmd_Use and
sd_play_player_hit_wall_sound). That rule is bstone's own ("BBi Play sound only for walls"): the
original DOS T_Player (Planet Strike source, 3D_AGENT.C) plays HITWALLSND after every Cmd_Use,
whatever's ahead, doors and open floor too. PlayerUseTests. The "ATTACKING:" message ends when
one of the attacker's class is killed (2026-12-08), as bstone's KillActor (MsgTicsRemain = 1 when
LastInfoAttacker is that class): the attack info is shown about the attacker's class (a
HudMessage `Source`), and Monster.Kill takes down its class's messages on the next tic
(HudMessageManager.EndFrom). No setting: only attack info has a source, and only games with
attack info (Blake) show it. New console commands for tests: `msg_list` (the messages up) and
`killall [class]`. HudMessageSourceTests, BlakeAttackInfoGameTests. Three of bstone's
ExplodeFill rules (2026-12-08): game-info `blast-player-damage: 20` (Blake takes EXPLODE_DAMAGE
from any blast he's in, whatever it deals, before the skill's blast-damage-taken; a playermax
still caps it), so the generator's 35-50 hurts him 20; actor property `blast.damage: 500` on the
floating bomb and volatile transport (a blast deals them that, unscaled, so they chain); and
game-info `blasts-through-moving-doors` (a blast spreads through a door that's opening or
closing; only a shut one stops it). blake on, Planet Strike inherits, Wolf3D off. The fill's
reach matches already (EX_RADIUS 2 = our default radius). MissilesTests, BlakeBlastRulesGameTests.
Blast flashes and explosion noise (2026-12-08): game-info `blast-flash: BlastFlash` (blake on,
Planet Strike inherits, Wolf3D unset) spawns a small EXPL burst on each thing a blast hurts
(bstone's SpawnFlash in ExplodeFill), none on a cloaked actor or one with actor property
`blast.noflash` (floating bomb, volatile transport, armed plasma detonator, as bstone's switch).
Its later frames take 4 tics each where bstone's take a random 1-8. A runtime effect
(SpawnAtActor): not counted, not solid, not on the automap. Explosions alert enemies by
themselves (MakeAlertNoise): crate death (an A_MakeNoise frame), an A_Explode `"noise"` option on
the crate, the detonator, the PS charge and the anti-plasma shot's last blast (bstone's explosion
frames), the door explosion (SpawnCusExplosion) and the flash itself. MissilesTests,
BlakeBlastFlashGameTests (a crate shot with the silent pistol wakes a cop behind Blake; a game
saved mid-flash loads with it).
Projection generators blast-proof (2026-12-08): `blast.immune` on ProjectionGenerator (bstone's
ExplodeFill breaks out on Aliens of Gold's rotating_cubeobj), so neither a blast nor another
generator's going up hurts one, and no flash shows on it; a grenade that hits one still does (its
A_Missile hit, bstone's GR_DAMAGE). Planet Strike's rotating cube is the security cube, which
isn't shootable and breaks only to the detonator (`monster.blastedby`), as before. ExplodeFill's
only other AOG/PS difference is the cloaked actors' flash, already done.
BlakeGeneratorBlastGameTests. Enemy shots stop on their own side's solid things (2026-12-08),
actordefs flags BURSTONSOLIDS (the projectile: spit, spider, electro and liquid shots, bstone's
FL_PROJ_CHECK_TRANSPARENT) and PROJECTILETRANSPARENT (the thing: every BlakeAlien, the gurney
sleeper, pod egg, electro and liquid alien, Planet Strike's morphed Goldfire; bosses and
morphed creatures inherit it, bstone's FL_PROJ_TRANSPARENT): such a shot bursts harmlessly, as
on a wall, on a solid ally in its ±ProjSize box that isn't transparent or its shooter (humans,
canisters, crates, bombs), and flies through the rest (Projectiles.SolidInTheWay, as bstone's
ProjectileTryMove). Non-allies are hit as before, so faction rivals still hurt each other;
Wolf3D/Spear shots have no flag, unchanged. bstone's quirk of ending a row's check at the first
actor isn't kept; a solid that isn't shootable (a pod egg that never hatches) doesn't stop
shots. BlakeShotBlockingGameTests.
Three small ones (2026-12-08): Goldfire on floor 9 is sixteen times as tough (`monster.floorhealth:
[9, 16]`; bstone's SpawnStand sets start hit points × 15 on mapon 9, then adds them once more to
the zeroed actor; Planet Strike's Goldfire is the same class and the same rule). The vent drips
show each frame 5 to 14 tics, rolled afresh (bstone's ventdripobj, 5 + rnd % 10, first wait too)
with a new actordefs frame field `random-tics: N` (0 to N-1 tics more than tics-per-frame, drawn
from the game's random numbers only by frames that have it, so demos and Wolf3D are unchanged;
an actor rolls its first frame as it joins the level; the editor keeps the field and its preview
plays the shortest). Blake's Default message style lasts 300 tics, bstone's DISPLAY_MSG_STD_TIME
(the 280 was Wolf3D's, copied in with the first Blake messages). BlakeSmallParityGameTests,
BlakeMessageDurationTests, ActorStateResolverTests, StateFramesTests.
Barrier switches for another floor's barriers (2026-12-08), Aliens of Gold: a map-info tag-link
whose floor isn't this one (MapManager.OtherFloorLinks) works bstone's barrier table
(3d_act2.cpp ActivateWallSwitch, UpdateBarrierTable): A_ToggleActive on such a switch flips that
floor's entry (Hubs.SwitchedFromElsewhere, by map and tile, on until first thrown), and the
target's barriers (with the linked-things joined to it) are set to match each time that floor is
entered, fresh or kept, as bstone's follow the table. Its A_Message's {floor-text} names that
floor: "DEACTIVATING BARRIER / ON FLOOR 7" from MAP05 15,9 (MAP08 30,6..8), "ON FLOOR 6" from
17,11 (MAP07 34,59..61); MAP48 51,1 → MAP47 54,52 likewise. A floor left with them changed by its
own switches keeps that; dying puts the table back as it was coming into the floor (bstone's
gamestate copy). Saved at the end of the body and of the kept level start: save version 47, and
46 saves still load (without any). Wolf3D and Spear have no tag-links, unchanged.
BlakeOtherFloorBarrierGameTests, SaveInfoTests.
Unlinked barrier switches (2026-12-08), Aliens of Gold: walls.yaml switch `needs-link` (with
`unlinked-message`, `unlinked-sound`) on walls 45/57, so a switch whose tile has neither a tag
nor a map-info tag-link code (MapManager.IsLinked; bstone: no F8 code on its object-plane spot)
says "WALL SWITCH NOT OPERATIONAL!!" (the AOG exe's text too) with bs/noway and stays as it is,
from a smart switch's trigger as well as by hand (bstone's ActivateWallSwitch). The only one in
any AOG release is MAP17 35,61, used from 36,61. Planet Strike's switches replace blake's whole
and never refuse (bstone gives every PS switch a barrier code); Wolf3D and the mods' switches
don't need a link, unchanged. PlayerUseTests, BlakeUnlinkedSwitchGameTests.
Elevator doors on the overhead maps (2026-12-08), Aliens of Gold: doors.yaml `overhead-color:
elevator-door` on doors 94/95, and `elevator-door: 253` in the elevator panel's and the TAB
popup's colors, so they show in palette-cycling 253 open, shut or locked (bstone's ShowOverhead
0xFD, tested before the lock and closed tests). The overheads draw palette indices straight, so
the cycle shows. Planet Strike's teleporter map doesn't list the name, so its doors show as any
other (bstone's is_aog); the radar and automap don't use it. RadarTests. Leaving a floor shuts
the elevator door (2026-12-08), game-info `close-door-on-leave` (blake on, Planet Strike
inherits, as bstone has no AOG check): leaving a kept floor any way but dying (elevator,
teleporter, `map` warp, exit) shuts the first door diagonal to the player, NW, SW, NE then SE
(bstone's ClearNClose, from GameLoop's ex_warped fall-through), unless something stands in it or
it's blown open. Unlike bstone, a door that was open parts its areas again. Wolf3D off,
unchanged. CloseDoorOnLeaveSettingTests, BlakeElevatorDoorGameTests.
Three Planet Strike enemy differences (2026-12-09), data only in actordefs/planetstrike: the
mutant human ("dog boy") fires ElectroShot where Aliens of Gold's spits (an `extend`ed Attack
state; bstone's T_Shoot, is_ps() ? electroshotobj : scanshotobj), the statue-born one too; the
cyborg warrior, reptilian warrior (morphed ones too) and bio-mech guardian leave a ChargePack
(`dropitem`; bstone's KillActor PlaceItemNearTile(bo_clip2) when is_ps()); and the armed fission
detonator's blast deals 500 (bstone's PLASMA_DETONATOR_DAMAGE; Blake still takes
blast-player-damage's 20). PlanetStrikeEnemiesGameTests.
The rest of Planet Strike's differences (2026-12-09). The anti-plasma cannon's shot flies up to
2x speed (`speed.random`), blows open a door it flies into for good (new property
`missile.blastdoor`: a class spawned on the door, as TryBlastDoor's door explosion; Missiles.HitSolid),
and its second blast hurts Blake (blast-player-damage's 20). An arc barrier it hits goes to its
`Struck` state (new property `struckby`: the missile classes that do it): 15 flickers with
ELECARCDAMAGESND as T_BarrierShutdown, then ArcBarrierDead for good. Crates break without a blast
at 3 to 10 tics a frame (crates.yaml); floating bomb and volatile transport death frames take 5
tics (machines.yaml). The idle info area adds "FIND THE DETONATOR!", "DESTROY SECURITY CUBE!"
(detonator held) or "DESTROY GOLDFIRE!" (floor 19) while the next floor is locked: statusbar
info-area `idle-goals` (text, floors, item; the first that fits), any pack's. Oozes animate at 5
to 7 tics a frame; no Planet Strike map places the black2/green2 codes (277/295/313, 286/304/322),
so those weren't added. The electro-sphere flickers among its 4 frames, never one twice running;
the genetic guard dies with PODDEATHSND, the SWAT guard's second with SWATDEATH2SND; the cyborg,
bio-mech and stalker walk without the servo whir; slot key 7 with no detonator says "NO FISSION
DETONATOR AVAILABLE." (`inventory.usenone`). Approximations: the crates' and oozes' random tics
roll per frame (bstone once), the sphere's order is a fixed shuffle, and a barrier switched off
mid-flicker starts over; the shareware's servo is left as it was. 82 of Planet Strike's 93
barrier switch walls have no open floor beside them, in bstone's data too: they're thrown from
afar (floor triggers 158-160, an enemy's death linked by floor code 79), which already worked.
PlanetStrikeCannonGameTests, PlanetStrikeDeathsGameTests, PlanetStrikeActorsTests,
StatusBarIdleGoalTests.
Blake's pause, F1 and F5 (2026-12-09). The pause key shows game-info `pause`'s `message` in
presenter.yaml's message box, in its `font` (Blake: bstone's PAUSED_MSG in font 4), in place of
Wolf3D's "paused" picture, and with `sounds` the sound effects pause with the music
(AudioManager.PauseSounds; bstone's sd_pause_scene_sfx). The main menu's help item is marked by a
menudefs item `help` (Wolf3D's "readthis", Blake's "instructions"): F1 in play runs it, and
starting or loading a game draws it plainly. F5 runs Change View only where the options menu has
a "changeview" item; Blake's hasn't, so F5 opens the main menu, as bstone's. Wolf3D unchanged.
BlakeLevelFlowContentTests.
Blake's JAM cheat (2026-12-09): game-info `cheats`, each code's keys held together or `typed` in
order then Enter, and what it does (heal, all-keys, all-weapons, ammo, reset-score,
keep-score-in-debug, time, info-message, message, stop-sounds). Unset, Wolf3D's MLI and BAT, as
before; Blake's is JAM alone, so MLI and BAT no longer work there, and the shareware has none.
Not done: Blake's radar energy (no radar of ours), and the next extra life's score isn't reset
with the score. CheatCodesTests.
Blake's "Auto Quick Load?" (2026-12-09): game-info quick-load-after-death, asked when the game
loop comes back after a death with lives left, once the player quick-saved or quick-loaded in
this game (bstone's pickquick; a new game clears it); yes loads the quicksave. Not in demos or
with others. Wolf3D never asks. QuickLoadAfterDeathTests.

Game Switches descriptions (2026-12-09, the user's plan of 2026-11-25): a menudefs item
`description` and a menu `description-line` (x, y, width, height, font, color, shadow-color,
background), any pack's menus' (MenuPainter.DrawDescription, drawn as the cursor moves; the
editor's preview too). Blake's and Planet Strike's Game Switches have bstone's four lines and
ones in the same style for ours, at y 143 / 134, with 10 / 9 rows shown so the list stays above
it. Wolf3D's menus have none. MenuDescriptionTests.

Menu fade colours (2026-12-09): data only, blake game-info menu-fade-color #B20000 (VGA 44,0,0)
and planetstrike #A2B2B2 (40,44,44). BlakeLevelFlowContentTests.

Top-bar texts (2026-12-09): statusbar.yaml location `loading-text` (drawn alone on the top bar
as a level is entered, not loaded) and `debug-text` (in the level name's place while
session.DebugOk; the bar is redrawn when the debug keys go on). Blake's bar has bstone's
"-- LOADING --" and "-- DEBUG MODE ENABLED --"; Wolf3D's has no location. StatusBarLocationTextTests.

`^BE` (2026-12-09): the presenter's bell now waits until it has rung (bstone's
sd_wait_sound_done), palette cycles going on, at most 2 seconds. PresenterBellTests.

Debug keys as commands (2026-12-09): `notarget` (Backspace+D: SightPlayer and CheckSight leave
the players out; one shot still turns on Blake, unlike bstone's FirstSighting), `unlockfloors`
(Backspace+U: Hubs.UnlockAllFloors, every floor-number of the level's cluster), `winmission`
(Backspace+E: PlayState.Victorious) and `count` alias `totals` with the informants (Backspace+K).
All cheats, any game. BlakeDebugCommandsGameTests (winmission untested).

High-score rules (2026-12-09): game-info high-scores `refuse-in-debug` + `refuse-sound` (a game
finished with the debug keys on isn't ranked: bs/noway and no high-score screen, as bstone's
CheckHighScore) and `big-score` + `big-score-color` (scores over 9,999,999 and their ratio in
HIGHLIGHT+1, "90"), set in blake; Planet Strike and the older releases inherit them. Wolf3D and
Spear unset. HighScoresRulesTests.

Grenades hit what they fly through (2026-12-10; the user saw PDU grenades pass through Goldfire
in AOG demo 1, floor 9 = MAP10, where the DOS game's hit him): game-info `missiles-step-each-tic`
(blake on, Planet Strike inherits, Wolf3D off). A_Missile flies the frame's tics one at a time and
stops at the first step whose box (ProjSize either way) touches a wall or a tile a solid thing
holds (ActorMark): a shootable one takes the hit, any other (a KEEPSOLID canister) it just bursts
on. That's bstone's ProjectileTryMove (per tic, by actorat). Before, it moved the whole frame (~1
tile at 7-8 tics) and checked distance at the end, so it stepped over enemies. BlakeGrenadeHitsGameTests.
Demo 4 (the DOS-checked one) has no grenades and is unchanged.

The grenade matched to bstone after that (2026-12-10, same day): its random numbers are drawn
as bstone's grenadeobj in the same order, and it blows up in the same think it hits.
- Thrown: `spawn.rolls: 1` (SpawnNewObj's countdown, now taken in MapManager.SpawnAtActor), the
  speed, then the angle (`spread.mask: 3`: +1 - (rnd & 3), wrapped as bstone's <= 0 / > 359).
- Flight: `missile.range: 8` (Chebyshev tiles from the thrower's tile, kept in Temp1/Temp2) ends
  in its Expire state (GREN E-I, `3 + (rnd & 3)` a frame); a hit ends in Death (EXPL A-E,
  `3 + (rnd & 7)`). Stepping a tic at a time, the first tile in its box (row by row) decides:
  a solid thing, a wall, or a solid static only once its middle's in the static's tile
  (Projectiles.TileStops staticsByCentre; barriers' TileBlocker tiles still stop it by the box).
- Rolls: A_Missile / A_Explode `"modulo"` (min + rnd % range: 40 + (rnd & 0x7F), 50 + (rnd &
  0x7F); the generator's blast 35 + (rnd & 15) too); A_AnimDelay(base, mask) rolls the explosion
  speed once for all its smart-anim frames (Actor.AnimDelay, saved in the snapshot's TicCount
  high byte); A_ActorSound("blastsound") rolls the explode1/explode2 pick (bstone's
  A_DeathScream; the shareware has one sound).
- Blasts with blasts-through-moving-doors (blake): ExplodeRadius does nothing centred on a door's
  tile, open or not; ExplodeFill's depth-first order (E, W, S, N), the player on a tile else the
  one actor the tile holds (ActorMark); each flash (BlastFlash) draws its two numbers there and
  then (spawn.rolls + A_AnimDelay(0, 7), Missiles.BlastHit runs its 0-tic frames at once).
- Result: demos 0 and 1 now play to the end with Blake alive (0: score 32125; 1: Goldfire,
  1008 health, goes down at frame 524, score 22100, health 32); 2, 4 and 5 unchanged. Not
  checked against DOS (the dbx recipe in memory could).
Grenade gaps still left: the speed roll is `7168 + rnd*3584/256` where bstone's is `SPDPROJ *
(1 + 0.5*rnd/255)` (and DOS v3.0's fixed-point form is unknown); its flight picture follows time,
not bstone's distance table (grenade_shapes); Planet Strike's anti-plasma shot (bfg_shotobj) has
none of this. The BlastFlash's first frame is a plain 6 tics, where bstone's is a 5-tic smart wait.

**Level flow and UI** (left as they are, the user's calls)
- High-score names typed in capitals (allcaps, 3d_inter.cpp:305). bstone does the same for save
  names (3d_menu.cpp:3229), but ours stay as typed (user's call, 2026-11-25; names too, 2026-12-09).
- Menus: laid out as bstone's (positions, spacing, cursors checked against 3d_menu.cpp). Game
  Options adds Video and Mods; Game Switches adds the engine's own settings after bstone's four.
  Menu titles may differ from bstone's ("SOUND", "CONTROLS"): the menus are PFWolf's own in part,
  so they're kept (user's call, 2026-11-25).

## game.message from game.onlevel is lost

Found making the Fonts Demo (2026-11-06): `game.onlevel` runs before LevelLoop.PlayLoop, which
clears the messages over the view ("nothing left over from the last level"), so a message a
script shows from onlevel never appears. The Fonts Demo works round it by showing its greeting
on the level's first `game.ontick`. A fix: clear the messages before the level's hooks run (at
level setup and on loading), or keep ones shown since the level was set up.

## Destructible walls: extras

Left out of the destructible walls work (docs/dev/destructible-walls-plan.md) at the user's
choice, 2026-10-28:

- A tall wall that drops a story at a time until it's gone (its plane-3 height going down every
  so many tics; no renderer change).
- A wall that sinks smoothly into the floor (a sub-story offset in DrawPost; solid until it's
  down).
- Walls that come back: A_RestoreWall puts a removed wall back, refused while something stands
  on the tile.

## Stories: after the blocks rework

Left for later by the stories plan (docs/dev/story-level-plan.md, 2026-11-08):

- Enemies that move up and down, a helicopter say: actors with a height of their own, drawn and
  aimed at it, flying over drops and between stories.
- Lifts and stairs: an action (A_SetStory) that moves the player to another story during play,
  rebuilding what's solid, saved with the level.
- Falling and death pits as engine features, if mods want more than blocking tiles and triggers.

## Huge enemy counts (found by the Swarm Demo)

The swarm-demo example mod (2026-11-11: 1,000 / 5,000 / 20,000 enemies on open fields) first ran
Floor 3 at ~4 s a frame once awake. Fixed the same day: wall sprites and items in cached lists
(`WallSpriteBlocking.WallSpriteActors`, `MapManager.Items`, rebuilt when `ActorsVersion` or the
list's count changes), `MapManager.Players` an array (a foreach over IReadOnlyList boxed an
enumerator), `Stealth.Overlooks` and `Monster.FirstHostilePlayer` as loops, and the nearest
1,024 sprites drawn after a real sort. Floor 3 with the whole army awake and the chain gun going
now averages ~16 ms a frame (actors ~7, sprites ~5). What's left, if anyone wants more:

- Every tic still goes through all the actors several times (DoActors, FindCombatants,
  FrameInterpolation.BeginTics, ActorLights.TickActorLights): fine at 20,000, it's the next
  wall at ~100,000.
- Sprites cost ~5 ms at 320x200 with a field full of them; at a high resolution, more. The
  1,024 cap (`GameConstants.MaxVisible`) could become a setting.
- A little garbage is left per frame from LINQ over Inventory (OfType/Where), a few KB.
- Other `map.Players` LINQ (Missiles, ProjectileActions, Doors) runs per shot or per door, not
  per think, so it was left alone.
