---
title: Built-in classes
order: 5
---

# Built-in classes

Every game starts from the actor classes in pfwolf.pk3's `actordefs/native.yaml`. Each one stands
for something the engine does in code, so a class of your own does that by having it as a
`parent` (or a parent's parent). Their properties are in the
[actor properties reference](../reference/actor-properties).

## Items

| Class | What it is |
| --- | --- |
| `Inventory` | Anything the player picks up. Every item class below descends from it. |
| `CustomInventory` | An item with nothing built in: what it does is its properties (`inventory.use`, say). Picked up, it's held (up to its `inventory.maxamount`, and always taken off the floor) unless its class has a `Pickup` state, whose actions are then all it does. |
| `Ammo` | Ammunition, kept from level to level. |
| `Health` | Heals as it's picked up, rather than being held. |
| `Key` | Opens the doors and switches that name it as their lock, and is lost at a level change. |
| `ScoreItem` | Treasure: points, counted in the level's treasure ratio. |
| `Weapon` | A weapon, with its `weapon.*` properties. |
| `WeaponGiver` | Hands out other weapons (`weapongiver.weapon`, a list or one; its ammo goes with the first). |
| `BasicArmor` | Armor, put on as it's picked up rather than held. |
| `BackpackItem` | A backpack. |
| `Powerup` | A timed power-up. |

Any item can be kept from some player classes: `inventory.restrictedto` lists the only classes
that pick it up, and `inventory.forbiddento` the ones that don't.

**Armor** works as Doom's does. The player has armor points, and each hit takes
`armor.savepercent` of its damage off them instead of health until they run out. An armor is only
picked up when the player has fewer points than its `armor.saveamount`, and it replaces their
armor outright, points and percentage. With `armor.maxsaveamount` it's a bonus instead: it adds
its points, up to that many, and keeps the armor the player has (or gives its own percentage when
they have none). The player class's `player.maxarmor` caps them all. None of Wolf3D's items are
armor: its `Armor` is the suit of armor decoration.

**A backpack** (End of Destiny's) is held from when it's picked up until a death or a new game.
While it's held, each item type's cap is its `ammo.backpackmaxamount` where it has one. Picking
it up gives each type its `ammo.backpackamount`; another one only gives that.

**A power-up** (End of Destiny's god mode and Knife Fury) is held as the tics it has left, and
each one picked up adds its `powerup.duration`. While it runs it can make the player unhurt, put a
weapon in their hand that kills with every blow, show its own face on the status bar, count down
on screen, keep the screen lit, and play a sound when it's over. A death ends it, and so does a
level change, as `Powerup` keeps none from level to level (`inventory.interhubamount: 0`).

A power-up can also:

- **cut the damage taken**: `powerup.damagefactor: 0.5` takes half of every hit, after armor's
  share. Two running multiply.
- **leave something behind** as it runs out: `powerup.endgive` gives an item (its
  `inventory.amount` of it), and `powerup.endhealth` adds health, or takes it off when it's below 0
  (never down to below 1). A Morphine shot that leaves the player woozy is a `powerup.endhealth: -10`.
- **see in the dark**: `powerup.nightvision: true` draws the view as through night-vision goggles.
  Nothing is darkened by the level's shading, its light zones or its fog, and every color becomes a
  brighter shade of `powerup.viewtint` (green, `#40FF40`, when left out). Only the player holding it
  sees it so.
- **slow time**: `powerup.timescale: 0.5` runs everything but the players at half speed while it
  lasts: enemies, their shots and every other actor, and the level's clock (a `time-limit`, and the
  walls' and floors' animations). The players, their weapons and the power-ups' own timers keep to
  real time. With more than one running, or more than one player holding one, the slowest counts.
  Demos and games with others play it the same on every machine.

```yaml
Morphine:
  parent: Powerup
  properties:
    powerup.duration: 1400          # 20 seconds
    powerup.damagefactor: 0.5
    powerup.endhealth: -10
NightEyes:
  parent: Powerup
  properties:
    powerup.duration: 3150          # 45 seconds
    powerup.nightvision: true
Focus:
  parent: Powerup
  properties:
    powerup.duration: 560           # 8 seconds
    powerup.timescale: 0.5
```

## Enemies

| Class | What it is |
| --- | --- |
| `Monster` | An actor that moves, sees, fights and dies. |
| `BlakeMonster` | Blake Stone's and Planet Strike's enemies and machines: a `Monster` with their ways of chasing, shooting, running, being wounded and being talked to. |

They add no properties of their own; the class is what they bring. An enemy's thinks and actions
(`T_Chase`, `T_Shoot`, `A_FireProjectile`...) only run on an actor that has the class they need
as an ancestor, and the [actions reference](../reference/actions) says which that is. On any
other actor they're skipped, with a warning.

## Effects

| Class | What it is |
| --- | --- |
| `ParticleEmitter` | An unseen spot that throws out particles: a class of your own on it lists its `particles.yaml` emitters in its `particles` property and gets a mapdefs thing id. A switch with its tile's tag starts and stops them (`A_StartEmitter`, `A_StopEmitter`). |

Any class can have `particles`, not only these: a torch's sparks, a rocket's smoke trail.
