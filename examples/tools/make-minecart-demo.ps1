# Builds examples/mods/minecart-demo: the cart and the guard in it (sprites/MCRT*.png), the
# track's floors (flats/*.png, and mapdefs/flats.yaml naming them) and the level
# (maps/MAP01.wad). Run it after changing any of them:
#
#   powershell -ExecutionPolicy Bypass -File examples/tools/make-minecart-demo.ps1
#
# The art is placeholder art, all drawn here. What the cart does is
# actordefs/minecart-demo.yaml's; here it only gets its pictures and its track.

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'example-mod-tools.ps1')
$modDir = Get-ModDir 'minecart-demo' @('flats', 'maps', 'mapdefs', 'sprites')

#
# SPRITES: MCRT
#
#   A B   rolling, the wheels turning, the guard holding on and looking where he's going
#   C D   aiming and firing: the guard turns to you, the cart keeps its way
#   E     hit
#   F G   dying, slumping into the cart
#   H     the cart with nobody left to see in it but an arm
#
# Every frame has the cart from its 8 sides, in five files: the cart's the same from its left and
# its right, so views 8, 7 and 6 are 2, 3 and 4 mirrored (MCRTA2A8.png is both).

$steel = @(104, 104, 112); $steelLit = @(140, 140, 148); $steelDark = @(72, 72, 80); $rim = @(184, 184, 192)
$inside = @(28, 28, 32); $iron = @(40, 40, 44); $hub = @(128, 128, 128)
$coat = @(132, 88, 44); $coatDark = @(96, 60, 28); $skin = @(232, 172, 128); $helmet = @(84, 88, 84); $helmetLit = @(120, 124, 120)
$gunmetal = @(20, 20, 24); $blood = @(168, 0, 0)

# The cart's own directions on the screen for a view: $script:H is its way forward and $script:L its
# left, each as (how far right, how far nearer). View 1 comes at you, 3 goes to your left.
function Set-View([double]$Degrees) {
    $a = $Degrees * [Math]::PI / 180
    $script:H = @((-[Math]::Sin($a)), [Math]::Cos($a))
    $script:L = @([Math]::Cos($a), [Math]::Sin($a))
}

# Where a point of the cart is in the picture: $U forward, $V left, $Z up, in pixels from the
# middle of the cart at the floor, seen from a little above
function Get-Point([double]$U, [double]$V, [double]$Z) {
    $x = 32 + $U * $script:H[0] + $V * $script:L[0]
    $near = $U * $script:H[1] + $V * $script:L[1]
    @($x, (58 - $Z + $near * 0.18))
}

function Add-Line($G, $Rgb, [double]$Width, $From, $To) {
    $pen = New-Object Drawing.Pen ([Drawing.Color]::FromArgb(255, $Rgb[0], $Rgb[1], $Rgb[2])), ([single]$Width)
    $G.DrawLine($pen, [single]$From[0], [single]$From[1], [single]$To[0], [single]$To[1])
    $pen.Dispose()
}

# A wheel: a disc with some thickness, its spokes turned by $Turn degrees
function Add-Wheel($G, [double]$U, [double]$Side, [double]$Turn) {
    foreach ($v in 8, 9, 10, 11, 12) {
        $pts = foreach ($k in 0..11) { Get-Point ($U + 5.5 * [Math]::Cos($k * [Math]::PI / 6)) ($Side * $v) (5.5 + 5.5 * [Math]::Sin($k * [Math]::PI / 6)) }
        Add-Poly $G $iron $pts
    }
    foreach ($k in 0, 90) {
        $t = ($Turn + $k) * [Math]::PI / 180
        $du = 3.5 * [Math]::Cos($t); $dz = 3.5 * [Math]::Sin($t)
        Add-Line $G $hub 1 (Get-Point ($U - $du) ($Side * 12) (5.5 - $dz)) (Get-Point ($U + $du) ($Side * 12) (5.5 + $dz))
    }
}

# The tub narrows from its rim down: half its length and width at the rim and at the bottom
$TopU = 21; $TopV = 14; $TopZ = 28; $LowU = 15; $LowV = 10; $LowZ = 8

# What's behind the guard: the far wheels, the dark inside and the far rim
function Add-CartBack($G, [double]$Turn) {
    foreach ($side in 1, -1) {
        if ($side * $script:L[1] -le 0.01) { foreach ($u in 10, -10) { Add-Wheel $G $u $side $Turn } }
    }
    $corners = @((Get-Point $TopU $TopV $TopZ), (Get-Point $TopU (-$TopV) $TopZ), (Get-Point (-$TopU) (-$TopV) $TopZ), (Get-Point (-$TopU) $TopV $TopZ))
    Add-Poly $G $inside @($corners | ForEach-Object { $_ })
    for ($i = 0; $i -lt 4; $i++) { Add-Line $G $steelLit 2 $corners[$i] $corners[($i + 1) % 4] }
}

