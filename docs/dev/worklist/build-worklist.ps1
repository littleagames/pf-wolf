# Builds items.json for the work list page (index.html beside this) from the Markdown lists:
# docs/dev/release-tests.md (the next release's short list),
# docs/dev/todo.md, docs/dev/manual-testing.md put into docs/dev/test-plan.md's sessions, and each
# -GameFolders folder's TO-DO.md and TEST-PLAN.md.
#
# An item's id is a hash of its text, so ticks survive items moving, but not their text changing.
param(
    [string]$OutDir = $PSScriptRoot,
    [string]$Since = 'v0.9.5-beta',      # Tests not in this tag's manual-testing.md count as new
    [string[]]$GameFolders = @(),
    [string]$Git = 'git'
)
$ErrorActionPreference = 'Stop'
$utf8 = New-Object Text.UTF8Encoding($false)
[Console]::OutputEncoding = $utf8
$docs = Split-Path $PSScriptRoot
$sha = [Security.Cryptography.SHA1]::Create()

function Get-ItemId([string]$prefix, [string]$text) {
    $plain = ($text -replace '[^\p{L}\p{N}]+', ' ').Trim().ToLowerInvariant()
    $hash = $sha.ComputeHash($utf8.GetBytes($plain))
    $prefix + '-' + (($hash[0..4] | ForEach-Object { $_.ToString('x2') }) -join '')
}

# The boxes of a Markdown file, with the headings over them and the first paragraph under a heading
function Read-List([string[]]$lines) {
    $sections = New-Object Collections.ArrayList
    $h2 = ''; $h3 = ''; $sec = $null; $item = $null; $head = $null; $fence = $false
    foreach ($line in $lines) {
        if ($line -match '^```') { $fence = -not $fence; $item = $null; continue }
        if ($fence) { continue }
        if ($line -match '^(#{1,3}) (.+)$') {
            if ($matches[1].Length -eq 3) { $h3 = $matches[2] } else { $h2 = $matches[2]; $h3 = '' }
            $sec = @{ h2 = $h2; h3 = $h3; group = ''; hint = ''; hintDone = $false; items = New-Object Collections.ArrayList }
            [void]$sections.Add($sec); $item = $null; $head = $null
        }
        elseif ($line -match '^\*\*(.+)\*\*:?\s*$') { $sec.group = $matches[1]; $item = $null }
        elseif ($line -match '^- \[( |x)\] (.*)$') {
            $item = @{ done = $matches[1] -eq 'x'; text = $matches[2]; group = $sec.group }
            [void]$sec.items.Add($item); $sec.hintDone = $true
        }
        elseif ($line -match '^\| \[( |x)\] \|(.+)\|\s*$') {
            $done = $matches[1] -eq 'x'
            $cells = $matches[2] -split '(?<!\\)\|' | ForEach-Object { $_.Trim() }
            $text = "**MAP$($cells[0]) $($cells[1])**."
            for ($i = 2; $i -lt $cells.Count; $i++) {
                if (-not $cells[$i]) { continue }
                if ($i -eq $cells.Count - 1) { $text += ' ' + $cells[$i] } else { $text += " $($head[$i + 1]): $($cells[$i])." }
            }
            [void]$sec.items.Add(@{ done = $done; text = $text; group = '' }); $sec.hintDone = $true
        }
        elseif ($line -match '^\| Done \|(.+)\|\s*$') { $head = @('Done') + ($matches[1] -split '\|' | ForEach-Object { $_.Trim() }) }
        elseif ($item -and $line -match '^\s{2,}\S') { $item.text += ' ' + $line.Trim() }
        elseif ($line -match '^\s*$') { $item = $null; if ($sec -and $sec.hint) { $sec.hintDone = $true } }
        elseif ($sec -and -not $sec.hintDone -and $line -match '^[^|\-\s#>]') { $sec.hint = ($sec.hint + ' ' + $line.Trim()).Trim() }
    }
    , $sections
}

$seen = @{}
function New-Item2($prefix, $item, $group, $isNew) {
    $never = $item.text -match '\(never tried[^)]*\)|\*\*\(!\)\*\*'
    $text = ($item.text -replace '\*\*\(never tried[^)]*\)\*\*\s*', '' -replace '\s*\*\*\(!\)\*\*', '').Trim()
    $id = Get-ItemId $prefix $text
    while ($seen[$id]) { $id += 'b' }
    $seen[$id] = $true
    [ordered]@{ id = $id; text = $text; group = $group; never = [bool]$never; new = [bool]$isNew; done = $item.done }
}

function New-Tab($id, $title) { [ordered]@{ id = $id; title = $title; sections = New-Object Collections.ArrayList } }
function Add-Section($tab, $title, $hint, $kind, $items) {
    if (-not $items.Count) { return }
    [void]$tab.sections.Add([ordered]@{ key = "$($tab.id)-$($tab.sections.Count + 1)"; title = $title; hint = $hint; kind = $kind; items = @($items) })
}

$tabs = @()

# 0. The short list to do by hand before the next release
if (Test-Path "$docs\release-tests.md") {
    $lines = [IO.File]::ReadAllLines("$docs\release-tests.md", $utf8)
    $tab = New-Tab 'release' ($lines[0] -replace '^# ', '' -replace ':.*$', '')
    foreach ($s in (Read-List $lines)) {
        Add-Section $tab $s.h2 $s.hint 'test' @($s.items | ForEach-Object { New-Item2 'r' $_ '' $false })
    }
    $tabs += $tab
}

