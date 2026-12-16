---
title: Actor states
order: 3
---

# Actor states

Everything that moves or animates is an actor, and an actor's `states` say what it looks like and
what it does, frame by frame: a guard standing, chasing and dying, a lamp flickering, a rocket's
smoke, the weapon in the player's hand. This page is how the engine plays them. The
[actordefs reference](../reference/actordefs) lists each field, and
[Actions](../reference/actions) what a frame can do.

## States and frames

A state is a name and a list of entries. Each entry is one or more frames of a sprite, written on
one line as the sprite, its frame letters and how many tics each shows, as DECORATE writes them:

```yaml
Guard:
  states:
    Attack:
      - GARD F 20
      - frame: GARD G 20
        action: T_Shoot
      - GARD H 20
      - goto Chase
```

That's Wolfenstein 3D's guard shooting: he raises his gun, fires as `G` ends, and lowers it before
going back to chasing. `GARD ABC 10` would be three frames, one after the other, each for 10 tics.
Its modifiers, `bright` and `lighten(level)`, go after the tics (`MISL A 4 bright`).

A frame that does more than show (a think, an action, a light...) has the line as its `frame:`,
with the rest beside it, as `G` has its action above. The same entries can also be written out in
full, with `sprite`, `frames` and `tics-per-frame`, and both can be mixed in one state:

```yaml
    Attack:
      - { sprite: GARD, frames: [F], tics-per-frame: 20 }
      - { sprite: GARD, frames: [G], tics-per-frame: 20, action: T_Shoot }
      - { sprite: GARD, frames: [H], tics-per-frame: 20, next-state: Chase }
```

Each entry's think and action go with every one of its frames. A frame shows the sprite with its letter and a view: `GARDA1` to `GARDA8` for an actor
seen from 8 sides, or `GARDA0` for one that looks the same from all of them. A view a frame
doesn't have shows its `0` picture, if it has one. A thing that stands still (a decoration, a
parked vehicle) with views shows the side it's seen from, by the way the map faces it (its
mapdefs `angles`). With `angles: -1` it shows its front to everyone.

One sprite file can give two views, the second mirrored: `sprites/GARDA2A8.png` is `GARDA2` as
it's drawn and `GARDA8` turned left to right. An actor that's the same from both sides needs 5
pictures a frame instead of 8: `GARDA1`, `GARDA2A8`, `GARDA3A7`, `GARDA4A6` and `GARDA5`. The two
can be different frames (`GARDB2D8`), and the sprite's offset is mirrored too. A view with a file
of its own beside it (`GARDA8.png`) shows that instead. Anything held in one hand changes hands in
the mirrored view, so a lopsided actor still wants all 8.

Every actor starts on its `Spawn` state (a patrolling guard on `Path`). What sends it to its other
states depends on what it is: an enemy's `Chase` once it's after the player, `Attack` when it
shoots, `Pain` when it's hurt and `Death` when it dies (`BackPain` and `BackDeath`, when it has them,
when that's from behind: see below); a weapon's `Fire` on a press of fire. [Built-in classes](./built-in-classes), [Weapon states](./weapons)
and [Player classes](./player-classes) say which states each kind of actor has.

### Hit from behind

An enemy with a `BackPain` state flinches into it, in place of `Pain`, when whoever hurt it stands
behind it; one with a `BackDeath` state dies into it when it's killed from behind. A flamethrower
trooper whose tank goes up when he's shot in the back has a `BackDeath` that explodes
(`A_Explode`). Behind means within `back.angle` degrees (60 when left out) either side of straight
behind the way it faces, measured to whoever dealt the blow: the player, or whoever fired the
missile or threw the grenade. A blow's damage type with a `Death.<Type>` state of its own still
comes first, so a knife's `Death.Backstab` can stay quiet.

## Time

The game runs at 70 tics a second, and a frame's tics (the number on its line, or
`tics-per-frame`) are how many it shows for, rounded to a whole number. Two numbers mean something else:

- **0** ends the frame the moment it's entered. Its action runs and the actor goes straight on, so
  a 0-tic frame is a way to run an action between two others without being seen.
- **-1** holds the frame for good: a decoration, or the guard's corpse at the end of his
  `Death`. The actor stays on it until something else (a hit, a script) moves it on.

## Think and action

A frame can name two things to call:

- its **think** is called every tic the frame shows. `T_Chase` and `T_Path` are thinks: an enemy
  walks a little each tic.
- its **action** is called once, as the frame ends, before the next frame shows. The guard's
  `T_Shoot` fires as his `G` frame ends, after the player has seen the gun raised for 20 tics.

So an action on a 1-tic frame that loops runs every tic, and an action on a -1 frame never runs,
as the frame never ends. To do something as an actor arrives somewhere, put the action on a 0-tic
frame first.

An action can send the actor to another state (`A_Jump`, `A_ReFire`, a script's
`self:jump("Fire")`). That happens once the action is done: the actor goes to the first frame of
that state rather than the next frame of this one. A few of the enemies' own actions change state
the way id's games did instead: the actor carries on from that state's second frame, which shows
for both frames' tics. After `A_Relaunch`, the state it goes to starts that way, its first frame
never seen.

## How a state ends

After its last frame, a state loops back to its own first frame, as a flickering lamp does,
unless it ends with an entry saying otherwise:

- `goto Chase` (or `{ goto: Chase }`) goes on to that state;
- `stop` stays on the last frame (give it -1 tics, or its action runs again each time round);
- `loop` goes back to the state's first frame, as leaving it out does.

```yaml
    Pain:
      - GARD I 10
      - goto Chase
```

The last frame entry can say it with `next-state` instead, as the long form usually does:

```yaml
    Pain:
      - { sprite: GARD, frames: [I], tics-per-frame: 10, next-state: Chase }
```

Only the state's last entry ends it. A `next-state` on an entry before the last is never
reached, since the next entry's frames follow, and the game warns about it as it loads.

The editor's actor window saves a state the way it was written: a state with any one-line entries
in one-line entries (ending with a `goto` line), any other in full. A new state it adds is written
like the class's others.

## Inherited states

A class with a `parent` has its parent's states, and a state it gives replaces the parent's of
that name whole: there's no changing one frame of it. A mod's actordefs are laid over the game's
classes the same way, state by state, so a mod can give the guard a new `Pain` and keep everything
else he does.

A state's frames are its own, sprites and all, so a class built on another and drawn with other
sprites needs its own copy of every state it shows. The [Holster Demo](../../examples/mods/holster-demo)
does that for the blue weapons, built on Wolfenstein 3D's.
