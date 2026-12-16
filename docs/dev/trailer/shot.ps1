# Starts a shot of the trailer (docs/dev/trailer-outline.md) ready to film: the right game, mod and
# level, standing in the right place, with no status bar, messages or music.
#
#   docs\dev\trailer\shot.ps1            lists the shots
#   docs\dev\trailer\shot.ps1 3.4        starts one
#
# In the game, T takes the shot again from the top, and G does what the shot's list line says.
#
# Your own settings and saves are never touched: each run has fresh settings of its own in
# artifacts\trailer\config, with your controls and mouse speed copied into them. The editor has only
# one settings file, so yours is put back when the editor closes.

param(
    # The shot's number in the outline (3.4). Without one, the shots are listed
    [string]$Shot,
    # The folder of the PFWolf to film (PFWolf.exe and pfwolf.pk3 in it). Film everything on the
    # build people will download. Default: this checkout's x64 Release build
    [string]$Build,
    # The folder of the PFWolf Editor to film. Default: the newest one built in this checkout
    [string]$Editor,
    # The folder with the games' data files. Default: this checkout's x64 Debug build's
    [string]$Data,
    # Somewhere else to begin, as x,y or x,y,angle (tiles; 0 east, 90 north). `where` in the
    # console (`) tells you where you are
    [string]$Start,
    # Another level than the shot's, from its own start unless -Start says where
    [string]$Map,
    # More console commands to run as each take begins, separated by ;
    [string]$Run,
    # A multiplayer shot: join the game at this address instead of hosting it
    [string]$Join,
    # A multiplayer shot: one copy of the game on its own, with players who stand still, for framing
    [switch]$Solo,
    # Returns the started process, for scripts
    [switch]$PassThru
)

$ErrorActionPreference = 'Stop'
$Root = (Resolve-Path "$PSScriptRoot\..\..\..").Path
$Work = "$Root\artifacts\trailer"
$Mods = "$Root\examples\mods"

#
# THE SHOTS
#
# Do      what to film
# Game    the game (wolf3d when left out)
# Mod     the example mods to load
# Map     the level (MAP01 when left out)
# At      where the take begins: x,y,angle
# Take    console commands as each take begins
# G       console commands the G key runs, and GDoes, what that looks like
# Hands   $false: no weapon in view
# Bystander  $true: nobody is against you (bystander-mod, made for faction-demo)
# Classic 4:3 at 320x200 with the status bar, as Wolf3D was
# Net     a multiplayer shot: the game mode, and Who, how many players
# Edit    an editor shot: the mods to open (copies, so the examples can't be changed by mistake)

