# Builds examples/mods/two-weapons-demo: its weapons' pictures (sprites/*.png: the view frames, the
# pickups, the rocket and its blast), their status bar icons and the rifle's scope (graphics/*.png),
# their sounds (sounds/*.wav) and the level (maps/MAP01.wad). Run it after changing any of them:
#
#   powershell -ExecutionPolicy Bypass -File examples/tools/make-two-weapons-demo.ps1 [-MidnightAssault <midnight-assault.pk3>]
#
# The weapons' pictures and sounds are Midnight Assault's, taken out of its pk3 under this mod's
# own names (TW...), so they can't clash with another mod's.

param([string]$MidnightAssault = 'D:\projects\Wolf3D\Midnight Assault\midnight-assault.pk3')

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'example-mod-tools.ps1')
$modDir = Get-ModDir 'two-weapons-demo'
$spr = "$modDir\sprites"
$ma = Open-MidnightAssault $MidnightAssault

foreach ($old in @("$spr\*.png", "$modDir\graphics\TW*.png", "$modDir\sounds\*.wav")) { Remove-Item $old -ErrorAction SilentlyContinue }

# Copies Midnight Assault's sprite $From frames $Frames (letters, each frame's view 0) as this
# mod's sprite $To, frame for frame from $ToFirst on (A unless given)
function Copy-Frames([string]$From, [string]$Frames, [string]$To, [char]$ToFirst = 'A') {
    $i = 0
    foreach ($frame in $Frames.ToCharArray()) {
        $letter = [char]([int]$ToFirst + $i)
        Copy-MAPicture $ma "$From${frame}0.bmp" "$spr\$To${letter}0.png"
        $i++
    }
}

# The shotgun: in hand and firing, loading, on the floor, a box of shells
Copy-Frames 'SGUN' 'ABCDEFGH' 'TWSG'
Copy-Frames 'SGNR' 'ABCDEF' 'TWSR'
Copy-Frames 'SHOT' 'A' 'TWSP'
Copy-Frames 'SBOX' 'A' 'TWSB'
# The rifle: in hand, firing, working the bolt, on the floor, its rounds
Copy-Frames 'SNPG' 'A' 'TWRV'
Copy-Frames 'SNPF' 'ABCD' 'TWRF'
Copy-Frames 'SNPB' 'ABCDEFG' 'TWRB'
Copy-Frames 'SNIP' 'A' 'TWRP'
Copy-Frames 'SCLP' 'A' 'TWRA'
# The bazooka: in hand and firing, loading, on the floor, its rockets; the rocket and its blast
Copy-Frames 'BAZK' 'ABCDEF' 'TWBZ'
Copy-Frames 'BAZR' 'ABCDEFGHIJK' 'TWBR'
Copy-Frames 'BZKA' 'A' 'TWBP'
Copy-Frames 'RBOX' 'A' 'TWBA'
foreach ($view in 1..8) { Copy-MAPicture $ma "RCKTA$view.bmp" "$spr\TWRKA$view.png" }
Copy-Frames 'RCKT' 'BCD' 'TWRK' 'B'
# Wolf3D's pistol, lying on the floor: Midnight Assault's
Copy-Frames 'PIST' 'A' 'TWPP'

# Status bar icons (48x24) on the bar's blue, and the scope moved up to the middle of Wolf3D's view
$BarBlue = [Drawing.Color]::FromArgb(255, 0, 0, 164)
Save-MAIcon $ma 'SHOTA0.bmp' "$modDir\graphics\TWICSG.png" -Background $BarBlue
Save-MAIcon $ma 'SNIPA0.bmp' "$modDir\graphics\TWICRF.png" -Background $BarBlue
Save-MAIcon $ma 'BZKAA0.bmp' "$modDir\graphics\TWICBZ.png" -Background $BarBlue
Copy-MAPicture $ma 'ScopeOverlay.png' "$modDir\graphics\TWSCOPE.png" -ShiftY -20 -Fill ([Drawing.Color]::Black)

# Sounds (named in sounds/sound-seq.yaml)
$Sounds = [ordered]@{
    TWSHOT  = 'shotgun_fire.wav';       TWPUMP  = 'shotgun_pump.wav'
    TWSHELL = 'shotgun_load_shell.wav'; TWLDPMP = 'shotgun_load_pump.wav'
    TWRIFLE = 'sniper_fire.wav';        TWBOLT  = 'sniper_bolt.wav';     TWZOOM = 'sniper_use_scope.wav'
    TWBAZK  = 'bazooka_fire.wav';       TWBZLD  = 'bazooka_load.wav';    TWRKHIT = 'rocket_explode.wav'
    TWPKGUN = 'pickup_gun.wav';         TWPKBZ = 'pickup_bazooka.wav'
}
foreach ($name in $Sounds.Keys) { Copy-MAFile $ma $Sounds[$name] "$modDir\sounds\$name.wav" }
Close-MidnightAssault $ma

#
# THE LEVEL
#

