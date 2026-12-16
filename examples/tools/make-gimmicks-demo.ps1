# Builds examples/mods/gimmicks-demo/maps/MAP01.wad, the Gimmicks Demo level, from the layout
# drawn below. Run it after changing the layout:
#
#   powershell -ExecutionPolicy Bypass -File examples/tools/make-gimmicks-demo.ps1
#
# The level is an ECWolf binary map (a WAD holding a MAP01 marker lump and a WDC3.1 PLANES
# lump) with PFWolf's six planes: walls/floors, objects, flats, wall heights, tags and light
# zones. Only walls/floors and objects are used.

$ErrorActionPreference = 'Stop'

# The layout, one character per tile, placed with its top-left corner at tile ($Left, $Top).
# Every tile outside it is plain wall. You start at the south end with the three power-ups,
# go north into the troopers' room (one with his back to the door, one facing it), then the
# hall where the informant runs for the alarm at its far corner, and reach the exit, where
# two guards wait for the alarm. The exit room shares the hall's area, since A_Alarm is heard
# in the areas the player's reaches, and its guards stand on ambush tiles, so it's the alarm
# that brings them, not a shot fired in the hall.
$Left = 20
$Top = 10
$Layout = @(
    '#######################'   # y=10
    '#######gEEEEX##########'   #      the exit room: two guards; the elevator switch (used from the west)
    '#######EEEEEg##########'
    '##########=############'   #      door
    '###IIIIIIIIIIIIIIIIIII#'   # y=14 the hall: the alarm at its north-west corner, the informant
    '###aIIIIIIIIIIIIIIIIII#'   #      at the far side, facing the door you come in by
    '###IIIIIIIIIIIIIIIIIII#'
    '###IIIIIIIIIIIIIIIIiII#'
    '###IIIIIIIIIIIIIIIIIII#'
    '##########=############'   # y=19 door
    '#######FFFFFFFF########'   # y=20 the troopers' room
    '#######FFFFFFFT########'   #      a trooper facing the door
    '#######FFFFFFFF########'
    '#######FFFtFFFF########'   #      a trooper with his back to it
    '#######FFFFFFFF########'
    '##########=############'   # y=25 door
    '########SSSSS##########'   # y=26 the start room: the power-ups
    '########mSnSf##########'
    '########SS+SS##########'   #      a first aid kit
    '########SSPSS##########'   #      the player start, facing north
    '#######################'   # y=30
)

# What each character puts on plane 0 (walls, doors and floor codes) and plane 1 (objects).
# Floor code 107 + n is area n (mapdefs floors), one per room, so a room's actors only wake once
# a door to it is open (but the exit room, in the hall's area); walls, doors and objects are mapdefs ids (pfwolf-pk3's mapdefs/wolf3d,
# and the mod's own things 560-566).
$Ambush = 106; $Hall = 109; $Troopers = 110; $Start = 111
# (Case matters: t and T are different tiles, and PowerShell's @{} ignores case)
$Tiles = New-Object System.Collections.Hashtable ([StringComparer]::Ordinal)
$Tiles['#'] = @{ Plane0 = 1 }                        # grey stone
$Tiles['E'] = @{ Plane0 = $Hall }                    # the exit room
$Tiles['g'] = @{ Plane0 = $Ambush; Plane1 = 111 }    # guard, standing, facing south, deaf to all but the alarm
$Tiles['X'] = @{ Plane0 = 21 }                       # elevator switch: ends the level
$Tiles['='] = @{ Plane0 = 91 }                       # a door, passed through north-south
$Tiles['I'] = @{ Plane0 = $Hall }
$Tiles['a'] = @{ Plane0 = $Hall; Plane1 = 566 }      # the alarm the informant runs for
$Tiles['i'] = @{ Plane0 = $Hall; Plane1 = 565 }      # the informant, facing south
$Tiles['F'] = @{ Plane0 = $Troopers }
$Tiles['t'] = @{ Plane0 = $Troopers; Plane1 = 563 }  # a flamethrower trooper facing north, his back to the door
$Tiles['T'] = @{ Plane0 = $Troopers; Plane1 = 564 }  # a flamethrower trooper facing south
$Tiles['S'] = @{ Plane0 = $Start }
$Tiles['m'] = @{ Plane0 = $Start; Plane1 = 560 }     # Morphine
$Tiles['n'] = @{ Plane0 = $Start; Plane1 = 561 }     # Night Eyes
$Tiles['f'] = @{ Plane0 = $Start; Plane1 = 562 }     # Focus
$Tiles['+'] = @{ Plane0 = $Start; Plane1 = 48 }      # a first aid kit
$Tiles['P'] = @{ Plane0 = $Start; Plane1 = 19 }      # player start, facing north
$Size = 64
$PlaneCount = 6
$planes = @()
for ($p = 0; $p -lt $PlaneCount; $p++) { $planes += , (New-Object 'uint16[]' ($Size * $Size)) }
for ($i = 0; $i -lt $Size * $Size; $i++) { $planes[0][$i] = 1 }