# What's in front of him: the sides that face you, their rims and straps, and the near wheels
function Add-CartFront($G, [double]$Turn) {
    # Each side: its outward way (forward, left) and its two corners' signs
    $sides = @(
        @{ N = @(1, 0); A = @(1, 1); B = @(1, -1) }, @{ N = @(-1, 0); A = @(-1, -1); B = @(-1, 1) },
        @{ N = @(0, 1); A = @(-1, 1); B = @(1, 1) }, @{ N = @(0, -1); A = @(1, -1); B = @(-1, -1) })
    foreach ($s in $sides) {
        $facing = $s.N[0] * $script:H[1] + $s.N[1] * $script:L[1]
        if ($facing -le 0.01) { continue }
        $ta = Get-Point ($s.A[0] * $TopU) ($s.A[1] * $TopV) $TopZ; $tb = Get-Point ($s.B[0] * $TopU) ($s.B[1] * $TopV) $TopZ
        $la = Get-Point ($s.A[0] * $LowU) ($s.A[1] * $LowV) $LowZ; $lb = Get-Point ($s.B[0] * $LowU) ($s.B[1] * $LowV) $LowZ
        $shade = if ($facing -gt 0.9) { $steel } elseif ($s.N[0] -ne 0) { $steelLit } else { $steelDark }
        Add-Poly $G $shade @($ta + $tb + $lb + $la)
        # Straps down the side, and one along it
        foreach ($f in 0.04, 0.35, 0.65, 0.96) {
            $top = @(($ta[0] + ($tb[0] - $ta[0]) * $f), ($ta[1] + ($tb[1] - $ta[1]) * $f))
            $low = @(($la[0] + ($lb[0] - $la[0]) * $f), ($la[1] + ($lb[1] - $la[1]) * $f))
            Add-Line $G $iron 1 $top $low
        }
        Add-Line $G $iron 2 $la $lb
        Add-Line $G $rim 3 $ta $tb
    }
    foreach ($side in 1, -1) {
        if ($side * $script:L[1] -gt 0.01) { foreach ($u in 10, -10) { Add-Wheel $G $u $side $Turn } }
    }
    # Seen end on, both sides' wheels stick out below
    if ([Math]::Abs($script:L[1]) -le 0.01) {
        foreach ($side in 1, -1) {
            $x = 32 + $side * 10
            Add-Rect $G $iron ($x - 2.5) 49 5 12
            Add-Rect $G $hub ($x - 0.5) $(if ($Turn) { 52 } else { 56 }) 1 2
        }
    }
}

