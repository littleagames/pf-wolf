# Builds examples/mods/hires-demo: its wall textures (textures/*.png), its flats (flats/*.png),
# its sprites (sprites/*.png) and its level (maps/MAP01.wad). Its YAML (mapdefs, actordefs,
# spritedefs, game-info) is written by hand. Run it after changing any of them:
#
#   powershell -ExecutionPolicy Bypass -File examples/tools/make-hires-demo.ps1
#
# High-resolution textures: a wall texture wider than 64 still spans one tile, with square
# texels, so a story is as many rows as the texture is wide (128x128 is one story, 128x256 two),
# and a flat of 128x128 or 256x256 still covers one tile. The gallery has the same pictures side
# by side at 64 and at 128 or 256: the 64s on the west wall and floor, the sharper ones on the east.
#
# Every picture is painted from one design, in texels of a 64th of a tile ($s texels each), so
# the sizes differ only in how fine their lines are: mortar, lead lines and grout are 1 texel
# whatever the size, and small details (the emblem's beads, the door's rivets) only show at the
# larger sizes. A plaque on each says its size.

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'example-mod-tools.ps1')
$modDir = Get-ModDir 'hires-demo'

#
# PAINTING
#

# Paints a $Width x $Height picture: $Paint gets the texel x, y (y down from the top) and the
# texels per 64th of a tile ($s), and returns @(r, g, b). Then a plaque with $Label goes in its
# bottom-left corner, the same size on the wall whatever the picture's size.
function Save-Hires([string]$Path, [int]$Width, [int]$Height, [scriptblock]$Paint, [string]$Label, [int]$Seed = 1) {
    $s = $Width / 64
    $noise = New-Object Random $Seed
    $bitmap = New-Object Drawing.Bitmap $Width, $Height
    for ($y = 0; $y -lt $Height; $y++) {
        for ($x = 0; $x -lt $Width; $x++) {
            $rgb = & $Paint $x $y $s
            $n = $noise.Next(-5, 6)
            $bitmap.SetPixel($x, $y, (New-Color ($rgb[0] + $n) ($rgb[1] + $n) ($rgb[2] + $n)))
        }
    }
    if ($Label) { Add-Plaque $bitmap $Label $s }
    New-Item -ItemType Directory -Force (Split-Path $Path) | Out-Null
    $bitmap.Save($Path, [Drawing.Imaging.ImageFormat]::Png)
    $bitmap.Dispose()
    "Wrote $Path (${Width}x$Height)"
}

# A sprite: as Save-Hires, but $Paint returns $null where it's see-through. Its plaque, if any,
# goes at texel ($LabelX, $LabelY) (its top-left corner, in 64ths of a tile).
function Save-HiresSprite([string]$Path, [int]$Size, [scriptblock]$Paint, [string]$Label, [double]$LabelX, [double]$LabelY, [int]$Seed = 1) {
    $s = $Size / 64
    $noise = New-Object Random $Seed
    $bitmap = New-Object Drawing.Bitmap $Size, $Size
    for ($y = 0; $y -lt $Size; $y++) {
        for ($x = 0; $x -lt $Size; $x++) {
            $rgb = & $Paint $x $y $s
            if ($null -eq $rgb) { continue }
            $n = $noise.Next(-4, 5)
            $bitmap.SetPixel($x, $y, (New-Color ($rgb[0] + $n) ($rgb[1] + $n) ($rgb[2] + $n)))
        }
    }
    if ($Label) { Add-Plaque $bitmap $Label $s $LabelX $LabelY }
    New-Item -ItemType Directory -Force (Split-Path $Path) | Out-Null
    $bitmap.Save($Path, [Drawing.Imaging.ImageFormat]::Png)
    $bitmap.Dispose()
    "Wrote $Path (${Size}x$Size)"
}