for ($row = 0; $row -lt $Layout.Count; $row++) {
    $line = $Layout[$row]
    if ($line.Length -ne $Layout[0].Length) { throw "Layout row $row is $($line.Length) wide, not $($Layout[0].Length)" }
    for ($col = 0; $col -lt $line.Length; $col++) {
        $ch = [string]$line[$col]
        if (!$Tiles.ContainsKey($ch)) { throw "Unknown layout character '$ch' at row $row, column $col" }
        $tile = $Tiles[$ch]
        $i = ($Top + $row) * $Size + $Left + $col
        $planes[0][$i] = $tile.Plane0
        if ($tile.Plane1) { $planes[1][$i] = $tile.Plane1 }
    }
}

# PLANES: "WDC3.1", map count, plane count, name length, name, width, height, then the planes
$ms = New-Object IO.MemoryStream
$bw = New-Object IO.BinaryWriter $ms
$bw.Write([Text.Encoding]::ASCII.GetBytes('WDC3.1'))
$bw.Write([int]1)
$bw.Write([uint16]$PlaneCount)
$bw.Write([uint16]16)
$name = New-Object byte[] 16
$title = 'Gimmicks Demo'
[Text.Encoding]::ASCII.GetBytes($title, 0, $title.Length, $name, 0) | Out-Null
$bw.Write($name)
$bw.Write([uint16]$Size)
$bw.Write([uint16]$Size)
foreach ($plane in $planes) { foreach ($value in $plane) { $bw.Write([uint16]$value) } }
$bw.Flush()
$planesLump = $ms.ToArray()

# A PWAD: header, the PLANES data, then the directory (the MAP01 marker, then PLANES)
$out = New-Object IO.MemoryStream
$w = New-Object IO.BinaryWriter $out
$w.Write([Text.Encoding]::ASCII.GetBytes('PWAD'))
$w.Write([int]2)
$w.Write([int](12 + $planesLump.Length))
$w.Write($planesLump)
foreach ($lump in @(@(12, 0, 'MAP01'), @(12, $planesLump.Length, 'PLANES'))) {
    $w.Write([int]$lump[0])
    $w.Write([int]$lump[1])
    $lumpName = New-Object byte[] 8
    [Text.Encoding]::ASCII.GetBytes($lump[2], 0, $lump[2].Length, $lumpName, 0) | Out-Null
    $w.Write($lumpName)
}
$w.Flush()

$mapsDir = Join-Path $PSScriptRoot '..\mods\gimmicks-demo\maps'
New-Item -ItemType Directory -Force $mapsDir | Out-Null
$path = Join-Path (Resolve-Path $mapsDir) 'MAP01.wad'
[IO.File]::WriteAllBytes($path, $out.ToArray())
"Wrote $path ($($out.Length) bytes)"