$Shots = [ordered]@{
    '1.1'  = @{ Do = 'Shots 1.1 and 1.2 in one take: walk to the door, open it, one guard, one pistol shot'
                Classic = $true }
    '1.3'  = @{ Do = 'Open the gatehouse door, walk out, look up the wall'
                Mod = 'tall-walls-demo'; At = '31,39,90'; Hands = $false }

    '2.1'  = @{ Do = 'Hold still: the sky, for the logo'
                Mod = 'tall-walls-demo'; At = '31,36,90'; Take = 'pitch 20'; Hands = $false }
    '2.2a' = @{ Do = 'Wolfenstein 3D, one second'; Map = 'MAP03'; At = '28,26,0' }
    '2.2b' = @{ Do = 'Spear of Destiny, one second'; Game = 'spear'; Map = 'MAP18'; At = '31,36,90' }
    '2.2c' = @{ Do = 'Blake Stone, one second'; Game = 'blake'; Map = 'MAP02'; At = '51,10,250' }
    '2.2d' = @{ Do = 'Planet Strike, one second'; Game = 'planetstrike' }

    '3.1'  = @{ Do = 'Straight ahead: under the arch and on to the gate'
                Mod = 'tall-walls-demo'; At = '22,31,45'; Hands = $false }
    '3.2'  = @{ Do = 'Walk in toward the well, tilt up through the skylight'
                Mod = 'architecture-demo'; At = '9,34,90'; Hands = $false }
    '3.3'  = @{ Do = 'Across the bridge, clouds below'
                Mod = 'pits-demo'; At = '31,22,90'; Hands = $false }
    '3.4'  = @{ Do = 'Back along the bridge between the roofs, the street below on the left'
                Mod = 'rooftops-demo'; At = '31,28,200'; Take = 'pitch -10'; Hands = $false }
    '3.5'  = @{ Do = 'Open the gatehouse door and walk out into the storm'
                Mod = 'weather-demo'; At = '29,37,90'; Hands = $false }
    '3.6'  = @{ Do = 'Out of the barn into the snow'
                Mod = 'weather-demo'; Map = 'MAP02'; At = '24,30,0'; Hands = $false
                G = 'weather blizzard'; GDoes = 'a blizzard, if the squall has died down' }
    '3.7'  = @{ Do = 'Into a dark room, fire at the guard'
                Mod = 'moody-lights'; Map = 'MAP16'; At = '38,24,90'; Take = 'notarget 1'
                G = 'notarget 0'; GDoes = 'the guards see you (they don''t until then)' }
    '3.8'  = @{ Do = 'Past the braziers and the fountain'
                Mod = 'particles-demo'; At = '25,29,200'; Hands = $false
                Take = 'lua game.drawtext = function() end' }       # the mod's own particle counter, off
    '3.9'  = @{ Do = 'Pan from the west emblem (64x64) to the east one (256x256). Needs a build newer than 0.9.5'
                Mod = 'hires-demo'; At = '31,29,150'; Hands = $false }

    '4.1'  = @{ Do = 'Shotgun, guard at close range'
                Mod = 'arsenal-demo'; At = '26,38,180'; Take = 'give Shotgun; give Shells 50; press slot7 3; notarget 1'
                G = 'notarget 0'; GDoes = 'the guards see you (they don''t until then)' }
    '4.2'  = @{ Do = 'Hold Z to zoom in, one shot'
                Mod = 'arsenal-demo'; At = '30,33,90'; Take = 'give ScopedRifle; give RifleRounds 30; press slot9 3; notarget 1'
                G = 'notarget 0'; GDoes = 'the guards see you (they don''t until then)' }
    '4.3'  = @{ Do = 'Bazooka into the knot of guards'
                Mod = 'arsenal-demo'; At = '30,33,90'; Take = 'give Bazooka; give Rockets 10; press slot8 3; notarget 1'
                G = 'notarget 0'; GDoes = 'the guards see you (they don''t until then)' }
    '4.4'  = @{ Do = 'Space opens the door; drive out, fire the cannon, then run a guard down'
                Mod = 'vehicles-demo'; At = '16,25,180'; Take = 'use; wait 10; tp 18 24 0; msg_clear' }
    '4.5a' = @{ Do = 'Shoot the glass out'
                Mod = 'destructible-demo'; At = '23,26,90'; Take = 'give MachineGun; give ammo' }
    '4.5b' = @{ Do = 'Shoot the cracked wall until it crumbles'
                Mod = 'destructible-demo'; At = '28,25,0'; Take = 'give MachineGun; give ammo' }
    '4.6'  = @{ Do = 'From behind the guards and SS: press G, and they and the mutants go for each other. Nobody minds you'
                Mod = 'faction-demo'; Bystander = $true; At = '22,16,0'; Take = 'notarget 1'
                G = 'notarget 0'; GDoes = 'the fight starts' }
    '4.7'  = @{ Do = 'Drop a guard, let the medic get him back up'
                Mod = 'medic-demo'; At = '29,23,55'; Take = 'notarget 1'
                G = 'notarget 0'; GDoes = 'the guards see you (they don''t until then)' }
    '4.8'  = @{ Do = 'Space starts the pipe puzzle. Finish it and the closet opens'
                Mod = 'puzzles-demo'; At = '17,32,90' }
    '4.9'  = @{ Do = 'The Warden enrages and fires double rockets at you. Hold the last frame for 5.1'
                Mod = 'boss-demo'; At = '35,32,113'; Take = 'give GatlingGun; give ammo'
                G = "lua for _,a in ipairs(game.actors('Warden')) do a:jump('Enrage') end"; GDoes = 'the Warden enrages' }

    '5.2'  = @{ Do = 'The Warden''s arena (MAP01) in the editor'; Edit = @('boss-demo') }

    '6.1'  = @{ Do = 'Shots 6.1 to 6.5, up to the F5 key: New level, then build it. Save it as MAP01 into "my-level"'
                Edit = @('my-level') }
    '6.5'  = @{ Do = 'The level you built, in the game. Use -Start to stand where the editor''s 3D view was'
                Own = 'my-level' }
    '6.6'  = @{ Do = 'The eight windows: F6, Ctrl+Shift+A, F8, Ctrl+Shift+M, Ctrl+Shift+F, F12, F9, Ctrl+Shift+D'
                Edit = @('fonts-demo', 'boss-demo', 'my-level') }
    '6.7'  = @{ Do = 'The stand-alone game running'
                Game = 'standalone-demo'; Mod = 'standalone-demo' }

    '7.1'  = @{ Do = 'The lobby filling up'; Net = 'deathmatch'; Who = 4 }
    '7.2'  = @{ Do = 'Two players through one door'; Net = 'coop'; Who = 2 }
    '7.3'  = @{ Do = 'A kill in the middle of Four Corners'; Net = 'deathmatch'; Who = 4; Map = 'DM01' }
    '7.4'  = @{ Do = 'Run the flag home on Twin Keeps'; Net = 'ctf'; Who = 4; Map = 'AR01'; Mod = 'arena-demo' }
    '7.5'  = @{ Do = 'A wave comes in on Twin Keeps'; Net = 'horde'; Who = 4; Map = 'AR01'; Mod = 'arena-demo' }
    '7.6'  = @{ Do = 'A hunter creeps past a barrel in The Storerooms, and the barrel moves'; Net = 'prop-hunt'; Who = 4; Map = 'PH01' }

    '8.1'  = @{ Do = 'Open the fort door, hold a beat, fire one shot, then the chain gun'
                Mod = 'swarm-demo'; Map = 'MAP03'; At = '8,128,0' }
}