# A dark plaque with a gold border and gold lettering, 10/64 of a tile tall, near the bottom-left
# corner (or at texel $AtX, $AtY). The letters are drawn without smoothing, so they snap cleanly
# to the palette: blocky at 64, crisp at 256.
function Add-Plaque([Drawing.Bitmap]$Bitmap, [string]$Label, [double]$s, [double]$AtX = -1, [double]$AtY = -1) {
    $g = [Drawing.Graphics]::FromImage($Bitmap)
    $g.SmoothingMode = [Drawing.Drawing2D.SmoothingMode]::None
    $g.TextRenderingHint = [Drawing.Text.TextRenderingHint]::SingleBitPerPixelGridFit
    $font = New-Object Drawing.Font 'Arial', ([single](8 * $s)), ([Drawing.FontStyle]::Bold), ([Drawing.GraphicsUnit]::Pixel)
    $format = [Drawing.StringFormat]::GenericTypographic
    $text = $g.MeasureString($Label, $font, 1000, $format)
    $pad = [int][Math]::Max(1, [Math]::Round(2 * $s))
    $w = [int][Math]::Ceiling($text.Width) + 2 * $pad
    $h = [int][Math]::Round(10 * $s)
    $x0 = [int][Math]::Round(4 * $s)
    $y0 = $Bitmap.Height - [int][Math]::Round(4 * $s) - $h
    if ($AtX -ge 0) { $x0 = [int][Math]::Round($AtX * $s); $y0 = [int][Math]::Round($AtY * $s) }
    $g.FillRectangle((New-Brush @(150, 120, 40)), $x0, $y0, $w, $h)
    $g.FillRectangle((New-Brush @(36, 32, 28)), $x0 + 1, $y0 + 1, $w - 2, $h - 2)
    $g.DrawString($Label, $font, (New-Brush @(230, 196, 80)), [single]($x0 + $pad), [single]($y0 + ($h - $text.Height) / 2), $format)
    $g.Dispose()
}

# A whole-number hash of a few numbers, for a tone that's fixed per brick or glass pane
function Get-Hash([int]$a, [int]$b, [int]$seed) { [Math]::Abs(($a * 73856093) -bxor ($b * 19349663) -bxor ($seed * 83492791)) }

#
# WALL TEXTURES
#

# Brick: a running bond, 8 courses a story, 1-texel mortar, a lit top edge and a shadowed bottom
$PaintBrick = {
    param($x, $y, $s)
    $rowH = 8 * $s; $brickW = 16 * $s
    $row = [Math]::Floor($y / $rowH); $iny = $y - $row * $rowH
    $shifted = ($x + ($row % 2) * 8 * $s) % (64 * $s)
    $col = [Math]::Floor($shifted / $brickW); $inx = $shifted - $col * $brickW
    if ($iny -eq 0 -or $inx -eq 0) { return @(150, 140, 126) }
    $tone = (Get-Hash $row $col 5) % 25 - 12
    if ($iny -eq 1) { $tone += 16 } elseif ($iny -eq $rowH - 1) { $tone -= 18 }
    @((150 + $tone), (80 + $tone), (52 + $tone))
}

# An emblem: a gold ring with tiny beads round it (too small to show at 64), a blue field and
# an 8-pointed star, all outlined in 1-texel lines, on plain stone
$PaintEmblem = {
    param($x, $y, $s)
    $size = 64 * $s
    $dx = $x + 0.5 - $size / 2; $dy = $y + 0.5 - $size / 2
    $r = [Math]::Sqrt($dx * $dx + $dy * $dy)                    # in texels
    $outer = 0.44 * $size; $inner = 0.36 * $size
    if ([Math]::Abs($r - $outer) -lt 0.5 -or [Math]::Abs($r - $inner) -lt 0.5) { return @(60, 44, 20) }
    if ($r -gt $outer) {
        $block = if (($y % (16 * $s)) -eq 0 -or ($x % (32 * $s)) -eq 0) { -30 } else { 0 }
        return @((128 + $block), (122 + $block), (112 + $block))
    }
    $angle = [Math]::Atan2($dy, $dx)
    if ($r -gt $inner) {
        # 24 beads on the ring's middle, each 3/128 of a tile across
        $mid = ($outer + $inner) / 2
        $step = 2 * [Math]::PI / 24
        $nearest = [Math]::Round($angle / $step) * $step
        $bx = $dx - $mid * [Math]::Cos($nearest); $by = $dy - $mid * [Math]::Sin($nearest)
        if ($bx * $bx + $by * $by -lt [Math]::Pow(0.012 * $size, 2)) { return @(250, 236, 170) }
        return @(204, 160, 52)
    }
    if ($r -lt 0.05 * $size) { return @(170, 30, 26) }
    # the star: 8 points out to 0.31 of a tile, in to 0.13 between them
    $f = ($angle / (2 * [Math]::PI) * 8 + 8.5) % 1
    $edge = (0.13 + 0.18 * (1 - 2 * [Math]::Abs($f - 0.5))) * $size
    if ([Math]::Abs($r - $edge) -lt 0.5) { return @(60, 44, 20) }
    if ($r -lt $edge) { return @(236, 220, 150) }
    @(40, 60, 168)
}

