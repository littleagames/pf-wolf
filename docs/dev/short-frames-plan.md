# Short (DECORATE-style) state frames — plan

Status (2026-12-13): phases 0–1 done (uncommitted): `PFWolf.Common/Loaders/FrameLine.cs`, the
game loader reads all three short forms; tests `FrameLineTests`, `ShortFramesTests` (every shipped
actordefs file rewritten short resolves identically: 76 files, 1,790 entries). Decisions taken for
now: (A) no think/action on the line, (B) keep each state's style, (C) convert example mods only.
Phase 2 done too (uncommitted): StateFrames reads every form and writes a state in the style it
was read in (`StateSpec.Short`; a short state ends with a `goto` line), new states follow the
class's style (short with no own states), ActorSchema has `frame`, YamlKeyTests checks lines.
Phases 0–2 committed b5a45120. Phase 3 done: actor-states.md leads with the short form,
weapons.md and the first-script / new-weapon tutorials use it, two manual-testing items (ede738ee). Phase 4 done: the example mods' actordefs written short
(233 entries in 25 files, 75 of them bare lines) by a one-off line-based converter that kept the
comments and `next-state` fields and refused any file whose classes wouldn't resolve the same.
multiplayer-pk3 converted too (67 entries in 3 files, the user's call), and then pfwolf-pk3
(1,622 entries in 43 files; the three Planet Strike files with `!remove` checked with those lines
left out of both sides). All the repository's actordefs are short now; StateFramesTests still
writes every shipped state out in full and short to check both.
The actor window's Write states short does a class's own states (bbd37e98).

## Goal

Let an actordefs state entry be written on one line, the way DECORATE writes it:

```yaml
Spawn:
  - TNT1 A -1
```

instead of

```yaml
Spawn:
  - sprite: TNT1
    frames: [A]
    tics-per-frame: -1
```

The long form stays as it is and means the same thing; both can be mixed in one state. Nothing
in pfwolf.pk3 or the example mods has to change (beta policy: mod formats stay compatible).

## Today

Two places read a frame entry, and they have to agree:

| Reader | File | What it does |
|---|---|---|
| Game loader | `PFWolf.Common/Loaders/StateDataNodeDeserializer.cs` | YAML → `ActorStatesData` (scalar = `stop`/`loop`, mapping = `{goto}` or a frame) |
| Editor actor window | `PFWolf.Editor/Editing/StateFrames.cs` | YAML node → `StateSpec`/`FrameSpec` and back (`Write` groups alike frames) |

Also touched: `PFWolf.Common/Definitions/ActorSchema.cs` (F11 Definitions docs/checks),
`Tests/PFWolf.Tests/YamlKeyTests.cs` (`CheckFrame`, the content key scan), and the manual
(`docs/manual/actor-states.md`, `weapons.md`, `tutorials/first-script.md`, `tutorials/new-weapon.md`).
`ActorStateResolver` works from `ActorStatesData` and doesn't change. YAML merging (`!remove`,
`!replace`, `extend`) works on whole states, so it doesn't care what an entry looks like.

Facts from the content (1,916 `tics-per-frame` lines in 70 files):
- every actordefs `sprite:` is 4 characters, and every frame letter is one character, so
  `GARD ABCD 10` can always be split letter by letter;
- think and action names don't follow a prefix rule (105 `think: A_…` / `action: T_…`), so a
  short line can't guess which is which from the name;
- no actordefs file uses the `frame:` typo alias for `frames:` any more.

## The syntax

### 1. A frame line (a scalar in the state list)

```
SPRITE LETTERS TICS [MODIFIER ...]
```