function Get-ShotNote([string]$Id) {
    $s = $Shots[$Id]
    $with = if ($s.Edit) { 'editor' } else { (@($s.Game) + @($s.Mod) + @($s.Own) + @($s.Map) | Where-Object { $_ } | Select-Object -Unique) -join ' ' }
    if (-not $with) { $with = 'wolf3d MAP01' }
    [pscustomobject]@{ Shot = $Id; With = $with; Do = $s.Do + $(if ($s.G) { " [G: $($s.GDoes)]" }) }
}

if (-not $Shot) {
    $Shots.Keys | ForEach-Object { Get-ShotNote $_ } | Format-Table -AutoSize -Wrap
    'Not here: 5.1 (the last frame of 4.9), 8.2 (leftovers) and 8.3 (the end card).'
    return
}

# Shots filmed as part of another
$Aliases = @{ '1.2' = '1.1'; '2.2' = '2.2a'; '4.5' = '4.5a'; '6.2' = '6.1'; '6.3' = '6.1'; '6.4' = '6.1' }
if ($Aliases.ContainsKey($Shot)) { $Shot = $Aliases[$Shot] }
if (-not $Shots.Contains($Shot)) { throw "There's no shot $Shot here. Run shot.ps1 with nothing after it for the list." }
$S = $Shots[$Shot]

# An argument for a command line: quoted when it has spaces
function Format-Arg([string]$Text) { if ($Text -match '[\s;]') { '"' + $Text + '"' } else { $Text } }

