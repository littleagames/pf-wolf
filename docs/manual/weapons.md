---
title: Weapon states
order: 6
---

# Weapon states

A weapon is an actordefs class with `Weapon` as an ancestor (Wolf3D's are in pfwolf.pk3's
`actordefs/wolf3d/weapons.yaml`). Its `weapon.*` properties say what it costs and how good it is
(the [actor properties reference](../reference/actor-properties) lists them). Its states are the
weapon in hand: the engine plays them the way ZDoom plays a weapon, and draws the frame it's on
over the view. A weapon's states only ever run in the player's hand. The ones it has as a pickup
on the map (`Spawn`) are an ordinary actor's.

The state rules are an actor's ([Actor states](./actor-states) has them all). A frame's `action`
runs as the frame ends, a state without a
`next-state` loops back to its own first frame, and a frame with 0 tics ends the moment it's
entered. The frame is drawn from its sprite's view 0 (`PISGA0`). Sprite `TNT1` draws nothing.

## The states

| State | When it plays |
| --- | --- |
| `Ready` | The weapon is up and idle. It loops on [`A_WeaponReady`](../reference/actions#a-weaponready). |
| `Fire` | A fresh press of fire, from `Ready`. |
| `Hold` | Fire still held as the attack comes round ([`A_ReFire`](../reference/actions#a-refire)). |
| `ZoomFire` | In place of `Fire`, while zoomed in through a scope (`weapon.zoom`). |
| `Backstab` | In place of `Fire`, when an enemy in the knife's reach is unaware and has its back turned. |
| `Reload` | The magazine is empty, or reload is pressed while it isn't full (`weapon.magazine`). |
| `Deselect` | The weapon is being put away for another ([`A_Lower`](../reference/actions#a-lower)). |
| `Select` | The weapon is coming up after a change ([`A_Raise`](../reference/actions#a-raise)). |

Only `Ready` is needed. A state a weapon hasn't got is never played: without `ZoomFire` a zoomed
shot is `Fire`, without `Deselect` the weapon is gone the moment it's changed from.

## Ready

`Ready` is where everything starts. Its frame should be 1 tic long and loop, running
`A_WeaponReady` each time, as Wolf3D's pistol does:

```yaml
Pistol:
  states:
    Ready:
      - frame: PISG A 1
        action: A_WeaponReady
```

(The [Actor states](./actor-states) page explains these entries; a state with no ending loops.)

A longer frame works, but the weapon answers that much more slowly. Each time it runs,
`A_WeaponReady` does the first of these that applies:

1. **Out of ammo**, it puts the best weapon that can still fire in hand (lowest
   `weapon.selectionorder`; the knife). The weapon picked stays picked: it's taken back up once
   there's ammo for it again.
2. **With a magazine** that's empty, or on a press of reload while it isn't full, it goes to
   `Reload`, if there's ammo to load.
3. **On a fresh press of fire** it goes to `ZoomFire`, `Backstab` or `Fire`, as above.

The change keys (a slot key, or next and previous weapon) are only looked at while the weapon in
hand is on `Ready`, not mid-attack or mid-reload.

## Fire and Hold

`Fire` plays the attack, and its action frames do the damage. [`A_GunAttack`](../reference/actions#a-gunattack)
is Wolf3D's hitscan shot, [`A_CustomPunch`](../reference/actions#a-custompunch) the knife,
[`A_FireMissile`](../reference/actions#a-firemissile) throws a projectile, and
[`A_FireBullet`](../reference/actions#a-firebullet) is a shot at whatever's in the sights. Each
takes one shot's ammo (`weapon.ammouse1` of `weapon.ammotype1`) and fires nothing without it.

Fire only starts on a fresh press. To keep firing while it's held down, end the attack with a
frame that runs `A_ReFire`. With fire still held and a round ready, that goes back to `Hold` (or
to `Fire`, for a weapon without `Hold`). Otherwise the attack carries on to its end and back to
`Ready`. Wolf3D's machine gun fires every 12 tics while fire is held: B leads in, and C and D loop.

```yaml
MachineGun:
  states:
    Fire:
      - MCHG B 6
      - goto Hold
    Hold:
      - { frame: MCHG C 6, action: A_GunAttack }
      - { frame: MCHG D 6, action: A_ReFire }
      - MCHG E 6
      - goto Ready
```

A weapon with `weapon.chargetics` (Blake Stone's auto charge pistol) only shoots when charged:
its attack frames still play, but the shot is skipped. Each shot takes that many tics to charge
again.

[`A_HoldCharge`](../reference/actions#a-holdcharge)`("State")` cooks a throw: while fire is held
it goes back to that state, its power growing, and once fire is let go the attack carries on.
`A_FireMissile` with `"power"` throws as hard as it was cooked.

If a better weapon is picked up mid-attack, it takes the attack over. It goes on from the same
frame of its own `Fire` (counting timed frames from the first), with the same tics left, as
vanilla Wolf3D's did. If the weapon in hand has `Deselect`, or the new one has `Select`, the
change plays those instead (see below).

## Reload

A weapon with `weapon.magazine` shoots from that item, not straight from its ammo. The magazine's
`inventory.maxamount` is how many rounds it holds. [`A_Reload`](../reference/actions#a-reload)
moves rounds from the weapon's ammo (`weapon.ammotype1`) into it, all that fit or as many as it's
told. A weapon picked up comes loaded: an empty magazine is filled from what it gives first.

```yaml
RifleMag:
  parent: Ammo
  properties:
    "inventory.maxamount": 8

Rifle:
  parent: WolfWeapon
  properties:
    "weapon.slot": 4
    "weapon.selectionorder": 1400
    "weapon.magazine": RifleMag
  states:
    # Ready and Fire as the pistol's, with RIFG frames
    Reload:
      - RIFR AB 8
      - { frame: RIFR C 8, action: A_Reload }
      - goto Ready
```

Given a state, `A_Reload` goes there while the magazine still has room and there's ammo left.
This makes a shotgun that loads a shell at a time:

```yaml
    Reload:
      - SHTR A 6
      - goto ReloadLoop
    ReloadLoop:
      - { frame: SHTR B 10, action: 'A_Reload(1, "ReloadLoop")' }
      - SHTR C 6
      - goto Ready
```

Any state whose name starts with `Reload` counts as reloading. While a weapon reloads, use still
works and weapons can't be changed. A fresh press of fire cuts the reload short and fires, once
there's a round in.

## Deselect and Select

Changing weapons is instant, as in Wolf3D, unless the weapons say otherwise. One with a `Deselect`
state plays it first, going down off the view. Then the weapon changed to comes in on its `Select`
state, if it has one, coming up into view and on to `Ready`. Each weapon decides its own half: a
weapon with only `Select` comes up after one that simply vanished.

The two states run `A_Lower` and `A_Raise` on a 1-tic frame that loops. Each takes a speed: how
far it moves the weapon a tic, out of 96 for the whole way. Left out, it's 6, which is 16 tics
each way.

```yaml
Pistol:
  states:
    Deselect:
      - { frame: PISG A 1, action: A_Lower }
    Select:
      - { frame: PISG A 1, action: A_Raise }
```

- **While a weapon goes down or comes up**, fire does nothing. Another change waits until the
  weapon coming up is all the way up.
- **Changed back while it's going down**, a weapon goes on down out of view, then comes back up
  on its `Select`.
- **Out of ammo mid-change** works the same way: the weapon goes down before the fallback comes
  up.
- **A first weapon** (a new level, a loaded game) is simply up, with no `Select`.
- **A `Deselect` that never runs `A_Lower`**, or a `Select` that never runs `A_Raise`, would hold
  the weapon there for good. It's left out instead, so the change happens at once, with a warning.

A weapon built on another (`parent: Pistol`) inherits these states, sprites and all. Give it its
own if its sprites differ, or it goes down as its parent.

The [Holster Demo](../../examples/mods/holster-demo) gives Wolf3D's weapons both states: the knife
quick at 12 a tic, the gatling gun heavy at 4.

## Layers

A weapon can have more pictures than its own: a second gun in the other hand, a muzzle flash, a
strap swinging behind it. Each is a **layer**, as ZDoom's overlays: a number, playing one of the
weapon's own states at its own pace, beside whatever the weapon itself is doing.

| Action | What it does |
| --- | --- |
| [`A_Overlay(2, "LeftShot")`](../reference/actions#a-overlay) | Layer 2 plays the state `LeftShot`, put on if it wasn't there. `"keep"` as a third argument leaves one that's already there alone. With no state, the layer's taken off. |
| [`A_OverlayOffset(2, -20, 0)`](../reference/actions#a-overlayoffset) | Draws it 20 texels left of the usual place (the weapon is 64 high); `"add"` moves it from where it is. |
| [`A_OverlayFlags(2, "mirror")`](../reference/actions#a-overlayflags) | Turns it left to right. `"nobob"` keeps it from bobbing, `"nolower"` from going down with the weapon; `"off"` after any of them undoes it. |
| [`A_ClearOverlays()`](../reference/actions#a-clearoverlays) | Takes off every layer, or those numbered from one to another. |

Layers are drawn lowest number first: those below 1 behind the weapon, those above 1 in front.
Layer 1 is the weapon itself, so `A_OverlayOffset(1, 20)` moves that aside. A layer stays where
it's put until it's moved, whatever state it plays.

A pair of guns that fire in turn is one weapon with a layer. The weapon is the right gun; it
starts the left one's shot halfway through its own:

```yaml
TwinGuns:
  parent: WolfWeapon
  states:
    Ready:
      - { frame: CHGG A 0, action: 'A_OverlayOffset(1, 20)' }
      - { frame: CHGG A 0, action: 'A_Overlay(2, "LeftReady", "keep")' }
      - { frame: CHGG A 0, action: 'A_OverlayOffset(2, -20)' }
      - { frame: CHGG A 0, action: 'A_OverlayFlags(2, "mirror")' }
      - { frame: CHGG A 1, action: A_WeaponReady, next-state: Ready }
    Fire:
      - { frame: CHGG C 6 bright, action: A_GunAttack }
      - { frame: CHGG B 0, action: 'A_Overlay(2, "LeftShot")' }
      - { frame: CHGG B 6 }
      - { frame: CHGG B 0, action: A_ReFire, next-state: Ready }
    LeftReady:
      - CHGG A -1
    LeftShot:
      - { frame: CHGG C 6 bright, action: A_GunAttack }
      - { frame: CHGG B 6, next-state: LeftReady }
```

The [Vehicles Demo](../../examples/mods/vehicles-demo)'s mech has this pair, with the barrels
raised and turning.

- **A layer's shots are the weapon's:** they take its ammo and make its `attacksound`. While the
  weapon is being changed, or firing is off, they do nothing.
- **`A_WeaponReady`, `A_Lower` and `A_Raise`** do nothing on a layer. The weapon's own states
  listen for fire and put it away, and its layers go down with it.
- **`A_ReFire("LeftShot")`** on a layer sends the layer back to that state while fire's held, for a
  gun that keeps its own time.
- **Another weapon in hand** has none of the last one's layers. A saved game keeps them.

## Bobbing

While the player has **Weapon Bob** on in Game Options, the weapon in hand bobs as they walk.
`weapon.bobstyle` says how, as ZDoom's `Weapon.BobStyle` does:

| Style | How it moves |
| --- | --- |
| `spring` | Planet Strike's: up and down only, while walking forwards or back |
| `normal` | Doom's: side to side in a round U, lowest in the middle of the swing |
| `inverse` | A round arch, lowest at the sides |
| `alpha` | A pointed arch, in straight lines |
| `inversealpha` | A V, in straight lines |
| `smooth` | A gentler U |
| `inversesmooth` | A gentler arch |
| `none` | Still |

Without `weapon.bobstyle`, the player's **Bob Side to Side** setting picks: `normal` when it's
on, `spring` when it's off. `weapon.bobrangex`, `weapon.bobrangey` and `weapon.bobspeed` scale
how far across, how far down and how fast it goes; 1 is the usual, a swing 16 of Doom's 168 view
lines each way, once round in 128 tics. A swing is as wide as the player is fast (full at a
walk), and holds still while the weapon fires.

```yaml
GatlingGun:
  properties:
    "weapon.bobstyle": inversesmooth
    "weapon.bobrangex": 0.5
    "weapon.bobrangey": 1.5
    "weapon.bobspeed": 0.75
```

The [Bob Demo](../../examples/mods/bob-demo) gives each of Wolf3D's weapons a different style.

## Carrying only so many weapons

A player normally carries every weapon they find. `weapon-limit` in `game-info.yaml` caps it:

```yaml
weapon-limit:
  count: 2
  swap: use
```

With two held, a third stays on the floor. Standing at it shows "Press Use to swap your Pistol for
the Shotgun.", and a press of **Use** puts down the weapon in hand and takes the other. Anything
Use works ahead of the player (a door, a switch, someone to talk to) comes first.

| Setting | What it does |
| --- | --- |
| `count` | The most weapons a player can carry. 0, or no `weapon-limit`, for no limit |
| `swap` | `use` (the default), or `never`: a weapon there's no room for just stays there |
| `drop` | Whether the **Drop weapon** key (G) puts the weapon in hand down. `true` unless it says `false` |
| `swap-message` | The hint, a language key or the text: `%o` is the weapon put down, `%n` the one taken. Empty for none |
| `full-message` | Shown in its place with `swap: never` |
| `message-style` | Their style in `hud-messages.yaml`; without it, the locked doors' |

What counts, and what happens to the ammo:

- A weapon with `weapon.uncounted: true` is always kept and takes up no room: the knife, and Blake
  Stone's auto-charge pistol. Nor do guns the player only mans or rides with.
- With the knife in hand, a swap puts down the weapon it's in place of, or else the worst of the
  others.
- The weapon put down keeps the rounds in its magazine (`weapon.magazine`), and gives only those to
  whoever takes it, not another `weapon.ammogive1`. The rest of the ammo stays with the player.
- A weapon needs a `Spawn` state to lie on the floor. One without, like Wolf3D's pistol, is gone
  once it's swapped away, and its loaded rounds go back to the player.
- Walking over a weapon already held still gives its ammo.
- A pickup that gives several weapons (`weapongiver.weapon`) gives only the first.
- An enemy with `dropweapon` always drops it, even with `dropweapon.ifmissing`.
- In deathmatch, where weapons stay on the map, the one put down vanishes instead of piling up.
  Each swap there gives the new weapon's ammo again.
- What a player starts with (`player.startitem`), the `give` cheat and MLI ignore the limit.

**Dropping a weapon.** The key puts the weapon in hand on the floor where the player stands, with
the rounds in it, and takes up the best one left. It isn't picked up again until they step off it.
The knife, the last weapon held, one with no `Spawn` state and a gun they only man stay in hand, and
nothing can be dropped in deathmatch. The key's row in Customize Controls only shows in a game with
a limit; a controller has no button for it until one is chosen there.

**A limit for each class.** `player.weaponlimit` on a player class comes before the `count`: 1 for a
scout, 3 for a soldier, 0 for one who carries everything. It works in a game with no `weapon-limit`
too.

**On the status bar.** The `other-weapons` part of `statusbar.yaml` draws what's carried besides the
weapon in hand:

```yaml
other-weapons:
  x: 268
  y: 23
  shrink: 2                 # half the size of its inventory.icon
  box: [256, 23, 48, 12]    # cleared first
  box-fill: bar
```

For more than one, give `spacing` or `spacing-x`, and `count` for more than six. `weapon-pics` names
a picture for a weapon in place of its icon.

**In Lua**, a player has `weapon` (which can be set), `weapons()`, `count(item)`, `take(item)` and
`dropweapon()`.

## Picking weapons before a game

`loadout` in `game-info.yaml` lists weapons to choose from as a new game starts, after the class
and before the skill:

```yaml
loadout:
  weapons:
    Pistol: {}
    PumpShotgun:
      items: { PumpTube: 6, PumpShells: 12 }
    MachineGun:
      name: "Tommy Gun"
      pic-name: TOMMYPIC
      items: { Clip: 20 }
```

| Setting | What it does |
| --- | --- |
| `count` | How many to pick: without it, the class's weapon limit, or one if it has none. Never more than the limit |
| `weapons` | The weapons, in the menu's order. Each can have a `name` and `pic-name`, else its `tag` and `inventory.icon`, and `items` that come with it |

- The picks take the place of the weapons in the class's `player.startitem`. Its other items, and
  weapons that are `weapon.uncounted` (the knife), stay.
- The player gets the same picks after dying, and they're kept in saved games.
- A class only sees the weapons it can use. With no more of them than it picks, there's no menu and
  it gets them all.
- In multiplayer, each player picks in the lobby's Weapons row.
- A demo, and a level started with `--warp`, start with the class's own weapons. The console's
  `loadout` command picks some: `loadout PumpShotgun Pistol`, or `loadout none`.
- The menu is `menudefs/new-loadout.yaml`.

The [Two Weapons Demo](../../examples/mods/two-weapons-demo) is a level built around it.

## See also

- [Actions](../reference/actions) lists every weapon action and its arguments.
- [Actor properties](../reference/actor-properties) lists the `weapon.*` properties.
- [Player classes](./player-classes) covers `weapon.bodysprite`, how other players see the weapon
  in hand.
