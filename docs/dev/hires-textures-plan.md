# High-resolution wall textures, flats and sprites

A 128x128 (or 256x256) texture in a pack's `textures/` or `flats/` should draw as a sharper
one-story wall, not as a squeezed two-story one. Sprites and wall sprites likewise
([Sprites](#sprites), below).

Status (on `feature/hires-textures`): walls and flats, all phases done (2026-12-13). Sprites:
all phases done (S0-S3, 2026-12-13), and an F11 Sprite scales tab after.

## What happens today

The renderer works in 64 texels a tile, both across a face and up it
(`GameConstants.TextureShift = 6`):

- **Across: only 64 columns.** The trace keeps the hit point to 6 bits:
  `(intercept >> Fixed2TexShift) & TextureMask` is the column 0 to 63, times 64 (WallHits,
  doors, diagonals, lintels). `WallPosts.TextureColumn` scales that to the texture's width, so a
  128-wide texture shows columns 0, 2, 4 … 126 and drops the rest.
- **Up: 64 texels a story.** `DrawPost` steps `t` in 64ths of a story; a texture's height is its
  stories (`TextureAsset`: "a taller one spans a story per 64 pixels"). So 128 tall means two
  stories, a tall wall. On a one-story wall only the bottom 64 rows show.
- **Flats: 64 x 64 samples.** `DrawFlats` (SkyAndFlats) and `DrawUnderside` take `u`, `v` as
  0 to 63 from the floor point and scale them to the flat's size, so a 128x128 flat shows every
  other texel both ways.

`TextureShift` can't just go to 7: it's also the unit of stories, eye height (`EyeDefault`),
`ViewEyeZ`, `ZBase`, scroller speeds and `MinDist`, and changing it would move gameplay.

## The idea

Keep 64 as the unit of the world (a story is 64 units, as now) and only make texture lookups
finer:

1. **Columns from the finer intercept.** Keep 12 bits of the hit point (4,096 places across
   a tile) where the trace now keeps 6, and pick the column with `ofs * Width >> 12`. Any
   width works, power of two or not.
2. **Texels per story, per texture.** `TextureAsset.StoryTexels`: how many of its rows make one
   story. The renderer steps up the wall in fine units and turns that into a row with
   `StoryTexels`.
3. **Flats from finer floor points.** Same 12 bits for `u` and `v`.

### Which textures are high resolution

A texture's width always spans one tile. **Decided (2026-12-11): square texels.** A texture
wider than 64 has as many texels per story as it is wide:

| Size | StoryTexels | Draws as |
|---|---|---|
| 64x64 (VSWAP, most pk3s) | 64 | one story, as now |
| 64x128, 64x192 (tall walls) | 64 | two, three stories, as now |
| 128x128 | 128 | one story, twice as sharp |
| 128x256 | 128 | two stories, twice as sharp |
| 256x256 | 256 | one story, four times as sharp |
| 32x64 and narrower | 64 | as now (not made lower-res) |

No file format changes and no YAML. Every texture now in the repo is 64 wide (795 64x64, 55
64x128, 22 64x192 under `examples/` and `PFWolf/`), so nothing shipped changes. A third-party
mod with a wide texture would change from "squeezed two-story" to "sharp one-story". Today
that texture drops half its columns, so nobody can be relying on how it looks.

Not chosen: an explicit scale, ECWolf's `XScale`/`YScale`, as a `texturedefs/` YAML keyed by
texture name with `scale: 2`. It would cover non-square texels (a 128x128 wall meant as two
stories, half as tall per texel), but every high-res texture would need an entry. It can
still be added later as an override on top of the rule if someone needs it.

### Exactness for 64-texel textures

Stock levels must draw exactly as now (pixel-identical screenshots). Nothing here touches
gameplay, so `demotest` can't move, but check it anyway.

- Columns: the new 12-bit `ofs` is the old one plus 6 low bits. `ofs >> 6` is the old column,
  and a flip `4095 - ofs` gives `63 - (ofs >> 6)` as `TextureMask - ofs` did.
- Rows: step `t` in 256ths of a story (scale 4, the largest) and take the row as
  `t * StoryTexels >> 8`. For 64 that's `t >> 2`, and floor(floor(4a) / 4) = floor(a), so the
  rows are the same as stepping in 64ths. `DrawPost`'s "matches the old ScalePost exactly"
  stays true.

## Where 64 is assumed (what changes)

**Trace and columns** (`ofs`):
- `WallHits`: `HitVertWall`, `HitHorizWall`, `HitVertDoor`, `HitHorizDoor`, `HitDiagWall`,
  `FlipColumn`: `& TextureMask` becomes `& FineMask` (0xFFF), flips `FineMask - ofs`.
- `WallPosts.TextureColumn` (`ofs * Width >> 12`), `LintelColumn`, the arch `ofs` around
  WallPosts.cs:273.
- `Scrollers.Column`: subtract `WallColumn << 6` from the fine `ofs` so the fine bits survive.
  Scroll speeds stay in 64ths of a tile.
- `GameConstants`: add `TexFineBits = 12`, `FineMask`, and `Fixed2FineShift = 4`. Leave
  `TextureShift`, `TextureSize` and `TextureMask` alone; the world still uses them.

**Rows** (`StoryTexels`):
- `DrawPost`, `SeeThroughPosts`, `DrawPatch`: step `t` in 256ths of a story. The lower and
  upper textures can have different `StoryTexels`, so take each one's row from the shared `t`.
  The player's story test `t < 64` becomes `t < 256`. Scale `ZBase` and `scrollrow` the same
  way.
- `DrawPatch`'s story count `(height + 63) / 64` uses the patch's `StoryTexels`.
- `DrawUnderside` (wall texture laid flat): `height - 64 + v` becomes
  `height - StoryTexels + v * StoryTexels >> 12`.
- `TextureAsset.BottomStory` (automap, text pictures): the bottom `StoryTexels` rows, scaled
  to 64x64.

**Flats**:
- `SkyAndFlats.DrawFlats`: fine `u`, `v`. The 64x64 fast path (`square`) takes `u >> 6`,
  `v >> 6` as now. `FlatTexel`: `u * Width >> 12`, `v * Height >> 12`.
- `WallPosts.DrawUnderside` (flats laid as caps), the same.

**Editor**:
- `LevelMesh.TextureStories`: `Height / StoryTexels`, not `/ StorySize`. The GPU already samples
  every texel across.
- `ArtBrowserViewModel` "tall" check (`Height > StorySize`): against `StoryTexels`.
- The editor's art browser shows "128 texels a story" next to the size.

Not changed: sprites, wall sprites, the sky, VSWAP and Blake Stone data (all 64), the map
grid, movement, collision, eye height.

## Phases

0. **Fine columns.** GameConstants, WallHits, `TextureColumn`, lintels, scrollers, see-through
   posts, patches. Check: build, all tests (update any that assert `ofs` as a multiple of 64),
   `demotest` identical, headless screenshots of E1M1, a tall-walls-demo level, a scroller
   (switch-demo) and patch-demo identical before and after. A 128x128 texture now shows all
   its columns but is still two stories.
   *Done 2026-12-11.* `GameConstants.FineBits/FineSize/FineMask`; the trace's `ofs` is 0 to
   4,095. 63 headless shots (E1M1 and tall-walls, patch, switch, grate-doors, architecture and
   skies demos, 9 angles each) match the old build's in the 3D view; the only differences, BJ's
   face and a scrolling flat, differ between two runs of the same build too. A 128x64 texture
   of 1-pixel stripes shows both colors (before, only the even columns).
1. **Texels per story.** `TextureAsset.StoryTexels` (square-texel rule), `DrawPost`,
   `SeeThroughPosts`, `DrawPatch`, `DrawUnderside`, `BottomStory`. Unit tests: a 128x128
   texture is one story, every texel row and column hit at close range; 64x128 is still two
   stories; mixed lower and upper scales on one post. Screenshots identical as in phase 0.
   *Done 2026-12-11.* `GameConstants.StoryFine` (256ths of a story) and `WallPosts.TexelRow`;
   `DrawPost`, `DrawPatch`, `SeeThroughPosts`, `DrawUnderside` (wall textures laid flat) and
   `BottomStory` use `StoryTexels`. A texture shorter than its `StoryTexels` (128x64) is part
   of a story and repeats up it. The same 63 shots match the old build's. Pixel tests in
   WallPostDrawingTests. `DrawPost` also no longer leaves its first row black when the trace
   starts exactly one step under the floor (its "nothing cached yet" mark was -1, a real step).
2. **Flats.** Fine `u`, `v` in `DrawFlats`, `FlatTexel`, caps. Tests in SkyAndFlatsTests
   with a 128x128 flat. `perf` on a flats-heavy level (flats-performance timings) to check the
   fast path didn't slow.
   *Done 2026-12-12.* `SkyAndFlats.FlatFine` (0 to 4,095 across a tile) and `FlatTexel` take
   the fine spot; the 64x64 fast path indexes `(u & TextureMask) | (v >> 6)`, the same texel.
   `DrawUnderside` caps too. A 128 flat of doubled 64 texels draws exactly as the 64 one
   (SkyAndFlatsTests). E1M1 at 1920x1080 with `flats GSTONEA1 WOOD1` on every tile is
   pixel-identical to the phase 1 build (BJ's face aside), and Flats in `perf` (Release) is
   unchanged: 2.37, 2.39, 2.34, 2.31 ms before; 2.52, 2.23, 2.44, 2.29 ms after.
3. **Editor, example, docs.** `LevelMesh.TextureStories`, art browser. A `hires-demo` example
   mod, generated by a PowerShell script as tall-walls-demo is: 64, 128 and 256 versions of
   one fine-detail pattern side by side, a 128x256 tall wall, a 128 door, patch and flat.
   Document in `docs/manual/getting-started.md` (pictures) and `editor/art.md`, add "(never
   tried)" items to `docs/dev/manual-testing.md`.
   *Done 2026-12-13.* `LevelMesh.TextureStories` is `Height / StoryTexels`, no longer at least
   1, so a picture shorter than a story repeats up a wall and a short patch covers part of its
   story, as in the game (a wall texture laid flat still shows whole); LevelMeshTests. The art
   browser says how many stories tall a texture is against its `StoryTexels`, and "128 texels a
   story (2× sharper)" for a wider one; the Add dialog's notes give the sizes. `hires-demo`
   (`examples/tools/make-hires-demo.ps1`): a 2-story gallery with brick 64|128, an emblem
   64|256, stained-glass windows 64x128|128x256, marble floors 64|128|256, a 128 runner, coffered
   ceilings 64|128 and a 128 door, each with a plaque giving its size; walls 210-215, door 84,
   flats 50-53. No patch in it (WallPostDrawingTests covers a 128 patch). Checked by headless
   screenshots of every bay. Its chandeliers were taken out: the stock CHAN sprite's faint bottom
   row showed as a grey bar on the red runner (stock E1M1 has the same bar, on grey).

## Open questions

1. ~~Square-texel rule or explicit scale?~~ Decided 2026-12-11: the square-texel rule.
2. ~~**When?**~~ Decided 2026-12-13: it goes in the beta, as one of the few features the user
   allows before 1.0 (merged into main). Was: this is a new feature and changes how wide textures draw, so it's outside the
   0.9.x beta policy (no new features; mod formats compatible). Build it on a feature branch
   for after the beta, or count the wide-texture change as a fix.
3. **Largest scale.** 256 texels per story (scale 4) fits 256ths of a story for `t`. Bigger
   would need finer stepping. Warn and draw at 256 per story above that?
4. **Sprites.** High-res sprites (`SpriteScaler`, wall sprites) are a separate change: they
   scale by their own size against 64 units. Plan them apart if wanted.

## Sprites

### What happens today

A sprite is drawn at one texel per 64th of a tile whatever its size: `SpriteScaler.ScaleShape`
steps `fracstep = height / 32` per texel across and down, and its origin (grAb offset, else
32, 64) is in texels. So a 128x128 sprite is a thing twice as big, not a sharper one. Every
sprite in the repo is 64x64 (1,442 of them, and one 32x32), but imported ECWolf/ZDoom art can
have bigger sprites meant to be drawn big, so the walls' width rule can't be used.

The same texel size is assumed by: `SimpleScaleShape` (the weapon in hand, times game-info
`weapon-scale`), `WallSpriteDrawing` (rows down a panel; columns are already stretched across
it), particles' sprite shapes (`Particles`, `type.Scale` times texels), the automap's sprite
marks (`AutomapDrawing.FindAutomapSprite`, trimmed), Blake's presenter shapes
(`TextPresenter`, "drawn 64x64"), and in the editor the 3D view's thing quads and their lift
(`LevelMesh` lines ~522/554/1113), the demo overlay (`DemoOverlay`: "a sprite's 64x64 cell
fills a tile") and the art and actor browsers. Collision and hit boxes don't use sprite size.

### Decision

**Per-sprite YAML** (user's call, 2026-12-13): a sprite says how many of its texels make one
of the game's (a 64th of a tile). Nothing else changes for a sprite it doesn't list.

```yaml
# spritedefs/spritedefs.yaml (or spritedefs/{pack}/*.yaml for one game pack's sprites)
scales:
  GARD: 2        # every frame of the GARD sprite (its 4-letter name): 128x128 drawn as 64x64
  CHANA0: 4      # one frame: 256x256 drawn as 64x64
```

- A frame's own name wins over its sprite's 4-letter name. Any number above 0 (1.5 for 96x96
  art); 1 is today's.
- Loaded like graphicdefs: `spritedefs/*.yaml` every pack's, `spritedefs/{pack}/` one pack's,
  a mod's merging in key by key, `NAME: !remove`.
- A sprite's grAb offset is in its own pixels, so a standing 128x128 one at scale 2 has
  64, 128. One with no offset stands on `(32, 64) * scale`.
- `SpriteAsset.Scale` (default 1) is stamped on the asset when it's found, so drawing code
  reads it off the sprite with no lookup per frame.

### Code changes

- **Common**: `SpriteAsset.Scale` and `SpriteAsset.Origin` for no offset scaled;
  `SpriteDefinitionsAsset` and its loader (PfWolfPk3Loader folders, mod folders,
  YamlTree merge); AssetManager stamps the scale (cached per name, as graphicdefs crops are).
- **Game**: `ScaleShape`, `SimpleScaleShape` and `WallSpriteDrawing` step `height / (32 *
  scale)` and take the origin in tile texels (`origin / scale`); particles divide their size by
  it; the automap mark and the presenter draw at `size / scale`.
- **Editor**: `LevelMesh` thing quads `Width / (64 * scale)` and their lift, `DemoOverlay`,
  the art browser's details ("scale 2: drawn as 64 x 64") and offset tool (in the sprite's own
  pixels), the actor browser's previews at the drawn size; the Definitions window (F11) lists
  spritedefs.

### Phases

S0. **spritedefs.** `SpriteDefinitionsAsset`, loading and merging, `SpriteAsset.Scale`
    stamped on Find, frame name over sprite name. Unit tests (merge, !remove, per-pack, a frame
    over its sprite, a bad value warned and ignored).
    *Done 2026-12-13.* `SpriteDefinitionsAsset` (scales kept as written, parsed when stamped);
    PfWolfPk3Loader loads `spritedefs/` (mergeLevels 2, so a mod merges scale by scale; a mod's
    subfolder is warned about and left out). `AssetManager.BuildSpriteScales` runs after the
    crops, once at load rather than on each Find: it stamps `Scale` on every listed sprite and
    keeps `SpriteScales` and `SpriteScaleProblems` (not a number above 0; a name no sprite has)
    for the editor. `SpriteAsset.Origin` scales the default (32, 64). animdefs can't animate
    sprites (only textures and pictures), so there's nothing there to scale. SpriteScaleTests.
    Nothing draws by the scale yet.
S1. **Drawing in the game.** Sprites, weapons, wall sprites, particles, automap, presenter.
    Pixel tests: a 128 sprite of doubled texels at scale 2 draws exactly as its 64 one (as
    SkyAndFlatsTests does for flats); stock shots identical (scratchpad shots.ps1);
    `demotest` identical.
    *Done 2026-12-13.* SpriteScaler's `FracStep(half, scale)`, and `TexelsToPixels` and
    `RaisedTop` with a scale (the origin is in the sprite's own pixels; Z stays in texels);
    ScaleShape (things), SimpleScaleShape (the weapon) and wall sprites' rows step by it.
    Particles divide their size by it. The presenter draws a scaled sprite at the game's size
    (`TextPresenter.ShrunkSprite`, every scale-th pixel). The automap needed nothing: it fits
    a sprite's visible part to a tile whatever its size. Scale 1 takes the old arithmetic, so
    stock is bit for bit the same: shots.ps1 with and without S1 identical but for the status
    bar face (which differs run to run anyway). demotest wasn't run: nothing S1 changed is
    simulation. HiResSpriteDrawingTests: things (raised, lowered, offset, near, at the edge),
    the weapon and a wall sprite column at scales 2 and 4 draw exactly as the 64 sprite they
    were blown up from.
S2. **Editor.** 3D view things, demo overlay, art and actor browsers, F11.
    *Done 2026-12-13.* LevelMesh sizes and lifts things and wall sprites by `Stories(sprite,
    pixels)` (64 times the scale to a story). The demo overlay shrinks a scaled sprite to its
    tile. The art browser's details give the scale, its spritedefs entry and the size it's
    drawn, or the entry's problem; the New picture note mentions spritedefs. The actor
    browser's preview is the size the game draws it, its picture line giving the scale. The 2D
    map, the pickers and thumbnails fit any sprite to a tile, so they needed nothing.
    spritedefs in the editor's YAML handling (YamlFileTypes: "sprite scales", mod paths, a
    check that each scale is a number above 0) and a DocGen reference page (YamlKeyTests
    checks files against it). **Left out:** a Definitions (F11) tab of its own. F11's tabs
    list a file's top-level keys as entries of fields; spritedefs' entries are single numbers
    under `scales:`, so it would want a new kind of tab. (Added after S3: below.) EditorHiResSpriteTests: E1M1's guards blown up 2x at scale 2 stand in the
    3D view exactly as the stock ones do. Not looked at by hand in the editor yet.
S3. **Example and docs.** hires-demo gets a sharp decoration, a pickup and a wall sprite
    beside their 64 versions (generated, with plaques), a scaled weapon maybe; manual pages
    (art.md picture sizes, a spritedefs reference), manual-testing "(never tried)" items.
    *Done 2026-12-13.* make-hires-demo.ps1 paints the sprites from one design in 64ths of a
    tile (`Save-HiresSprite`, `$null` for see-through; plaques placed by `Add-Plaque`'s new
    position): a vase on a plinth (HRVA 64, HRVB 256 at 4), a chalice (HRCA 64, HRCB 128 at 2,
    `parent: Chalice`) and a banner wall sprite (HRBA 64, HRBB 128 at 2; PASSABLE, TWOSIDED,
    angles 270). The level gains a fourth bay by the start (things 970-975; the start moves 6
    tiles south). Headless shots: each pair the same size, the sharp ones with the beads, wave
    and pearls the 64s can't show; both chalices picked up (1,000 points). The generator's
    other pictures came out byte for byte the same. EditorHiResSpriteTests checks the demo's
    3D-view mesh. Docs: art.md (Picture sizes: scales), combining-files.md, getting-started.md,
    tutorials index, examples README, manual-testing. No scaled weapon: the demo has no
    weapon of its own, and the weapon goes through the same SimpleScaleShape the pixel tests
    cover.

**F11 Sprite scales tab** (after S3, 2026-12-13; what S2 left out). `DefinitionKind.SpriteScales`
lists each scale on its own, keyed `[scales, NAME]` as a mapdefs entry is `[table, id]`; its
field is one Number (`DefinitionSchemas.SpriteScale`). Merged as the loader does: pfwolf.pk3's
files two keys down, a mod's all the way, the pack's scales over the shared ones scale by scale.
The list shows "×4, 1 frame" with the first frame's picture (⚠ when the game left it out); the
description says which frames it scales, as `EntryFor` matches them, or the game's problem with
it. New… asks for a sprite's 4 letters or a frame's name (a sprite must have it, and it must have
no scale yet) and starts at 2. A new scale goes in the mod's file that has `scales:`, else
`spritedefs/spritedefs.yaml`. Saving refuses a scale that isn't a number above 0
(`DefinitionKinds.CheckScale`), and so does the YAML check, but a mod's file with one still reads
as the game reads it (the one scale left out, with a warning). Tests: SpriteScaleDefinitionsEditorTests,
and two GameData tests in EditorHiResSpriteTests (the tab on the Hi-Res Demo; a save round trip on
a copy of it). Looked at in the editor (UI Automation + PrintWindow): the three demo scales with
their sprites.

### Open questions

1. Should a scale also be settable on an actordefs class (ZDoom's `scale`, drawing a thing
   bigger or smaller)? Not needed for high-res; leave out unless wanted.
2. Blake's VSWAP sprites and the presenter: only pk3 sprites are likely to be high-res;
   checked in S1 but not demoed.