# 1. The engine's to-do
$tab = New-Tab 'engine' 'Engine to-do'
foreach ($s in (Read-List ([IO.File]::ReadAllLines("$docs\todo.md", $utf8)))) {
    $title = if ($s.h3) { "$($s.h2): $($s.h3)" } else { $s.h2 }
    Add-Section $tab $title $s.hint 'task' @($s.items | ForEach-Object { New-Item2 'e' $_ '' $false })
}
$tabs += $tab

# 2. The engine's tests, in test-plan.md's sessions ("## 4. Title", then its first paragraph)
$old = @{}
$before = & $Git -C $docs show "${Since}:docs/dev/manual-testing.md"
foreach ($s in (Read-List $before)) { foreach ($i in $s.items) { $old[$i.text] = $true } }

function Get-Session($s, $isNew) {
    if ($s.h2 -eq 'Before starting') { return 0 }
    if ($s.h2 -match '^Part 3') { return 17 }
    if ($s.h2 -notmatch '^(\d)\.(\d+) ') { throw "No session for '$($s.h2)'" }
    $part = [int]$matches[1]; $n = [int]$matches[2]
    if ($part -eq 1 -and $n -eq 15) { return 16 }
    if ($isNew) { if ($part -eq 2) { return 3 } elseif ($n -eq 14) { return 2 } else { return 1 } }
    if ($part -eq 2) { if ($n -le 8) { return 14 } else { return 15 } }
    switch ($n) {
        { $_ -in 1, 2, 6, 7 } { return 4 }
        { $_ -in 3, 4, 5 } { return 5 }
        8 { return 6 }
        9 { if ($s.h3) { return 8 } else { return 7 } }
        10 { return 9 }
        11 { return 10 }
        12 { return 11 }
        14 { return 12 }
        default { return 13 }
    }
}
$sessions = @{}
foreach ($s in (Read-List ([IO.File]::ReadAllLines("$docs\manual-testing.md", $utf8)))) {
    foreach ($i in $s.items) {
        $isNew = -not $old[$i.text]
        $n = Get-Session $s $isNew
        $group = @(($s.h2 -replace '^Part 3: ', ''), $s.h3, $i.group | Where-Object { $_ }) -join " $([char]0xB7) "
        if (-not $sessions[$n]) { $sessions[$n] = New-Object Collections.ArrayList }
        [void]$sessions[$n].Add((New-Item2 't' $i $group $isNew))
    }
}
$tab = New-Tab 'tests' 'Engine tests'
$plan = @{}
foreach ($s in (Read-List ([IO.File]::ReadAllLines("$docs\test-plan.md", $utf8)))) { if ($s.h2 -match '^(\d+)\. ') { $plan[[int]$matches[1]] = $s } }
foreach ($n in ($sessions.Keys | Sort-Object)) {
    if (-not $plan[$n]) { throw "test-plan.md has no session $n" }
    Add-Section $tab $plan[$n].h2 $plan[$n].hint 'test' $sessions[$n]
}
$tabs += $tab

# 3. The games'
foreach ($folder in $GameFolders) {
    $todo = [IO.File]::ReadAllLines("$folder\TO-DO.md", $utf8)
    $name = $todo[0] -replace '^# ', '' -replace ': to do$', ''
    $id = ($name -replace '[^A-Za-z]+', '-').ToLowerInvariant()
    $tab = New-Tab $id $name
    foreach ($s in (Read-List $todo)) {
        $title = $s.h2; if ($s.h3) { $title += ": $($s.h3)" }
        $kind = if ($s.h2 -match '^Play test') { 'test' } else { 'task' }
        Add-Section $tab $title $s.hint $kind @($s.items | ForEach-Object { New-Item2 $id.Substring(0, 3) $_ '' $false })
    }
    if (Test-Path "$folder\TEST-PLAN.md") {
        $each = ''
        foreach ($s in (Read-List ([IO.File]::ReadAllLines("$folder\TEST-PLAN.md", $utf8)))) {
            # What to compare on every map isn't ticked once: it's the maps' hint
            if ($s.h2 -match 'How to test') { $each = 'On every map, compare: ' + (($s.items | ForEach-Object { $_.text }) -join '; ') + '.'; continue }
            $title = 'Play test: ' + $(if ($s.h3) { $s.h3 } else { $s.h2 -replace '^\d+\. ', '' })
            $hint = if ($s.h2 -match 'Map by map') { $each } else { $s.hint }
            Add-Section $tab $title $hint 'test' @($s.items | ForEach-Object { New-Item2 $id.Substring(0, 3) $_ '' $false })
        }
    }
    $tabs += $tab
}

[IO.File]::WriteAllText("$OutDir\items.json", (ConvertTo-Json @($tabs) -Depth 8 -Compress), $utf8)
foreach ($t in $tabs) {
    "$($t.title): $(($t.sections | ForEach-Object { $_.items.Count } | Measure-Object -Sum).Sum)"
    foreach ($s in $t.sections) { "  {0,4} open, {1,3} never tried, {2,3} new  {3}" -f @($s.items | Where-Object { -not $_.done }).Count, @($s.items | Where-Object { $_.never -and -not $_.done }).Count, @($s.items | Where-Object { $_.new -and -not $_.done }).Count, $s.title }
}