# From the bottom up: the armory (the start, facing north: the pistol and one free place, and three
# weapons to choose from), the long hall (guards and SS far off, for the rifle), close quarters
# (dogs and guards round the pillars, for the shotgun), the store (a bazooka, a gatling gun and
# more ammo) and the last hall (SS in a knot), with the exit east of it
$Level = @(
    '################################'   # y=10
    '################################'
    '####ffffffffffffffffffff########'   # y=12 the last hall
    '####ffffoffZffffZffoffff#xxx####'
    '####fffffffffZZfffffffffExxxX###'   #      the exit room
    '####ffffoffZffffZffoffff#xxx####'
    '####ffffffffffffffffffff########'
    '#############D##################'   # y=17
    '########rrrrrrrrrrr#############'   #      the store
    '########rBrGrrrrMrr#############'   #      bazooka, gatling gun, a medkit
    '########rbrlrrrwqrr#############'   # y=20 rockets, a clip, shells, rifle rounds
    '#############D##################'
    '####cccccccccccccccccccc########'   # y=22 close quarters
    '####codcockccccccckcocdo########'
    '####cccccccccccccccccccc########'
    '####cockcodccccccdockcoc########'
    '####cccccccccccccccccccc########'
    '#############D##################'   # y=27
    '##########hhhhhhh###############'   # y=28 the long hall
    '##########hZhhhZh###############'
    '##########ohhhhho###############'
    '##########hhHhHhh###############'
    '##########hhhhhhh###############'
    '##########hhhhhhh###############'
    '##########ohhhhho###############'
    '##########hhhhhhh###############'
    '##########hhhhhhh###############'
    '##########hhhhhhh###############'
    '##########ohhhhho###############'
    '##########hhhhhhh###############'
    '##########hhhhhhh###############'
    '#############D##################'   # y=41
    '########sssssssssss#############'   # y=42 the armory
    '########sSsAsssRsss#############'   #      shotgun, machine gun, rifle...
    '########stsasssusss#############'   #      ...and their ammo
    '########sssssssssss#############'
    '########sssssPsssss#############'   # y=46 the start
    '################################'
)
$Armory = 108; $Hall = 109; $Close = 110; $Store = 111; $Last = 112; $Exit = 113
$Tiles = [Collections.Hashtable]::new([StringComparer]::Ordinal)
$Tiles['#'] = @{ Plane0 = 1 }
$Tiles['D'] = @{ Plane0 = 91 }
$Tiles['E'] = @{ Plane0 = 90 }
$Tiles['s'] = @{ Plane0 = $Armory }
$Tiles['P'] = @{ Plane0 = $Armory; Plane1 = 19 }
$Tiles['S'] = @{ Plane0 = $Armory; Plane1 = 1000 }        # shotgun
$Tiles['t'] = @{ Plane0 = $Armory; Plane1 = 1001 }        # shells
$Tiles['A'] = @{ Plane0 = $Armory; Plane1 = 50 }          # machine gun
$Tiles['a'] = @{ Plane0 = $Armory; Plane1 = 49 }          # a clip
$Tiles['R'] = @{ Plane0 = $Armory; Plane1 = 1002 }        # scoped rifle
$Tiles['u'] = @{ Plane0 = $Armory; Plane1 = 1003 }        # rifle rounds
$Tiles['h'] = @{ Plane0 = $Hall }
$Tiles['Z'] = @{ Plane0 = $Hall; Plane1 = 129 }           # SS facing south
$Tiles['H'] = @{ Plane0 = $Hall; Plane1 = 111 }           # guard facing south
$Tiles['o'] = @{ Plane0 = $Close; Plane1 = 30 }           # white column
$Tiles['c'] = @{ Plane0 = $Close }
$Tiles['d'] = @{ Plane0 = $Close; Plane1 = 134 }          # dog
$Tiles['k'] = @{ Plane0 = $Close; Plane1 = 111 }          # guard facing south
$Tiles['r'] = @{ Plane0 = $Store }
$Tiles['B'] = @{ Plane0 = $Store; Plane1 = 1004 }         # bazooka
$Tiles['b'] = @{ Plane0 = $Store; Plane1 = 1005 }         # rockets
$Tiles['G'] = @{ Plane0 = $Store; Plane1 = 51 }           # gatling gun
$Tiles['l'] = @{ Plane0 = $Store; Plane1 = 49 }           # a clip
$Tiles['M'] = @{ Plane0 = $Store; Plane1 = 48 }           # a medkit
$Tiles['w'] = @{ Plane0 = $Store; Plane1 = 1001 }         # shells
$Tiles['q'] = @{ Plane0 = $Store; Plane1 = 1003 }         # rifle rounds
$Tiles['f'] = @{ Plane0 = $Last }
$Tiles['x'] = @{ Plane0 = $Exit }
$Tiles['X'] = @{ Plane0 = 21 }                            # the elevator
$planes = New-MapPlanes
Add-MapLayout $planes $Level $Tiles 16 10
# The columns and SS above are laid with one room's floor code; each takes its own room's
foreach ($char in 'o', 'Z') {
    foreach ($tile in Find-LayoutTiles $Level $char 16 10) {
        $planes[0][$tile.Index] = if ($tile.Y -lt 17) { $Last } elseif ($tile.Y -lt 27) { $Close } else { $Hall }
    }
}
Save-MapWad "$modDir\maps\MAP01.wad" 'MAP01' 'Two Weapons' $planes
