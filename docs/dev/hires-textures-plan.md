# High-resolution wall textures and flats

A 128x128 (or 256x256) texture in a pack's `textures/` or `flats/` should draw as a sharper
one-story wall, not as a squeezed two-story one.

Status (on `feature/hires-textures`): all phases done (2026-12-13).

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
2. **When?** This is a new feature and changes how wide textures draw, so it's outside the
   0.9.x beta policy (no new features; mod formats compatible). Build it on a feature branch
   for after the beta, or count the wide-texture change as a fix.
3. **Largest scale.** 256 texels per story (scale 4) fits 256ths of a story for `t`. Bigger
   would need finer stepping. Warn and draw at 256 per story above that?
4. **Sprites.** High-res sprites (`SpriteScaler`, wall sprites) are a separate change: they
   scale by their own size against 64 units. Plan them apart if wanted.