# A tall window, 2 stories: an arched opening of stained glass, its panes in a diagonal lattice
# of 1-texel lead lines, in a dressed-stone frame on an ashlar wall
$Glass = @(@(170, 30, 30), @(40, 70, 190), @(220, 180, 40), @(40, 140, 60), @(140, 40, 150))
$PaintWindow = {
    param($x, $y, $s)
    $size = 64 * $s
    $u = ($x + 0.5) / $size                     # across the tile
    $up = (2 * $size - $y - 0.5) / $size        # stories up from the floor
    $du = $u - 0.5
    $archTop = 1.42
    $inOpening = [Math]::Abs($du) -lt 0.22 -and $up -gt 0.24 -and ($up -lt $archTop -or ($du * $du + ($up - $archTop) * ($up - $archTop)) -lt 0.22 * 0.22)
    $inFrame = [Math]::Abs($du) -lt 0.28 -and $up -gt 0.18 -and ($up -lt $archTop -or ($du * $du + ($up - $archTop) * ($up - $archTop)) -lt 0.28 * 0.28)
    if ($inOpening) {
        # lead lines: diagonals every 1/8 of a tile both ways, 1 texel wide
        $a = ($x + ($y % (16 * $s))) % (8 * $s); $b = ($x - $y + 1000 * $s) % (8 * $s)
        if ($a -eq 0 -or $b -eq 0) { return @(40, 40, 44) }
        $i = [Math]::Floor(($x + $y) / (8 * $s)); $j = [Math]::Floor(($x - $y + 1000 * $s) / (8 * $s))
        return $Glass[(Get-Hash $i $j 3) % $Glass.Count]
    }
    if ($inFrame) {
        $line = [Math]::Abs([Math]::Abs($du) - 0.22) * $size -lt 1 -and $up -lt $archTop
        if ($line) { return @(90, 86, 78) }
        return @(196, 188, 168)
    }
    if ($up -gt 0.12 -and $up -lt 0.18 -and [Math]::Abs($du) -lt 0.32) { return @(206, 198, 178) }   # the sill
    # ashlar: courses a quarter of a story, blocks half a tile, 1-texel joints
    $row = [Math]::Floor($y / (16 * $s))
    $bx = ($x + ($row % 2) * 16 * $s) % (32 * $s)
    if (($y % (16 * $s)) -eq 0 -or $bx -eq 0) { return @(98, 94, 88) }
    $tone = (Get-Hash $row ([Math]::Floor(($x + ($row % 2) * 16 * $s) / (32 * $s))) 9) % 17 - 8
    @((150 + $tone), (146 + $tone), (136 + $tone))
}

# A door: oak planks with 1-texel gaps, two iron bands with rivets (too small to show at 64)
# and a ring handle
$PaintDoor = {
    param($x, $y, $s)
    $size = 64 * $s
    $u = ($x + 0.5) / $size; $v = ($y + 0.5) / $size
    foreach ($band in 0.2, 0.74) {
        if ($v -ge $band -and $v -lt $band + 0.07) {
            # a rivet every 1/8 of a tile, 1/64 of a tile across
            $ru = ($u * 8) % 1 - 0.5; $rv = ($v - $band - 0.035) * 8
            if ($ru * $ru + $rv * $rv -lt 0.016) { return @(170, 170, 176) }
            if ([Math]::Abs($y + 0.5 - ($band * $size)) -lt 1) { return @(36, 36, 40) }
            return @(78, 78, 86)
        }
    }
    $hu = $u - 0.8; $hv = $v - 0.52
    $hr = [Math]::Sqrt($hu * $hu + $hv * $hv)
    if ([Math]::Abs($hr - 0.05) -lt 0.012) { return @(60, 60, 66) }
    if (($x % (8 * $s)) -eq 0) { return @(46, 28, 14) }
    $grain = [int](10 * [Math]::Sin($y / $s * 0.9 + [Math]::Floor($x / (8 * $s)) * 2.1))
    @((120 + $grain), (78 + $grain), (40 + $grain / 2))
}

