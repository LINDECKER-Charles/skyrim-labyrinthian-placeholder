<#
.SYNOPSIS
    Computes the film of the mod, then assembles it in work\video\.
.DESCRIPTION
    A stopped run goes on where it was: start it again. It leaves the machine to the game, and never adds a third Blender.
    Before the first picture it checks the whole film, and stops there if something is wrong. A resumed run does
    not check again until the film, the room or the scripts change.
.EXAMPLE
    tools\video\render.ps1            # film.mp4
.EXAMPLE
    tools\video\render.ps1 -Draft     # film-draft.mp4: the same film, small and rough, to judge its rhythm first
.EXAMPLE
    tools\video\render.ps1 -Check     # checks the film and goes through every picture, computes none
#>
[CmdletBinding()]
param(
    [switch]$Draft,
    [switch]$Check,
    [int]$Samples,
    [string]$Game,
    [string]$Blender = $env:BLENDER
)

$ErrorActionPreference = 'Stop'
$console = [Console]::OutputEncoding
[Console]::OutputEncoding = New-Object System.Text.UTF8Encoding $false
$env:PYTHONUTF8 = '1'

$root = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$visuals = Join-Path $root 'work\visuals'
$work = Join-Path $root 'work\video'
$kind = if ($Draft) { '-draft' } else { '' }
$frames = Join-Path $work "frames$kind"
$film = Join-Path $work "film$kind.mp4"
$stamp = Join-Path $work 'checked.txt'
$paused = 4  # exit code of scene.py when the game starts

function Find-Tool([string]$Name, [string]$Given, [string]$Pattern) {
    if ($Given) { return (Resolve-Path $Given).Path }
    $found = Get-Item (Join-Path $env:LOCALAPPDATA $Pattern) -ErrorAction SilentlyContinue | Sort-Object FullName | Select-Object -Last 1
    if (-not $found) { throw "$Name introuvable dans $Pattern" }
    $found.FullName
}

function Test-Running([string]$Name, [int]$Count = 1) {
    @(Get-Process $Name -ErrorAction SilentlyContinue).Count -ge $Count
}

function Wait-Turn([switch]$ForBlender) {
    while ($true) {
        if (Test-Running SkyrimSE) {
            Write-Host "$(Get-Date -Format HH:mm)  Skyrim tourne : j'attends sa fermeture, puis 10 minutes."
            while (Test-Running SkyrimSE) { Start-Sleep 30 }
            Start-Sleep 600
        }
        elseif ($ForBlender -and (Test-Running blender 2)) {
            Write-Host "$(Get-Date -Format HH:mm)  Deux Blender tournent : j'attends une place."
            while (Test-Running blender 2) { Start-Sleep 30 }
        }
        else { return }
    }
}

function Invoke-Step([string]$Title, [scriptblock]$Action) {
    Wait-Turn
    Write-Host "`n== $Title" -ForegroundColor Cyan
    & $Action
    if ($LASTEXITCODE) { throw "$Title : code de sortie $LASTEXITCODE" }
}

function Read-Game([string]$Title, [string]$Script, [string[]]$More) {
    if (-not $Game -or -not (Test-Path $Game)) { throw "$Title : indiquer le dossier du jeu avec -Game" }
    # A path that ends with \ would swallow the quote that closes it.
    Invoke-Step $Title { dotnet run $Script -- $Game.TrimEnd('\') $root @More }
}

function Get-PictureCount { @(Get-ChildItem $frames -Filter '????.png' -ErrorAction SilentlyContinue).Count }

# What the check depends on: a hash of the scripts of the film and of the description of the room.
function Get-Stamp {
    $files = 'film.py', 'scene.py', '..\visuals\sanctuary.py' | ForEach-Object { Join-Path $PSScriptRoot $_ }
    ($files + (Join-Path $visuals 'sanctuary.json') | ForEach-Object { (Get-FileHash $_).Hash }) -join ' '
}

function Invoke-Blender([string]$Title, [string[]]$More) {
    $options = @('--quiet', '-b', '--factory-startup', '--python-exit-code', '3', '--python', (Join-Path $PSScriptRoot 'scene.py'), '--', $visuals, $frames) + $More
    Wait-Turn -ForBlender
    Write-Host "`n== $Title" -ForegroundColor Cyan
    & $Blender @options | Out-Host
    $LASTEXITCODE
}

function Test-Scene {
    $code = Invoke-Blender 'Contrôle des plans, sans calcul' @('--check')
    if ($code) { throw "Le contrôle des plans a trouvé un défaut (code $code) : aucune image n'est calculée." }
    if (-not $Check) { Set-Content $stamp (Get-Stamp) -Encoding ascii }  # the run that makes the film does its own check
}

# Returns once every picture is there. Three failures in a row without a new picture: it gives up.
function Invoke-Pictures {
    $more = @()
    if ($Draft) { $more += '--draft' }
    if ($Samples) { $more += '--samples', $Samples }
    $failures = 0
    while ($true) {
        $before = Get-PictureCount
        $code = Invoke-Blender 'Images' $more
        if ($code -eq 0) { return }
        if ($code -eq $paused) { continue }
        if ((Get-PictureCount) -gt $before) { $failures = 0 }
        $failures++
        if ($failures -ge 3) { throw "Blender s'arrête sans avancer (code $code). Relancer la même commande reprend où elle en était." }
        Write-Host "Blender s'est arrêté (code $code). Reprise dans 30 s, les images déjà faites sont gardées." -ForegroundColor Yellow
        Start-Sleep 30
    }
}

try {
    $Blender = Find-Tool 'Blender 5.1' $Blender 'SkyrimAIToolkit\tools\blender-5.1*\*\blender.exe'
    $env:PYNIFLY = Find-Tool 'PyNifly' $env:PYNIFLY 'SkyrimAIToolkit\tools\pynifly-*'
    $avt = Find-Tool 'avt' $null 'AIVideoToolkit\python\Scripts\avt.exe'
    $start = Get-Date

    if (-not (Test-Path (Join-Path $visuals 'sanctuary.json'))) { Read-Game 'Lecture du sanctuaire' (Join-Path $root 'tools\visuals\export.cs') }
    if (-not (Test-Path (Join-Path $work 'game'))) { Read-Game 'Copie des lettres, des sons et de la musique du jeu' (Join-Path $PSScriptRoot 'extract.cs') }

    Invoke-Step 'Lettres, dessins et son' { python (Join-Path $PSScriptRoot 'assemble.py') --prepare }
    Invoke-Step 'Contrôle du film' { python (Join-Path $PSScriptRoot 'verify.py') }
    if ($Check -or -not (Test-Path $stamp) -or (Get-Content $stamp -Raw).Trim() -ne (Get-Stamp)) { Test-Scene }
    if ($Check) {
        Write-Host "`nContrôle terminé, aucune image calculée." -ForegroundColor Green
        return
    }

    Invoke-Pictures
    Invoke-Step 'Montage' { python (Join-Path $PSScriptRoot 'assemble.py') --frames $frames }
    Invoke-Step 'Film' { & $avt hyperframes render (Join-Path $work 'film') -o $film --quality delivery --video-frame-format png }
    Write-Host "`n== Contrôle du fichier" -ForegroundColor Cyan
    & $avt check $film
    Write-Host ("`nFilm prêt en {0:h\ \h\ mm} : {1}" -f ((Get-Date) - $start), $film) -ForegroundColor Green
}
finally {
    [Console]::OutputEncoding = $console
}
