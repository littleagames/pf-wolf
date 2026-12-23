---
title: Doors, keys and tags
order: 8
---

# Doors, keys and tags

In this tutorial you give [your first level](./first-level) something to work out. The elevator
needs the gold key, the key is behind a door with no handle, and a lever in the start room opens
that door. Then you hide some treasure behind a wall that pushes.

Carry on in the `castle-keep` mod, with its MAP61 open in the editor.

## 1. Lock the elevator

Wolfenstein 3D has locked doors ready to use. On the *Walls, doors and floors* plane, paint **92
Door, vertical, GoldKey** over the door at `16, 8`.

That's all a locked door takes: it opens for a player carrying a `GoldKey`. 93 is the same door in a
wall that runs across, and 94 and 95 take the silver key.

## 2. A room for the key

With the Rectangle tool and **Area 4 (111)**, drag from `10, 1` to `13, 2`: a closet north of the
hall, with one row of stone left between them. On the *Things* plane, put a **GoldKey** at `12, 1`.

## 3. A door only a switch opens

The closet's door is a new kind, so it needs a definition. A door is a number on the map, and
mapdefs say what each number is. Make a folder `mapdefs` in the mod, and in it `castle-keep.yaml`:

```yaml
doors:
  '80':
    open-sound: doors/open
    close-sound: doors/close
    North: DOOR1_1
    South: DOOR1_1
    East: SLOT1_2
    West: SLOT1_2
    lock: SilverKey
    lock-message: "It won't budge. Something else must open it."
```

Door 80 is Wolfenstein 3D's horizontal door, 91, with two lines added. North and South are its
faces, East and West the slots it slides in. The trick is `lock: SilverKey`: the level has no silver
key, so nobody can open it by hand, but a switch opens a door whatever its lock. `lock-message` is
what the player sees when they try.

Add the lever to the same file:

```yaml
walls:
  '50':
    North: ELEV1_2
    South: ELEV1_2
    East: ELEV1_2
    West: ELEV1_2
    switch:
      to: 51
      sound: switches/elevbutn
      actions:
        - A_OpenDoor("hold")
  '51': ELEV2_2
```

Wall 50 is a lever, down. Using it turns it into wall 51, the same lever up, and runs
[`A_OpenDoor`](../../reference/actions#a-opendoor); `"hold"` keeps the door open. Wall 51 has no
switch of its own, so the lever works once. [Your first switch](./first-switch) goes through these
fields one by one.

Messages over the view are off in Wolfenstein 3D unless the player turns them on, so turn them on
for your mod. Add to its `game-info.yaml`, above or below `maps:`:

```yaml
setting-defaults:
  messages: true
```

## 4. Put them on the map

The editor read the mod before you wrote that file. Save the level (Ctrl+S), then load the game
again (*File → Load the game*) and open MAP61. The palette now has wall 50 and door 80.

Paint door **80** at `11, 3`, in the stone between the hall and the closet, and wall **50** at
`1, 8`, in the start room's west wall, behind the player.

## 5. Tie them together with a tag

How does the lever know which door to open? By its **tag**: a number on a plane of its own. A
switch acts on whatever shares its tile's tag.

Set **Edit** to *Tags*, type `1` as the value, and paint it on two tiles: the lever at `1, 8` and
the door at `11, 3`.

One lever can work any number of doors and walls, all with its tag, and each lever on a level can
have a tag of its own. **Next unused** gives you a number nothing has yet.

Press F7. The check catches a tag slip: a switch without a tag, or with one that nothing else has.

## 6. A secret

A secret room is a room with no door, and a wall that pushes. Back on the walls plane, drag
**Area 2 (109)** from `10, 14` to `14, 17`, south of the hall. It has the hall's own area on
purpose: a pushwall doesn't join areas the way a door does.

On the *Things* plane:

- **A_PushWall, secret (98)** at `12, 13`, *on* the wall between the hall and the new room. That's
  the wall that moves.
- **ChestOfJewels** at `10, 16`, and an **ExtraLife** at `14, 16`.

A pushwall slides two tiles away from the player, so leave it at least that much floor behind. This
one ends up at `12, 15`, inside the room, with space to walk round it. Nothing on the wall shows
where it is. A hint is fair: another wall texture, or a lamp in front of it.

## 7. Play it

F5. Try the elevator door first, and the closet: each tells you why it won't open. Then turn round
and use the lever behind the start, go and get the key, and leave. Push the hall's south wall
opposite the closet door, one tile to its east, for the secret. The level-end screen counts it.

In the console, [`doors`](../../reference/console#doors) lists every door and what it needs, and
with cheats on `give GoldKey` hands you the key.

## Where next

- [Your own episode](./your-own-episode) puts a second level after this one, and an episode on the
  menu.
- The [Key Demo](../../../examples/mods/key-demo) makes keys of its own, and doors that need two of
  them, any two, or all four.
- The [Switch Demo](../../../examples/mods/switch-demo) has nine more things a switch can do, and
  the [Secrets Demo](../../../examples/mods/secrets-demo) more ways to hide something.