# The guard from the waist up, looking $Look degrees round from you (as the views), $Down pixels
# lower than standing and $Over to the side. $Pose: hold (on to the rim), aim, fire, hurt or limp.
function Add-Guard($G, [double]$Look, [string]$Pose, [double]$Down = 0, [double]$Over = 0) {
    $b = $Look * [Math]::PI / 180
    $fx = -[Math]::Sin($b); $fn = [Math]::Cos($b)        # how far his face is to the right, and toward you
    $cx = 32 + $Over * 0.5; $hx = 32 + $Over
    $shoulders = 18 + $Down; $head = 9 + $Down           # rows down the picture
    $half = 5.5 + 3.5 * [Math]::Abs($fn)

    $arms = {
        if ($Pose -eq 'hold') {
            foreach ($side in 1, -1) {
                $hand = Get-Point 13 ($side * 8) 30
                $shoulder = @(($cx + $side * [Math]::Cos($b) * ($half - 1)), ($shoulders + 3))
                Add-Line $G $coatDark 4 $shoulder $hand
                Add-Ellipse $G $skin ($hand[0] - 2) ($hand[1] - 2) 4 4
            }
        }
        elseif ($Pose -eq 'hurt') {
            foreach ($side in 1, -1) {
                $hand = @(($cx + $side * 14), ($shoulders - 4))
                Add-Line $G $coatDark 4 @(($cx + $side * ($half - 1)), ($shoulders + 3)) $hand
                Add-Ellipse $G $skin ($hand[0] - 2) ($hand[1] - 3) 4 4
            }
        }
    }

    if ($fn -lt -0.1) { & $arms }
    # The coat, darker down one side, its buttons down the front
    Add-Poly $G $coat @(($cx - $half), $shoulders, ($cx + $half), $shoulders, ($cx + $half - 1), 38, ($cx - $half + 1), 38)
    Add-Rect $G $coatDark ($cx + $half - 3) ($shoulders + 1) 3 (37 - $shoulders)
    if ($fn -gt 0.5) { foreach ($row in 4, 8, 12) { Add-Rect $G @(216, 184, 72) ($cx + $fx * 4 - 0.5) ($shoulders + $row) 1 1 } }
    if ($fn -ge -0.1) { & $arms }

    # His neck, his face and the helmet, which comes lower at the back
    Add-Rect $G $skin ($hx - 2) ($head + 4) 4 6
    Add-Ellipse $G $skin ($hx - 5) ($head - 5) 10 12
    if ($fn -gt -0.3) {
        foreach ($side in 1, -1) {
            $ex = $hx + $fx * 3.5 + $side * 2.2 * $fn
            if ([Math]::Abs($ex - $hx) -lt 4.8) { Add-Rect $G $gunmetal ($ex - 0.5) $head 1 1.6 }
        }
        Add-Rect $G @(200, 136, 96) ($hx + $fx * 5 - 0.5) ($head + 1) 1.5 2          # his nose
        if ($Pose -eq 'hurt') { Add-Rect $G $blood ($hx + $fx * 3 - 1.5) ($head + 4) 3 2 }
        else { Add-Rect $G @(152, 84, 64) ($hx + $fx * 3 - 1) ($head + 4) 2 1 }
    }
    else { Add-Rect $G $helmet ($hx - 5) ($head - 2) 10 6 }
    $G.FillPie((New-Brush $helmet), [single]($hx - 6.5), [single]($head - 8), [single]13, [single]14, [single]180, [single]180)
    Add-Rect $G $helmet ($hx - 7 - [Math]::Max(0, -$fx)) ($head - 2) (14 + [Math]::Abs($fx)) 1.6
    Add-Rect $G $helmetLit ($hx - 3) ($head - 6) 4 1

    if ($Pose -in 'aim', 'fire') {
        # Both hands on the gun, held out at you
        Add-Line $G $coatDark 4 @(($cx - $half + 1), ($shoulders + 3)) @(($cx - 2), ($shoulders + 9))
        Add-Line $G $coatDark 4 @(($cx + $half - 1), ($shoulders + 3)) @(($cx + 2), ($shoulders + 9))
        if ($Pose -eq 'fire') {
            $y = $shoulders + 6
            Add-Poly $G @(252, 160, 0) @(($cx - 10), $y, ($cx - 3), ($y - 3), $cx, ($y - 10), ($cx + 3), ($y - 3), ($cx + 10), $y, ($cx + 3), ($y + 3), $cx, ($y + 9), ($cx - 3), ($y + 3))
            Add-Ellipse $G @(252, 252, 160) ($cx - 4) ($y - 4) 8 8
        }
        else {
            Add-Rect $G $gunmetal ($cx - 2) ($shoulders + 4) 4 5
            Add-Rect $G @(96, 96, 104) ($cx - 1) ($shoulders + 5) 2 2
        }
        Add-Ellipse $G $skin ($cx - 3) ($shoulders + 8) 6 4
    }
    if ($Pose -eq 'limp') { Add-Rect $G $blood ($cx - 3) ($shoulders + 3) 5 4 }
}

$views = @(@('1', 0), @('2{0}8', 45), @('3{0}7', 90), @('4{0}6', 135), @('5', 180))
foreach ($view in $views) {
    $degrees = $view[1]
    foreach ($frame in 'A', 'B', 'C', 'D', 'E', 'F', 'G', 'H') {
        Save-Drawing "$modDir\sprites\MCRT$frame$($view[0] -f $frame).png" 64 64 {
            param($g)
            Set-View $degrees
            $turn = if ($frame -in 'B', 'D', 'F') { 45 } else { 0 }
            Add-CartBack $g $turn
            switch ($frame) {
                'A' { Add-Guard $g $degrees 'hold' }
                'B' { Add-Guard $g $degrees 'hold' 1 }
                'C' { Add-Guard $g 0 'aim' }
                'D' { Add-Guard $g 0 'fire' }
                'E' { Add-Guard $g $degrees 'hurt' 2 4 }
                'F' { Add-Guard $g $degrees 'limp' 8 6 }
                'G' { Add-Guard $g $degrees 'limp' 17 8 }
            }
            Add-CartFront $g $turn
            if ($frame -eq 'H') {
                # An arm over the side
                $script:near = if ([Math]::Abs($script:L[1]) -gt 0.01) { Get-Point 4 ($TopV * [Math]::Sign($script:L[1])) $TopZ } else { Get-Point ($TopU * [Math]::Sign($script:H[1])) 4 $TopZ }
                Add-Line $g $coatDark 4 @($near[0], ($near[1] - 2)) @(($near[0] + 1), ($near[1] + 8))
                Add-Ellipse $g $skin ($near[0] - 1) ($near[1] + 7) 4 4
            }
        }
    }
}