- `SPRITE` — the sprite name (`GARD`). Not forced to 4 characters, as the long form isn't.
- `LETTERS` — one frame per character: `ABCD` is `frames: [A, B, C, D]`.
- `TICS` — `tics-per-frame`: a number, `0` and `-1` as today (decimals rounded as today).
- `MODIFIER` — optional, the same words `modifiers:` takes: `bright`, `lighten(3)`.
  (DECORATE's `Bright` reads the same; case ignored.)

```yaml
Spawn:
  - TNT1 A -1
Death:
  - GARD IJK 15
  - GARD L -1
Fire:
  - MISL A 4 bright
```

### 2. Markers, as DECORATE has them

`stop` and `loop` already work as bare scalars. Add `goto State` as a scalar too, alongside
`{ goto: State }`:

```yaml
Pain:
  - GARD I 10
  - goto Chase
```

A scalar is then: `stop`, `loop`, `goto NAME` (2 words), or a frame line (3+ words with a number
third). Anything else is an error with the file position, as an unknown marker is today.

### 3. A frame line with more on it (a mapping with `frame:`)

Think, action, next-state, light, particles, loop-sound, random-tics and smart-anim have no place
on the line, so the line can be the `frame:` field of a normal entry, the rest beside it:

```yaml
Chase:
  - frame: GARD B 10
    think: T_Chase
  - frame: GARD B 3
  - frame: GARD C 8
    think: T_Chase
Attack:
  - GARD F 20
  - frame: GARD G 20
    action: T_Shoot
  - frame: GARD H 20
    next-state: Chase
```

`frame:` with a single word stays the old typo alias for `frames:` (`frame: A`); with 3+ words it's
a frame line. An entry with both a frame line and `sprite:`/`frames:`/`tics-per-frame:` is an
error (which wins would be a guess). Modifiers on the line and a `modifiers:` list are added
together.

**Decide (A): think/action on the line too?** e.g. `GARD B 10 think=T_Chase` /
`GARD G 20 action=T_Shoot`. Shorter still, but it's a second way to write the same fields, and
`think: T_Chase` (with a space) inside the line would turn the line into a YAML mapping. My
recommendation: leave them to the `frame:` form for now, add later if the mapping form still feels
long.

## Phases

### Phase 0 — one parser in Common

`PFWolf.Common/Loaders/FrameLine.cs`: `FrameLine.TryParse(string text, out FrameLine line, out string error)`
giving sprite, letters, tics (float, as text too for the editor), modifiers; and
`FrameLine.Format(...)` writing one back (the editor needs it). Also `TryParseGoto`. Both readers
use it so they can't drift.

Tests (`FrameLineTests`): `TNT1 A -1`, `GARD ABCD 10`, `MISL A 4 bright lighten(3)`, decimal tics,
extra spaces, case of `Bright`; errors for 1–2 words, a non-number third word, a bad modifier
word (a warning as the long form gives, not an error).

### Phase 1 — the game reads it

`StateDataNodeDeserializer`:
- the scalar branch tries `stop`/`loop`, then `goto NAME`, then a frame line, then fails as now;
- `BuildActorStatesData`: a `frame:` of 3+ words fills Sprite/Frames/TicsPerFrame/Modifiers;
  with `sprite`/`frames`/`ticsperframe` also there it's a `YamlException`.

Tests: for a handful of real classes, the long form and the short form resolve
(`ActorStateResolver`) to identical `ActorStateFrame` lists; a mixed state; `goto Chase` scalar
equals `{ goto: Chase }`; errors carry the line. Demo traces can't move: no content changes.

### Phase 2 — the editor reads and writes it

- `StateFrames.Read`: frame-line scalars, `goto NAME` scalars and `frame:` lines become the same
  `FrameSpec`s as now.
- `StateFrames.Write`: **Decide (B)** how a saved state is written:
  1. always the long form, as now (hand-written short states get expanded on save);
  2. always short where it fits (a bare line, else `frame:` + the rest) — every state the window
     saves changes style;
  3. **(recommended)** keep each state's style: written short if the state as read had any short
     entry, long otherwise. New states the window creates follow a setting, short by default.
- F11 Definitions (`ActorSchema`): document the line and `goto NAME` in the frame record and
  `frame` field text; make sure the checker accepts a scalar list item that is a frame line and
  flags a bad one; autocomplete for the sprite word if cheap (hint: `FieldHint.Sprite`).
- `YamlKeyTests.CheckFrame`: check frame lines with `FrameLine.TryParse` and `frame:` lines too.
- Round-trip tests in `StateFramesTests` for both styles and mixed states; the actor window
  preview plays a short-form class (snapshot recipe from actor-editor-plan).

### Phase 3 — docs

- `docs/manual/actor-states.md`: lead with the short form, show the long form as what it stands for,
  and the `frame:` form for thinks and actions.
- actordefs reference (from `ActorSchema`), `weapons.md`, the two tutorials: switch examples to
  the short form where it reads better.
- `docs/dev/manual-testing.md`: "(never tried)" items — a mod with short states loads and plays;
  the actor window opens, edits and saves a short-form class without changing its style.

### Phase 4 (optional) — convert content

**Decide (C):** convert the example mods and/or pfwolf.pk3 actordefs to the short form? A script can
do it mechanically (and a test can prove every class resolves identically before and after), but
it's a big diff (70 files) and it moves the comments that name id's C states. My recommendation:
convert the example mods (they're what modders copy) and leave pfwolf.pk3 as it is, at least
during the beta. An editor "Write states short" command on the actor window would let modders do
their own.

## Risks / notes

- `#` starts a YAML comment after a space, so a frame letter `#` can't follow a space unquoted
  (no sprite uses one). Letters after the sprite never start a scalar, so `[`/`{` aren't an issue.
- A line has to stay a plain scalar: `GARD A 10: x` is a mapping. The error for a mapping whose
  key looks like a frame line should say so.
