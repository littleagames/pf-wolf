# Builds examples/mods/rooftops-demo: its dusk sky (graphics/RTSKY.png) and its level
# (maps/MAP01.wad). Run it after changing either:
#
#   powershell -ExecutionPolicy Bypass -File examples/tools/make-rooftops-demo.ps1
#
# The level is on story 3 (game-info `story`): the player walks the roofs of 2-story buildings
# (game-info `wall-height: 2`, so a plain wall is a block from the ground up to the player's
# floor) with a street two stories below. The height plane (plane 3) gives the rest their blocks:
# a start story in bits 8-11, a stop in bits 0-3, and a second block above the first in bits
# 12-15 (start) and 4-7 (stop). 0x4152 is stories 1 to 2 and 4 to 5.

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'example-mod-tools.ps1')
$modDir = Get-ModDir 'rooftops-demo'

#
# THE SKY: dusk over a city, 512x128 (going round the view twice); a skyline of far towers
# along the bottom with a few lit windows
#

Save-Picture "$modDir\graphics\RTSKY.png" 512 128 {
    param($x, $y)
    # the far skyline: blocks of towers, each its own height, repeating every 512 pixels
    $block = [int][Math]::Floor($x / 16)
    $tower = 92 + (($block * 37) % 23) - (($block * 11) % 7) * 2
    if ($y -ge $tower) {
        $lit = (($x % 16) -in 3, 4, 10, 11) -and (($y - $tower) % 6 -in 2, 3) -and ((($block * 7 + $y) % 5) -eq 0)
        if ($lit) { return New-Color 230 200 110 }
        return New-Color 28 26 38
    }
    # the sky: deep blue overhead to orange at the horizon, with a few streaks of cloud (strong
    # colors: a dull dark blue would snap to the palette's grey)
    $t = $y / 127
    $a = 2 * [Math]::PI * $x / 512
    $cloud = [Math]::Max(0, [Math]::Sin(3 * $a + 0.08 * $y) * [Math]::Sin(7 * $a - 0.05 * $y) - 0.55)
    New-Color (16 + 240 * [Math]::Pow($t, 2) + 80 * $cloud) (24 + 120 * [Math]::Pow($t, 2.5) + 50 * $cloud) (150 - 110 * $t + 30 * $cloud)
}

#
# THE LEVEL
#
# The brick roofs on the west ('r'), the street below ('.'), a wooden bridge over it ('b') with a
# rail on its north side ('h'), and the blue building on the east, entered by a window ('w'): its upper story is
# open ('i': a floor block up to the player's floor, a ceiling block over it), and a door ('D')
# leads out onto the grey terrace ('R'), with the exit switch ('E') and a crate ('C') that
# pushes along the terrace on its own story, leaving the roof under it. A tower ('T') stands at
# the corner and a sign hangs over the brick roofs ('o'), a vase standing on it ('O').
#
# Guards walk the street, two stories down: one on watch ('g') and one patrolling up and down it
# ('G', turned at 'v' and '^'). Things stand on the floor under them, so a thing on the street is
# on story 1 by itself; the vase on the sign is set on story 5 (plane 6, Story). From the bridge's
# open south side the player and the guards see (and shoot) each other; the parapets hide the
# roofs from the street.
#
# The bridge's south side has no rail, so the street shows below it. Step off and you fall to the
# street, two stories down (game-info fall-damage: 10 for the second story); the north rail and
# the parapets round the roofs (blocks solid on story 3) keep you on where there's no need to fall.

$Level = @(
    '##########################'   # y=24
    '#pppppppp...v..WWWWWWWWTT#'   #      the patrol turns south
    '#rrrrrrrp.g....WiiiiiiWTT#'   #      a guard on watch in the street, facing west
    '#rPrrrrrphhhhhhWiiiiiiDRR#'   #      the player start, facing east; the terrace door
    '#rrrrrrrrbbbbbbwiiiiiiWRE#'   # y=28 the bridge, into the window; the exit switch
    '#rrrrrrrL....2USiiiiiiWRR#'   #      no rail on the bridge's south side: see below; a ladder up; stairs (2); the lift and its switch
    '#rrrrOrrl...G1.WiiiiiiWRC#'   #      the sign and its vase; a patrolling guard; the crate; a ladder down; stairs (1)
    '#rrrrrrrp......WWWwWWWWRR#'
    '#pppppppp...^..ppppppppRR#'   #      the patrol turns north
    '##########################'   # y=33
)