#
# THE LEVEL
#

# Arrows are the track, the way the carts go round it: each becomes a patrol arrow (objects 90 to
# 97, which turn a cart as it reaches the tile's middle) over rails joining it to the tiles before
# and after it. EVERY tile of the track has its arrow, not only its corners: a cart held up on a
# tile with one tries again until the way's clear, on a tile without one it would stop for good.
# For the same reason the carts (E and W, the way they face) start on sidings off the loop: a
# tile holds one object, so the one a cart starts on can't have an arrow.
#
# A wrecked cart blocks the way for good, so the way in and the way out to the exit are wide enough
# to get round both.
$Layout = @(
    '##############################'   # y=0
    '##############################'
    '###E>>>>>>>v######>>>>>>>v####'   #      a siding, at the loop's north-west corner
    '####^......v######^......v####'
    '####^......v######^......v####'
    '####^#.....>>>>>>>^......v..##'   # y=5  the west side runs through a tunnel
    '####^#...................v..##'
    '####^#...##.........##...v..X#'   #      the exit's switch, across the track to the east
    '####^#...##..a.h.a..##...v..##'   #      ammo and a first aid kit in the middle
    '####^#...................v..##'
    '####^#...................v..##'   # y=10
    '####^#.....v<<<<<<<......v####'
    '####^......v#....#^......v####'   #      the way in, ending at the track
    '####^......v#....#^......v####'
    '####^<<<<<<<##|###^<<<<<<<W###'   #      its door; the other siding, at the south-east corner
    '##########.........###########'   # y=15
    '##########.a..P..a.###########'   #      the start, facing north
    '##########.........###########'
    '##############################'
)
$Left = 17; $Top = 22
$Cavern = 108; $StartRoom = 109            # floor codes: area n is 107 + n
$CartEast = 1000; $CartWest = 1002         # the mod's mapdefs/things.yaml
$ways = @{ '>' = 'E'; '<' = 'W'; '^' = 'N'; 'v' = 'S'; 'E' = 'E'; 'W' = 'W' }
$arrows = @{ '>' = 90; '^' = 92; '<' = 94; 'v' = 96 }
$opposite = @{ N = 'S'; S = 'N'; E = 'W'; W = 'E' }
$step = @{ N = @(0, -1); S = @(0, 1); E = @(1, 0); W = @(-1, 0) }

# The rails on each tile: which of its sides they join. Each tile's way on is its arrow's; its
# ways in are from the tiles whose arrows point at it (two where a siding joins the loop).
$joins = @{}
for ($y = 0; $y -lt $Layout.Count; $y++) {
    for ($x = 0; $x -lt $Layout[$y].Length; $x++) {
        $ch = [string]$Layout[$y][$x]
        if (!$ways.ContainsKey($ch)) { continue }
        $out = $ways[$ch]
        $pairs = @()
        foreach ($side in 'N', 'E', 'S', 'W') {
            $fx = $x + $step[$side][0]; $fy = $y + $step[$side][1]
            $from = [string]$Layout[$fy][$fx]
            if ($ways.ContainsKey($from) -and $ways[$from] -eq $opposite[$side]) { $pairs += -join (@($side, $out) | Sort-Object) }
        }
        if ($ch -cin 'E', 'W') { $pairs = @('EW') }                             # a siding: straight
        if ($pairs.Count -eq 0) { throw "Nothing leads to the track at $x,$y" }
        $joins["$x,$y"] = ($pairs | Sort-Object) -join '_'
    }
}