Save-Hires "$modDir\textures\HRBRK64.png" 64 64 $PaintBrick '64'
Save-Hires "$modDir\textures\HRBRK128.png" 128 128 $PaintBrick '128'
Save-Hires "$modDir\textures\HREMB64.png" 64 64 $PaintEmblem '64'
Save-Hires "$modDir\textures\HREMB256.png" 256 256 $PaintEmblem '256'
Save-Hires "$modDir\textures\HRWIN64.png" 64 128 $PaintWindow '64'
Save-Hires "$modDir\textures\HRWIN128.png" 128 256 $PaintWindow '128'
Save-Hires "$modDir\textures\HRDOOR.png" 128 128 $PaintDoor '128'

#
# FLATS
#

# Marble: four squares a tile, white and black in a checker, 1-texel grout, thin veins
$PaintMarble = {
    param($x, $y, $s)
    $half = 32 * $s
    if (($x % $half) -eq 0 -or ($y % $half) -eq 0) { return @(70, 70, 66) }
    $light = (([Math]::Floor($x / $half) + [Math]::Floor($y / $half)) % 2) -eq 0
    # a vein wandering across each square, 1 texel wide
    $lx = ($x % $half + 0.5) / $half; $ly = ($y % $half) + 0.5
    $phase = if ($light) { 0 } else { 2 }
    $curve = $half * (0.5 + 0.28 * [Math]::Sin(2 * [Math]::PI * $lx + $phase) + 0.08 * [Math]::Sin(6 * [Math]::PI * $lx))
    # its slope, in texels down per texel across, so a steep stretch stays unbroken
    $slope = 0.28 * 2 * [Math]::PI * [Math]::Cos(2 * [Math]::PI * $lx + $phase) + 0.08 * 6 * [Math]::PI * [Math]::Cos(6 * [Math]::PI * $lx)
    $vein = [Math]::Abs($ly - $curve) -lt 0.55 * [Math]::Sqrt(1 + $slope * $slope)
    if ($light) { if ($vein) { return @(150, 150, 150) } return @(224, 222, 212) }
    if ($vein) { return @(150, 150, 150) }
    @(58, 58, 58)
}

# A red runner down the middle of the hall: gold edges, a row of gold diamonds outlined in 1-texel lines
$PaintRunner = {
    param($x, $y, $s)
    $size = 64 * $s
    $u = ($x + 0.5) / $size; $v = ($y + 0.5) / $size
    $du = [Math]::Abs($u - 0.5)
    if ($du -gt 0.44) { return @(70, 52, 40) }
    if ($du -gt 0.38) { return @(204, 160, 52) }
    $d = $du + [Math]::Abs($v - 0.5)
    if ([Math]::Abs($d - 0.25) * $size -lt 0.7) { return @(250, 220, 120) }
    if ($d -lt 0.25) { if ($d -lt 0.06) { return @(204, 160, 52) } return @(110, 20, 20) }
    @(160, 28, 24)
}

# A coffered ceiling: oak beams round each tile, a recessed panel with a 1-texel molding and a
# gold rosette
$PaintCoffer = {
    param($x, $y, $s)
    $size = 64 * $s
    $u = ($x + 0.5) / $size - 0.5; $v = ($y + 0.5) / $size - 0.5
    $m = [Math]::Max([Math]::Abs($u), [Math]::Abs($v))
    if ($m -gt 0.40) { return @(110, 74, 40) }
    if ([Math]::Abs($m - 0.40) * $size -lt 1) { return @(60, 38, 20) }
    if ([Math]::Abs($m - 0.34) * $size -lt 0.6) { return @(168, 122, 70) }
    $r = [Math]::Sqrt($u * $u + $v * $v)
    $petal = 0.07 + 0.03 * [Math]::Cos(8 * [Math]::Atan2($v, $u))
    if ($r -lt 0.025) { return @(160, 30, 26) }
    if ($r -lt $petal) { return @(220, 176, 60) }
    @(84, 56, 32)
}