$Roof = 1                # flats: floor index 1 (grey stone) on the roofs
$Wood = 3 * 256 + 3      # floor and ceiling index 3 (wood): the bridge, the building's upper story
$Tiles = [Collections.Hashtable]::new([StringComparer]::Ordinal)
$Tiles['#'] = @{ Plane0 = 17; Height = 5 }                         # brick, up to story 5, round the level
$Tiles['p'] = @{ Plane0 = 17; Height = 3; Flat = $Roof }           # a parapet: a story over the roof
$Tiles['r'] = @{ Plane0 = 17; Flat = $Roof }                       # a brick roof (the level's 2 stories)
$Tiles['L'] = @{ Plane0 = 17; Height = 3; Flat = $Roof; Plane1 = 451; Story = 1 }   # a parapet with a ladder up it from the street (trigger 451, only on story 1)
$Tiles['l'] = @{ Plane0 = 17; Height = 3; Flat = $Roof; Plane1 = 452 }   # a parapet with a ladder down from the roof (trigger 452)
# A lift from the street up to the bridge's east end: its tile tagged 9; its switch an elevator
# panel on the blue building's wall beside it, at street level (patch 1, patches.yaml: A_Lift on its
# tile's tag, 9), which guards use too
$Tiles['U'] = @{ Plane0 = 108; Tag = 9 }
$Tiles['S'] = @{ Plane0 = 8 + 1 * 256; Height = 5; Tag = 9 }
# Stairs up to the bridge: two ramps rising north (floor index 4, flats ramps:), the first from the
# street, the second from a block a story high, coming out on the bridge's deck
$Tiles['1'] = @{ Plane0 = 108; Flat = 4 }
$Tiles['2'] = @{ Plane0 = 108; Flat = 4; Height = 1 }
$Tiles['P'] = @{ Plane0 = 17; Flat = $Roof; Plane1 = 20 }          # the player start, facing east
$Tiles['o'] = @{ Plane0 = 28; Flat = $Roof; Height = 0x4042 }      # a roof, and a sign over it on story 4
$Tiles['.'] = @{ Plane0 = 108 }                                    # the street, two stories down
$Tiles['h'] = @{ Plane0 = 108; Flat = $Wood; Height = 0x0303 }     # a rail over the street, on story 3
$Tiles['b'] = @{ Plane0 = 108; Flat = $Wood; Height = 0x0202 }     # the bridge: a block on story 2, its top the floor
$Tiles['W'] = @{ Plane0 = 8; Height = 5 }                          # the blue building, 5 stories
$Tiles['w'] = @{ Plane0 = 8; Height = 0x4052 }                     # a window: wall but for story 3
$Tiles['i'] = @{ Plane0 = 109; Flat = $Wood; Height = 0x4152 }     # its upper story: floor 1-2, ceiling 4-5
$Tiles['D'] = @{ Plane0 = 90; Height = 5 }                         # a door out, its lintel up to story 5
$Tiles['T'] = @{ Plane0 = 1; Height = 7 }                          # the tower
$Tiles['R'] = @{ Plane0 = 1; Flat = $Roof }                        # the grey terrace (a roof)
$Tiles['E'] = @{ Plane0 = 21; Height = 3 }                         # the exit switch, on the player's story
$Tiles['C'] = @{ Plane0 = 12; Height = 3; Flat = $Roof; Plane1 = 450 }   # a crate: the mod's pushwall trigger 450
$Tiles['O'] = @{ Plane0 = 28; Flat = $Roof; Height = 0x4042; Plane1 = 35; Story = 5 }   # the sign, a vase (35) on top of it: story 5
$Tiles['g'] = @{ Plane0 = 108; Plane1 = 110 }                      # a guard standing in the street, facing west
$Tiles['G'] = @{ Plane0 = 108; Plane1 = 113 }                      # a guard patrolling, setting off north
$Tiles['v'] = @{ Plane0 = 108; Plane1 = 96 }                       # a patrol point: turn south
$Tiles['^'] = @{ Plane0 = 108; Plane1 = 92 }                       # a patrol point: turn north
$planes = New-MapPlanes -Count 7
Add-MapLayout $planes $Level $Tiles 18 24
Save-MapWad "$modDir\maps\MAP01.wad" 'MAP01' 'Rooftops' $planes