# FLATS: one for each way rails cross a tile that the level has. Dirt, a darker bed of gravel,
# sleepers across it and two rails, which meet those of the next tile at its edge.
$random = New-Object Random 11
$noise = New-Object 'double[]' 4096
for ($i = 0; $i -lt 4096; $i++) { $noise[$i] = $random.NextDouble() }
# Where a pixel is on a track joining two sides: how far across it (32 is its middle) and along it
function Get-TrackSpot([string]$Pair, [int]$X, [int]$Y) {
    $px = $X + 0.5; $py = $Y + 0.5
    if ($Pair -eq 'EW') { return @($py, $px) }
    if ($Pair -eq 'NS') { return @($px, $py) }
    # A bend, round the corner its two sides share
    $dx = if ($Pair.Contains('E')) { 64 - $px } else { $px }
    $dy = if ($Pair.Contains('S')) { 64 - $py } else { $py }
    @([Math]::Sqrt($dx * $dx + $dy * $dy), ([Math]::Atan2($dy, $dx) / ([Math]::PI / 2) * 48))
}
function Save-Floor([string]$Name, [string[]]$Pairs) {
    Save-Picture "$modDir\flats\$Name.png" 64 64 {
        param($x, $y)
        $n = $noise[$y * 64 + $x]
        $bed = $false; $sleeper = $false
        foreach ($pair in $Pairs) {
            $spot = Get-TrackSpot $pair $x $y
            $off = [Math]::Abs($spot[0] - 32)
            if ([Math]::Abs($off - 11.5) -le 1) { return New-Color 188 188 196 }            # a rail
            if ($off -gt 11.5 -and $off -le 13.6) { return New-Color 40 40 44 }              # its shadow
            if ($off -lt 18 -and ($spot[1] % 16) -ge 5 -and ($spot[1] % 16) -lt 11) { $sleeper = $true }
            if ($off -lt 21) { $bed = $true }
        }
        if ($sleeper) { return New-Color (84 + 16 * $n) (52 + 10 * $n) (24 + 6 * $n) }
        if ($bed) { $v = 60 + 60 * $n; return New-Color $v $v $v }
        New-Color (96 + 28 * $n) (68 + 20 * $n) (40 + 14 * $n)
    }
}
Save-Floor 'MCDIRT' @()
$floors = [ordered]@{ '' = 50 }
$yaml = @(
    "# The level's floors (the flat plane, map plane 2: a tile's low byte is its floor), the pictures in"
    "# flats/. Indices 50 and up. Written by examples/tools/make-minecart-demo.ps1: MCDIRT is bare"
    "# ground, the rest the track, named for the sides of the tile it joins (MCEW east and west; two"
    "# pairs where a siding meets the loop)."
    'flats:'
    '  floor:'
    '    50: MCDIRT')
foreach ($join in $joins.Values | Sort-Object -Unique) {
    $index = 50 + $floors.Count
    $floors[$join] = $index
    Save-Floor "MC$join" ($join -split '_')
    $yaml += "    ${index}: MC$join"
}
[IO.File]::WriteAllText("$modDir\mapdefs\flats.yaml", ($yaml -join "`n") + "`n")      # no BOM, which the game's YAML reader refuses
"Wrote $modDir\mapdefs\flats.yaml"

$Tiles = [Collections.Hashtable]::new([StringComparer]::Ordinal)
$Tiles['#'] = @{ Plane0 = 29 }                                          # the brown cave's rock
$Tiles['.'] = @{ Plane0 = $Cavern; Flat = 50 }
$Tiles['a'] = @{ Plane0 = $Cavern; Flat = 50; Plane1 = 49 }             # ammo
$Tiles['h'] = @{ Plane0 = $Cavern; Flat = 50; Plane1 = 48 }             # first aid kit
$Tiles['P'] = @{ Plane0 = $Cavern; Flat = 50; Plane1 = 19 }             # the player start, facing north
$Tiles['|'] = @{ Plane0 = 91; Flat = 50 }                               # a door, passed north-south
$Tiles['X'] = @{ Plane0 = 21 }                                          # the elevator switch
$Tiles['E'] = @{ Plane0 = $Cavern; Plane1 = $CartEast }
$Tiles['W'] = @{ Plane0 = $Cavern; Plane1 = $CartWest }
foreach ($arrow in $arrows.Keys) { $Tiles[$arrow] = @{ Plane0 = $Cavern; Plane1 = $arrows[$arrow] } }

$planes = New-MapPlanes -Fill 29
Add-MapLayout $planes $Layout $Tiles $Left $Top
for ($y = 0; $y -lt $Layout.Count; $y++) {
    for ($x = 0; $x -lt $Layout[$y].Length; $x++) {
        $i = ($Top + $y) * 64 + $Left + $x
        if ($joins.ContainsKey("$x,$y")) { $planes[2][$i] = $floors[$joins["$x,$y"]] }
        if ($y -gt 14 -and $planes[0][$i] -eq $Cavern) { $planes[0][$i] = $StartRoom }
    }
}
Save-MapWad "$modDir\maps\MAP01.wad" 'MAP01' 'Minecart Demo' $planes