Save-Hires "$modDir\flats\HRFLR64.png" 64 64 $PaintMarble '64'
Save-Hires "$modDir\flats\HRFLR128.png" 128 128 $PaintMarble '128'
Save-Hires "$modDir\flats\HRFLR256.png" 256 256 $PaintMarble '256'
Save-Hires "$modDir\flats\HRRUG.png" 128 128 $PaintRunner ''
Save-Hires "$modDir\flats\HRCEL64.png" 64 64 $PaintCoffer '64'
Save-Hires "$modDir\flats\HRCEL128.png" 128 128 $PaintCoffer '128'

#
# SPRITES
#
# Painted the same way, in 64ths of a tile: a sprite of 128 or 256 is drawn the size of a 64 one
# by its scale in spritedefs/hires-demo.yaml. Lines are 1 pixel at every size; the small details
# (the vase's beads, the chalice's pearls) fall between the 64's pixels, so only the sharper ones
# show them. None has an offset: each stands on its bottom middle, (32, 64) times its scale.

# A blue glazed vase, outlined, with white bands, a zigzag and a row of beads, on a stone plinth
# that carries its plaque
$PaintVase = {
    param($x, $y, $s)
    $tx = ($x + 0.5) / $s; $ty = ($y + 0.5) / $s; $dx = $tx - 32
    if ($ty -ge 50) {
        if ([Math]::Abs($dx) -ge 14) { return $null }
        if ((14 - [Math]::Abs($dx)) * $s -lt 1 -or ($ty - 50) * $s -lt 1) { return @(70, 66, 60) }
        if (($ty - 50) * $s -lt 2) { return @(170, 164, 152) }
        return @(124, 118, 108)
    }
    if ($ty -lt 5) { return $null }
    $r = if ($ty -lt 8) { 7 } elseif ($ty -lt 16) { 4.5 } elseif ($ty -lt 47) { 4.5 + 8.5 * [Math]::Sin([Math]::PI * ($ty - 16) / 31) } else { 6.5 }
    if ([Math]::Abs($dx) -ge $r) { return $null }
    if (($r - [Math]::Abs($dx)) * $s -lt 1 -or ($ty - 5) * $s -lt 1) { return @(18, 22, 48) }
    $tone = [int](-30 * $dx / $r)
    if ($y -eq [Math]::Floor(20 * $s) -or $y -eq [Math]::Floor(44 * $s)) { return @(236, 236, 230) }
    # beads every 3 texels, between the 64's pixel centers
    $bx = $tx - (3 * [Math]::Round(($tx - 1) / 3) + 1); $by = $ty - 39
    if ($bx * $bx + $by * $by -lt 0.16) { return @(250, 250, 244) }
    if ($ty -gt 28 -and $ty -lt 36) {
        $wave = 32 + 2.5 * [Math]::Sin(2 * [Math]::PI * $tx / 6)
        if ([Math]::Abs($ty - $wave) * $s -lt 0.6) { return @(236, 236, 230) }
        return @((26 + $tone), (44 + $tone), (118 + $tone))
    }
    @((38 + $tone), (66 + $tone), (164 + $tone))
}

# A gold chalice: a bowl with an engraved band, red gems (and pearls between them, too small for
# the 64), a knotted stem and a foot
$PaintChalice = {
    param($x, $y, $s)
    $tx = ($x + 0.5) / $s; $ty = ($y + 0.5) / $s; $dx = $tx - 32
    if ($ty -lt 34 -or $ty -ge 62) { return $null }
    $r = if ($ty -lt 46) { 3 + 5 * [Math]::Cos([Math]::PI / 2 * ($ty - 34) / 12) }
         elseif ($ty -ge 50 -and $ty -lt 52) { 3 }
         elseif ($ty -lt 56) { 1.6 }
         else { 2 + 6 * ($ty - 56) / 6 }
    if ([Math]::Abs($dx) -ge $r) { return $null }
    if (($r - [Math]::Abs($dx)) * $s -lt 1 -or ($ty - 34) * $s -lt 1 -or (62 - $ty) * $s -lt 1) { return @(92, 62, 12) }
    foreach ($gx in 28.0, 32.0, 36.0) {
        if (($tx - $gx) * ($tx - $gx) + ($ty - 39.5) * ($ty - 39.5) -lt 1.2) { return @(190, 20, 30) }
    }
    foreach ($px in 30.0, 34.0) {
        if (($tx - $px) * ($tx - $px) + ($ty - 40) * ($ty - 40) -lt 0.16) { return @(250, 246, 236) }
    }
    if ($y -eq [Math]::Floor(37 * $s) -or $y -eq [Math]::Floor(42 * $s)) { return @(120, 84, 20) }
    if ([Math]::Abs($dx + 0.45 * $r) * $s -lt 0.6) { return @(255, 244, 180) }
    $tone = [int](-40 * $dx / $r)
    @((214 + $tone), (170 + $tone), (60 + $tone / 2))
}