# The mod the trailer's level is built in (6.1), with the trailer's song in it for the song editor
$OwnMod = "$Work\my-level"
if (-not (Test-Path "$OwnMod\modinfo.yaml")) {
    New-Item -ItemType Directory -Force "$OwnMod\music", "$OwnMod\maps" | Out-Null
    [IO.File]::WriteAllText("$OwnMod\modinfo.yaml", "name: My Level`r`nversion: `"1.0`"`r`ngame-packs: [wolf3d]`r`n")
    Copy-Item "$PSScriptRoot\PFTRAIL1.imf" "$OwnMod\music"
}

#
# THE GAME'S FOLDER: the build's pfwolf.pk3 and the data files, with no settings files in it
#

if (-not $Build) { $Build = "$Root\PFWolf\bin\x64\Release\net10.0" }
if (-not $Data) { $Data = "$Root\PFWolf\bin\x64\Debug\net10.0" }
$Exe = Join-Path $Build 'PFWolf.exe'
if (-not (Test-Path $Exe)) { throw "There's no PFWolf.exe in $Build. Build it (dotnet build PFWolf/PFWolf.csproj -c Release -p:Platform=x64), or give -Build a folder that has one." }
$Folder = "$Work\game"
New-Item -ItemType Directory -Force $Folder | Out-Null
$files = @(Get-Item (Join-Path $Build 'pfwolf.pk3')) + @(Get-ChildItem $Data -File | Where-Object { $_.Extension -match '^\.(WL6|SOD|BS6|VSI)$' })
foreach ($file in $files) {
    $copy = Get-Item "$Folder\$($file.Name)" -ErrorAction SilentlyContinue
    if (-not $copy -or $copy.LastWriteTime -ne $file.LastWriteTime -or $copy.Length -ne $file.Length) { Copy-Item $file.FullName $Folder }
}

#
# AN EDITOR SHOT
#

if ($S.Edit) {
    if (-not $Editor) {
        $found = Get-ChildItem "$Root\PFWolf.Editor\bin" -Recurse -Filter PFWolf.Editor.exe | Sort-Object LastWriteTime -Descending | Select-Object -First 1
        if (-not $found) { throw "There's no PFWolf.Editor.exe built. Build it, or give -Editor a folder that has one." }
        $Editor = $found.DirectoryName
    }
    $open = foreach ($mod in $S.Edit) {
        if ($mod -eq 'my-level') { $OwnMod; continue }
        New-Item -ItemType Directory -Force "$Work\mods" | Out-Null
        if (-not (Test-Path "$Work\mods\$mod")) { Copy-Item "$Mods\$mod" "$Work\mods\$mod" -Recurse }
        "$Work\mods\$mod"
    }
    Copy-Item $Exe $Folder -Force       # so the editor's Play knows there's a game here (it runs the one beside the data)
    $arguments = @('--nosplash', $Folder) + $open | ForEach-Object { Format-Arg $_ }

    # The editor has one settings file, and remembers the folder and mods it was given in it. So yours
    # is kept first (unless it's still a shot's), and a hidden helper puts it back once the editor closes
    $settings = "$env:APPDATA\PFWolf\Editor\editor.json"
    $kept = "$Work\editor.json.yours"
    if ((Test-Path $settings) -and (Get-Content $settings -Raw | ConvertFrom-Json).GameFolder -ne $Folder) { Copy-Item $settings $kept -Force }

    $process = Start-Process (Join-Path $Editor 'PFWolf.Editor.exe') -ArgumentList $arguments -WorkingDirectory $Editor -PassThru
    if (Test-Path $kept) {
        $helper = "Wait-Process -Id $($process.Id) -ErrorAction SilentlyContinue; Copy-Item -LiteralPath '$($kept -replace "'", "''")' -Destination '$($settings -replace "'", "''")' -Force"
        $encoded = [Convert]::ToBase64String([Text.Encoding]::Unicode.GetBytes($helper))
        Start-Process powershell -WindowStyle Hidden -ArgumentList '-NoProfile', '-EncodedCommand', $encoded
    }
    "Shot ${Shot}: $($S.Do)"
    "Open in the editor: $($open -join ', ')"
    if ($PassThru) { $process }
    return
}

#
# ITS SETTINGS: written from scratch each time, with your controls
#

$game = if ($S.Game) { $S.Game } else { 'wolf3d' }
$UserFolders = @{ wolf3d = 'Wolfenstein3D'; spear = 'SpearOfDestiny'; blake = 'BlakeStone'; planetstrike = 'PlanetStrike' }
$mine = "$env:APPDATA\PFWolf\$(if ($UserFolders[$game]) { $UserFolders[$game] } else { 'Wolfenstein3D' })\configs"
$Config = "$Work\config"
New-Item -ItemType Directory -Force $Config, "$Work\saves", "$Work\demos" | Out-Null
Get-ChildItem $Config -File | Remove-Item
if (Test-Path "$mine\controls.cfg") { Copy-Item "$mine\controls.cfg" $Config }

# Your mouse speed, from your config.cfg (it's always at the same place in the file)
$mouseSpeed = 5
if (Test-Path "$mine\config.cfg") {
    $bytes = [IO.File]::ReadAllBytes("$mine\config.cfg")
    if ($bytes.Length -ge 715) { $mouseSpeed = [BitConverter]::ToInt32($bytes, 711) }
}

# config.cfg, as GameEngineManager.WriteConfigData lays it out
$ms = New-Object IO.MemoryStream
$w = New-Object IO.BinaryWriter $ms
$w.Write([uint16]0xfefa)
$w.Write((New-Object byte[] (7 * 66 + 3)))              # no high scores; the original's sound modes
$w.Write([byte]1); $w.Write([byte]1)                    # mouse and controller on
$w.Write((New-Object byte[] (6 + 58 * 4)))              # unused, and where the controls used to be
$w.Write([int]$(if ($S.Classic) { 20 } else { 21 }))    # the view: 21 has no status bar, 20 has one and no border
$w.Write([int]$mouseSpeed)
$w.Write([byte]1)                                       # the console pauses the game
$w.Write([int]0); $w.Write([byte]0); $w.Write([byte]0); $w.Write([byte]0); $w.Write([int]0)     # the automap
$w.Write([byte]7)                                       # every sound device on, music (8) off
$w.Write([byte]10); $w.Write([byte]10)                  # volumes, 0 to 10
$w.Write([byte]$(if ($S.Classic) { 2 + 4 } else { 2 })) # vsync, and 4:3 for the classic one
$w.Write([byte]1)                                       # 320x200 times this, when not matching the window
$w.Write([uint16]$(if ($S.Classic) { 1440 } else { 1920 })); $w.Write([uint16]1080)
$w.Write([byte]0)                                       # sharp pixels
$w.Write([byte]0); $w.Write([byte]0); $w.Write([byte]0); $w.Write([byte]0)      # autosave, messages, automap stats, scores
$w.Write([byte]$(if ($S.Classic) { 0 } else { 1 }))     # draw at the window's own size
$w.Write([uint16]0); $w.Write([uint16]0); $w.Write([uint16]0)
$options = 1, 0, 0, 0, 2, 2, 0, 1, 0, 1, 1, 2, 0, 1, 2  # Game Options (Configuration/GameOptions.cs): 2 leaves it as the game has it
$w.Write([byte]$options.Count); $options | ForEach-Object { $w.Write([byte]$_) }
$w.Write([byte]0); $w.Write([uint16]0)                  # frame rate uncapped, at the display's rate
$w.Write([byte]3)                                       # particles High
$w.Flush()
[IO.File]::WriteAllBytes("$Config\config.cfg", $ms.ToArray())

$modPaths = @($S.Mod | Where-Object { $_ } | ForEach-Object { "$Mods\$_" })
if ($S.Own) { $modPaths += $OwnMod }
if ($S.Net -and (Test-Path "$Build\mods\multiplayer.pk3")) { $modPaths = @("$Build\mods\multiplayer.pk3") + $modPaths }
if ($S.Hands -eq $false) { $modPaths += "$PSScriptRoot\camera-mod" }
if ($S.Bystander) { $modPaths += "$PSScriptRoot\bystander-mod" }

$arguments = @('--game', $game, '--nowait', '--windowed', '--configdir', $Config, '--savedir', "$Work\saves", '--demodir', "$Work\demos")
if ($modPaths) { $arguments += @('--file') + $modPaths }

#
# WITH OTHERS: the lobby, where the host picks the mode and the arena
#

if ($S.Net -and -not $Solo) {
    # Addresses are kept off the screen (Streamer Mode), and your router is left alone
    $name = 'Player'
    if (Test-Path "$mine\multiplayer.cfg") {
        $line = Get-Content "$mine\multiplayer.cfg" | Where-Object { $_ -match '^name (.+)' } | Select-Object -First 1
        if ($line) { $name = $line.Substring(5) }
    }
    [IO.File]::WriteAllLines("$Config\multiplayer.cfg", @("name $name", 'open-port false', 'streamer-mode true'))
    $arguments += if ($Join) { @('--join', $Join) } else { @('--host') }
    $process = Start-Process $Exe -ArgumentList ($arguments | ForEach-Object { Format-Arg $_ }) -WorkingDirectory $Folder -PassThru
    "Shot ${Shot}: $($S.Do)"
    if (-not $Join) {
        "In the lobby pick: $($S.Net)$(if ($S.Map) { ", $($S.Map)" }). The others run: shot.ps1 $Shot -Join <your address>"
        'To frame it alone first, add -Solo.'
    }
    if ($PassThru) { $process }
    return
}

#
# ONE PLAYER: straight into the level. The commands of a take are one line, so `wait` holds back all of it
#

$level = if ($Map) { $Map } elseif ($S.Map) { $S.Map } else { 'MAP01' }
$at = if ($Start) { $Start } elseif (-not $Map) { $S.At }       # another level begins at its own start
$take = @('wait 5', 'god 2')
if ($S.Hands -eq $false) { $take += 'give CameraHands' }
if ($at) { $take += "tp $($at -replace ',', ' ')" }
if ($S.Net) {
    for ($i = 1; $i -lt $S.Who; $i++) { $take += 'addplayer' }
    $take += "gamemode $($S.Net)"
}
if ($S.Take) { $take += $S.Take }
if ($Run) { $take += $Run }
[IO.File]::WriteAllText("$Config\take.cfg", ($take -join '; ') + "`r`n")

$binds = @("bind T `"map $level; exec take.cfg`"")
if ($S.G) { $binds += "bind G `"$($S.G)`"" }
[IO.File]::WriteAllLines("$Config\autoexec.cfg", $binds)

$arguments += @('--cheats', '--warp', $level, '--skill', '3', '--exec', 'exec take.cfg')
$process = Start-Process $Exe -ArgumentList ($arguments | ForEach-Object { Format-Arg $_ }) -WorkingDirectory $Folder -PassThru
"Shot ${Shot}: $($S.Do)"
"T takes it again$(if ($S.G) { "; G: $($S.GDoes)" })."
if ($PassThru) { $process }
