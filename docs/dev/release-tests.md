# Before 1.0.0: hands-on tests

The short list to do by hand before 1.0.0, in order: what was new in 0.9.6 and is most likely to be
met by players. 0.9.6 went out with the unticked ones still to do. [manual-testing.md](manual-testing.md)
has every test in full. Tick them on the work list page (its first tab, built from this file by
[worklist/build-worklist.ps1](worklist/build-worklist.ps1)). Add what later betas bring.

Run commands from `PFWolf\bin\x64\Debug\net10.0`, where the game files and example mods are.

## 1. Setup and start-up

Run the game from `PFWolf\bin\x64\Debug\net10.0` and the editor from `PFWolf.Editor\bin\x64\Debug\net10.0`.

- [x] Copy `%APPDATA%\PFWolf` somewhere safe first: some tests change your settings and saves.
- [x] Start `PFWolf.exe`. The Little A Games logo and a red loading bar show at once with no white flash, a key
      skips the logo, and the game goes on to its title.
- [x] Play the first few minutes of Floor 1 with no mods. Doors, guards, the pistol, pickups and sounds are all
      as they were in 0.9.5.
- [x] Save, quit, start again and load. Then load a save you made with 0.9.5, if you have one.
- [x] Options → About PFWolf: the page reads well, and Visit Our Website and Report a Problem open the right
      pages.

## 2. Mods menu

Options → Mods, with the example mods in the `mods` folder.

- [x] Scroll the whole list with the arrows, PgUp/PgDn and Home/End. The description follows the cursor, and no
      names or text run over each other.
- [x] F1 on a mod opens its details page. Scroll it, press Enter to switch the mod on, then Esc back to the list.
- [x] Leave the menu and say yes to the restart. The mod is on. Switch it off the same way.
- [x] **(never tried)** Press Tab in the list: the mod catalog opens in your browser.

## 3. New example mods

Each replaces Floor 1, so run one at a time.

- [x] **(never tried)** `PFWolf.exe --file two-weapons-demo`: start a new game and pick two weapons. In the armory,
      Use swaps the weapon in your hand for the one on the floor, and holding Use doesn't swap it back.
- [x] **(never tried)** Still in it: G drops your weapon and you can pick it up again with the same rounds in it.
      Play to the exit. There's enough ammo, and the weapons sound right.
- [x] **(never tried)** `PFWolf.exe --file vehicles-demo`: walk the mech with the mouse and keyboard. It feels good to
      drive, the shake and view bob aren't too much, and both guns look and sound right.
- [x] **(never tried)** In the mech: get out while firing, get back in, then save and load while inside. Your own
      gun comes back when you get out.
- [x] In the same level, drive the jeep and the tank. Get killed in one: the level starts again with you on foot.
- [x] **(never tried)** `PFWolf.exe --file hires-demo`: walk the gallery. The east side is sharper than the west but the
      same size, with no shimmer or seams, and the door slides cleanly.
- [x] **(never tried)** `PFWolf.exe --file minecart-demo`: play to the exit. The carts are fair, and wrecks never trap you.
- [x] **(never tried)** `PFWolf.exe --file gimmicks-demo`: pick up all three power-ups, shoot one trooper in the back,
      and let the informant reach the alarm once.

## 4. Crouching, tall walls and Spear

- [x] **(never tried)** Crouching: drop `midnight-assault.pk3` on `PFWolf.exe` and hold C. The view eases down and back
      up, you walk slower, and you can creep up behind a guard and stab him.
- [ ] **(never tried)** `PFWolf.exe --file rooftops-demo`: walk along the tall walls. Their edges and textures are
      straight, with no steps or jitter as you move.
- [ ] `PFWolf.exe --game spear`: the skill menu has its "How tough are you?" picture. Stand still for 30 seconds in a
      level and BJ looks bored; with `god` on, he has his god mode face.
- [ ] Start Blake Stone (`--game blake`) and Planet Strike (`--game planetstrike`). Play a few minutes of each, then
      save and load.

## 5. Editor

Make a scratch mod with File → New mod… and work in that, not in the example mods.

- [x] Open the editor and a Wolf3D level. Paint a wall, add a guard, save, and play the level from the editor.
- [ ] Open Definitions (F11) and click through every page in the sidebar. None is empty or broken, and Ctrl+P
      jumps to what you type.
- [ ] **(never tried)** Change a color on the Colors page and save it into the scratch mod. The game shows it.
- [ ] **(never tried)** Do the same on the Status bar page (move or recolor the health), and check it in the game.
- [ ] **(never tried)** Do the same on the Language strings page (a menu string), and check it in the game.
- [ ] **(never tried)** On the Sounds page, press Play on a few sounds. Change one's pitch, save, and hear it in the game.
- [ ] Show → Floor codes: the colors and numbers read clearly, and the map stays smooth as you scroll and zoom.
- [ ] **(never tried)** Ctrl+I: import a UWMF map made for ECWolf. Its walls show, Ctrl+Z undoes it, and the imported
      level saves and plays.
- [ ] **(never tried)** Give a guard class one-line frames in the Actors window (Ctrl+Shift+A, Write states short), save
      it and play. The guard acts as before.

## 6. Multiplayer

Two real PCs if you can, both with this same build. Two windows on one PC cover the rest.

- [x] **(never tried)** Two PCs on your network: host on one, find or join the game from the other, and play a co-op
      floor to its end. `net_status` in the console shows matching checksums throughout.
- [ ] **(never tried)** Join a co-op game that's already going. The two stay in step, also with someone standing on a
      damaging floor (hazards-demo has them).
- [ ] **(never tried)** Co-op with two-weapons-demo: each player picks their own weapons in the lobby, and one picks up
      what the other drops.
- [ ] Deathmatch with the multiplayer mod: one player kills another. The kill feed, frags and respawning all work.
- [ ] **(never tried)** One player drives the mech in vehicles-demo while the other watches. It walks and fires for
      both, and only the driver's view shakes.

## 7. The downloads

Once the Package workflow's trial run is done, before tagging.

- [x] Windows: unzip into an empty folder and add your game files. The game and the editor both start, and the
      example mods are in the Mods menu.
- [ ] Linux: the tarball or AppImage starts, if you have a machine for it.
- [ ] macOS: both apps open, if you have a Mac.