# A red banner on a rod, a swallowtail at the bottom, a gold border between 1-pixel lines and a
# gold star; its plaque on the cloth (it reads the same from both sides: WALLSPRITE.TWOSIDED)
$PaintBanner = {
    param($x, $y, $s)
    $tx = ($x + 0.5) / $s; $ty = ($y + 0.5) / $s; $dx = $tx - 32
    foreach ($kx in 4.0, 60.0) {
        if (($tx - $kx) * ($tx - $kx) + ($ty - 3.2) * ($ty - 3.2) -lt 4) { return @(70, 44, 22) }
    }
    if ($ty -ge 2 -and $ty -lt 4.5 -and $tx -ge 4 -and $tx -lt 60) { return @(110, 72, 36) }
    if ($ty -lt 4.5 -or $ty -ge 60 -or [Math]::Abs($dx) -ge 23) { return $null }
    $cut = 52 + 8 * [Math]::Abs($dx) / 23
    if ($ty -ge $cut) { return $null }
    $edge = [Math]::Min(23 - [Math]::Abs($dx), $cut - $ty)
    if ($edge * $s -lt 1) { return @(60, 10, 10) }
    if ($edge -ge 2 -and $edge -lt 3.5) {
        if (($edge - 2) * $s -lt 1 -or (3.5 - $edge) * $s -lt 1) { return @(90, 60, 14) }
        return @(214, 170, 60)
    }
    # the star, 8 points out to 11 texels, in to 5 between them
    $sx = $tx - 32; $sy = $ty - 24
    $rr = [Math]::Sqrt($sx * $sx + $sy * $sy)
    $f = ([Math]::Atan2($sy, $sx) / (2 * [Math]::PI) * 8 + 8.5) % 1
    $star = 5 + 6 * (1 - 2 * [Math]::Abs($f - 0.5))
    if ($rr -lt 1.5) { return @(170, 20, 24) }
    if ([Math]::Abs($rr - $star) * $s -lt 0.6) { return @(90, 60, 14) }
    if ($rr -lt $star) { return @(236, 200, 90) }
    $fold = [int](14 * [Math]::Sin($tx * 0.7))
    @((150 + $fold), (24 + $fold / 3), (24 + $fold / 3))
}

Save-HiresSprite "$modDir\sprites\HRVAA0.png" 64 $PaintVase '64' 21 52
Save-HiresSprite "$modDir\sprites\HRVBA0.png" 256 $PaintVase '256' 21 52
Save-HiresSprite "$modDir\sprites\HRCAA0.png" 64 $PaintChalice ''
Save-HiresSprite "$modDir\sprites\HRCBA0.png" 128 $PaintChalice ''
Save-HiresSprite "$modDir\sprites\HRBAA0.png" 64 $PaintBanner '64' 14 41
Save-HiresSprite "$modDir\sprites\HRBBA0.png" 128 $PaintBanner '128' 14 41

#
# THE LEVEL
#

# Flat plane values: floor index + ceiling index * 256 (mapdefs/flats.yaml)
$West = 50 + 50 * 256          # 64 marble, 64 coffers
$East128 = 51 + 51 * 256       # 128 marble, 128 coffers
$East256 = 52 + 51 * 256       # 256 marble, 128 coffers
$Runner = 53 + 51 * 256        # the runner, 128 coffers

# 11 wide, the hall 7 wide in four bays from the start north: the sprites (64 | 128 or 256:
# a vase, a chalice to pick up and a banner hanging across the hall), brick (64 | 128), the
# emblem (64 | 256) and the tall windows (64 | 128), pillars between them. The door at the north
# end (128) leads to a passage that turns east into the elevator. Wall 21 is a switch only on its
# east and west faces, its north and south ones are the elevator's plain sides, so the elevator
# runs east-west and its switch is faced from the west.
$Level = @(
    '#####bbTT##'   # y=20 the elevator's north wall
    '####bxVxxX#'   #      the passage, the elevator door, the elevator, its switch on its east wall
    '####bxbTT##'   #      the elevator's south wall
    '##BBBDBBB##'   #      the door, in a wall of 128 brick
    '#wlll|rrrW#'   #      tall windows: 64x128 west, 128x256 east
    '#wlll|rrrW#'
    '#wlll|rrrW#'
    '#w1ll|rr1W#'   #      pillars
    '#elll|RRRE#'   #      the emblem: 64 west, 256 east
    '#elll|RRRE#'
    '#elll|RRRE#'
    '#e1ll|RR1E#'   #      pillars
    '#klll|rrrK#'   #      brick: 64 west, 128 east
    '#klll|rrrK#'
    '#klll|rrrK#'
    '#k1ll|rr1K#'   #      pillars
    '#kl2l|r3rK#'   #      banners across the hall: 64 west, 128 east
    '#kl4l|r5rK#'   #      chalices: 64 west, 128 east
    '#kl6l|r7rK#'   #      vases: 64 west, 256 east
    '#klll|rrrK#'
    '#klllPrrrK#'   #      the player start, facing north
    '##kkkKKKK##'
    '###########'
)

$Tiles = [Collections.Hashtable]::new([StringComparer]::Ordinal)
$Tiles['#'] = @{ Plane0 = 1 }                                       # grey stone (unseen)
$Tiles['1'] = @{ Plane0 = 1 }                                       # a grey stone pillar
$Tiles['X'] = @{ Plane0 = 21 }                                      # the elevator switch, faced from the west
$Tiles['T'] = @{ Plane0 = 21 }                                      # the elevator's sides (their plain faces)
$Tiles['V'] = @{ Plane0 = 100; Flat = $East128 }                    # the elevator door (east-west)
$Tiles['k'] = @{ Plane0 = 210 }                                     # brick, 64
$Tiles['K'] = @{ Plane0 = 211 }                                     # brick, 128
$Tiles['b'] = @{ Plane0 = 211 }
$Tiles['B'] = @{ Plane0 = 211 }
$Tiles['e'] = @{ Plane0 = 212 }                                     # the emblem, 64
$Tiles['E'] = @{ Plane0 = 213 }                                     # the emblem, 256
$Tiles['w'] = @{ Plane0 = 214 }                                     # the tall window, 64x128
$Tiles['W'] = @{ Plane0 = 215 }                                     # the tall window, 128x256
$Tiles['D'] = @{ Plane0 = 84; Flat = $Runner }                      # the door, 128
$Tiles['l'] = @{ Plane0 = 108; Flat = $West }                       # 64 marble
$Tiles['r'] = @{ Plane0 = 108; Flat = $East128 }                    # 128 marble
$Tiles['R'] = @{ Plane0 = 108; Flat = $East256 }                    # 256 marble
$Tiles['|'] = @{ Plane0 = 108; Flat = $Runner }                     # the runner
$Tiles['P'] = @{ Plane0 = 108; Flat = $Runner; Plane1 = 19 }        # player start, facing north
$Tiles['x'] = @{ Plane0 = 108; Flat = $East128 }                    # the passage and the elevator
# the sprites (mapdefs/things.yaml 970-975)
$Tiles['2'] = @{ Plane0 = 108; Flat = $West; Plane1 = 974 }         # banner, 64
$Tiles['3'] = @{ Plane0 = 108; Flat = $East128; Plane1 = 975 }      # banner, 128
$Tiles['4'] = @{ Plane0 = 108; Flat = $West; Plane1 = 972 }         # chalice, 64
$Tiles['5'] = @{ Plane0 = 108; Flat = $East128; Plane1 = 973 }      # chalice, 128
$Tiles['6'] = @{ Plane0 = 108; Flat = $West; Plane1 = 970 }         # vase, 64
$Tiles['7'] = @{ Plane0 = 108; Flat = $East128; Plane1 = 971 }      # vase, 256
$planes = New-MapPlanes
Add-MapLayout $planes $Level $Tiles 26 20
Save-MapWad "$modDir\maps\MAP01.wad" 'MAP01' 'Hi-Res Demo' $planes
