param(
    [string]$OutDir = "e:\Vivarium\build\e2e_species_gate\captures",
    [switch]$DryRun,
    [switch]$ValidateOnly,
    [string]$FloraDaySpecies = "",
    [switch]$SkipPlates
)

$ErrorActionPreference = 'Stop'

function Invoke-Step {
    param(
        [Parameter(Mandatory = $true)][string]$FilePath,
        [string[]]$ArgumentList = @()
    )
    $prevPref = $ErrorActionPreference
    $ErrorActionPreference = 'Continue'
    try {
        $global:LASTEXITCODE = 0
        $raw = & $FilePath @ArgumentList 2>&1
        $code = $LASTEXITCODE
    } finally {
        $ErrorActionPreference = $prevPref
    }
    $lines = @($raw | ForEach-Object {
        if ($_ -is [System.Management.Automation.ErrorRecord]) {
            if ($_.Exception -is [System.Management.Automation.CommandNotFoundException]) {
                throw $_
            }
            $_.ToString()
        } else {
            "$_"
        }
    })
    $text = ($lines -join [Environment]::NewLine).Trim()
    return [pscustomobject]@{
        ExitCode = $code
        Output   = $text
    }
}

$RepoRoot = 'e:\Vivarium'
$GameDir = Join-Path $RepoRoot 'game'
$GateDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$GodotExe = Join-Path $RepoRoot 'tools\godot\Godot_v4.7.1-stable_mono_win64\Godot_v4.7.1-stable_mono_win64_console.exe'
$ValidatePy = Join-Path $GateDir 'validate_captures.py'
$ComposePy = Join-Path $GateDir 'compose_comparison_plates.py'
$NightSpeciesCsv = 'ghostbonnet,glowbriar,lanternsedge,moonfern,siltstars,starmoss,tidebell,dewbonnet,glass_antlers,lanternbrush,snaptrap,veilblade,marrowbloom,ashcomb,sunscald_lichen'

if (-not (Test-Path $GodotExe)) {
    throw "Godot console executable not found: $GodotExe"
}
if (-not (Test-Path $GameDir)) {
    throw "Game directory not found: $GameDir"
}
if (-not (Test-Path $ValidatePy)) {
    throw "validate_captures.py not found: $ValidatePy"
}
if (-not (Test-Path $ComposePy)) {
    throw "compose_comparison_plates.py not found: $ComposePy"
}

$FloraDayDir   = Join-Path $OutDir 'flora_day'
$FloraNightDir = Join-Path $OutDir 'flora_night'
$FaunaFlatDir  = Join-Path $OutDir 'fauna_flat'
$FaunaSlopeDir = Join-Path $OutDir 'fauna_slope'
$GuardiansDir  = Join-Path $OutDir 'guardians'

$StepList = @(
    @{
        Name = 'boot_test'
        Args = @('--headless', '--path', $GameDir, '--', '--boot-test')
        ExpectedMarker = 'VIVARIUM_BOOT_OK'
    },
    @{
        Name = 'flora_day'
        Args = @(
            '--path', $GameDir, '--',
            '--repr-review', $FloraDayDir,
            '--repr-demo', 'plant_catalog',
            '--seed', '804584441',
            '--plant-catalog-review-angles',
            '--plant-catalog-macro'
        ) + $(if ($FloraDaySpecies) { @('--plant-catalog-species', $FloraDaySpecies) } else { @() })
        ExpectedMarker = 'REPR_REVIEW_COMPLETE'
    },
    @{
        Name = 'flora_night'
        Args = @(
            '--path', $GameDir, '--',
            '--repr-review', $FloraNightDir,
            '--repr-demo', 'plant_catalog',
            '--seed', '804584441',
            '--plant-catalog-mature-only',
            '--plant-catalog-night',
            '--plant-catalog-species', $NightSpeciesCsv
        )
        ExpectedMarker = 'REPR_REVIEW_COMPLETE'
    },
    @{
        Name = 'fauna_flat'
        Args = @(
            '--path', $GameDir, '--',
            '--specimen-review', $FaunaFlatDir,
            '--specimen-kind', 'fauna',
            '--specimen-seed', '804584441'
        )
        ExpectedMarker = 'SPECIMEN_REVIEW_COMPLETE'
    },
    @{
        Name = 'fauna_slope'
        Args = @(
            '--path', $GameDir, '--',
            '--specimen-review', $FaunaSlopeDir,
            '--specimen-kind', 'fauna',
            '--specimen-seed', '804584441',
            '--specimen-slope'
        )
        ExpectedMarker = 'SPECIMEN_REVIEW_COMPLETE'
    },
    @{
        Name = 'guardians'
        Args = @(
            '--path', $GameDir, '--',
            '--guardian-review', $GuardiansDir
        )
        ExpectedMarker = 'GUARDIAN_REVIEW_COMPLETE'
    }
)

if ($DryRun) {
    Write-Host "DRY RUN: Validated paths. Sequential Godot capture plan (isolated APPDATA/LOCALAPPDATA per step):"
    Write-Host "  GodotExe: $GodotExe"
    Write-Host "  OutDir:   $OutDir"
    $idx = 1
    foreach ($step in $StepList) {
        $argStr = ($step.Args | ForEach-Object { if ($_ -match '\s') { "`"$_`"" } else { $_ } }) -join ' '
        Write-Host "  [$idx/$($StepList.Count)] $($step.Name): `"$GodotExe`" $argStr"
        $idx++
    }
    $valArgs = "--captures-dir `"$OutDir`" --json-out `"$(Join-Path $OutDir 'validation_report.json')`""
    if ($FloraDaySpecies) { $valArgs += " --flora-species `"$FloraDaySpecies`"" }
    Write-Host "  [Validate] python `"$ValidatePy`" $valArgs"
    if (-not $SkipPlates) {
        $compArgs = "--captures-dir `"$OutDir`""
        if ($FloraDaySpecies) { $compArgs += " --flora-species `"$FloraDaySpecies`"" }
        Write-Host "  [Plates]   python `"$ComposePy`" $compArgs"
    }
    exit 0
}

if (-not $ValidateOnly) {
    $runningGodot = Get-Process -Name 'Godot*' -ErrorAction SilentlyContinue
    if ($runningGodot) {
        throw "Another Godot process is already running (PID(s): $($runningGodot.Id -join ', ')). Single-instance rule violated."
    }

    New-Item -ItemType Directory -Force -Path $OutDir | Out-Null
    $IsoRoot = Join-Path $RepoRoot 'build\e2e_species_gate\isolated_appdata'

    $origAppData = $env:APPDATA
    $origLocalAppData = $env:LOCALAPPDATA

    foreach ($step in $StepList) {
        $stepApp = Join-Path $IsoRoot "$($step.Name)\roaming"
        $stepLocal = Join-Path $IsoRoot "$($step.Name)\local"
        New-Item -ItemType Directory -Force -Path $stepApp, $stepLocal | Out-Null

        Write-Host "=== Running sequential Godot step: $($step.Name) ==="
        $outText = ""
        $code = 0
        try {
            $env:APPDATA = $stepApp
            $env:LOCALAPPDATA = $stepLocal
            $stepRes = Invoke-Step -FilePath $GodotExe -ArgumentList $step.Args
            $code = $stepRes.ExitCode
            $outText = $stepRes.Output
        } finally {
            $env:APPDATA = $origAppData
            $env:LOCALAPPDATA = $origLocalAppData
        }

        Write-Host $outText
        if ($code -ne 0) {
            throw "Godot step '$($step.Name)' failed with exit code $code"
        }
        if ($step.ExpectedMarker -and ($outText -notmatch [regex]::Escape($step.ExpectedMarker))) {
            throw "Godot step '$($step.Name)' output missing expected marker '$($step.ExpectedMarker)'"
        }
        if ($step.Name -eq 'boot_test' -and ($outText -notmatch 'invariants=0\b')) {
            throw "Godot boot_test did not report invariants=0"
        }
    }
}

Write-Host "=== Running capture validation ==="
$valCmdArgs = @($ValidatePy, '--captures-dir', $OutDir, '--json-out', (Join-Path $OutDir 'validation_report.json'))
if ($FloraDaySpecies) {
    $valCmdArgs += @('--flora-species', $FloraDaySpecies)
}
$valRes = Invoke-Step -FilePath 'python' -ArgumentList $valCmdArgs
if ($valRes.Output) { Write-Host $valRes.Output }
if ($valRes.ExitCode -ne 0) {
    throw "validate_captures.py failed with exit code $($valRes.ExitCode)"
}

if (-not $SkipPlates) {
    Write-Host "=== Composing comparison plates ==="
    $compCmdArgs = @($ComposePy, '--captures-dir', $OutDir)
    if ($FloraDaySpecies) {
        $compCmdArgs += @('--flora-species', $FloraDaySpecies)
    }
    $compRes = Invoke-Step -FilePath 'python' -ArgumentList $compCmdArgs
    if ($compRes.Output) { Write-Host $compRes.Output }
    if ($compRes.ExitCode -ne 0) {
        throw "compose_comparison_plates.py failed with exit code $($compRes.ExitCode)"
    }
}

Write-Host "SEQUENTIAL CAPTURES & VALIDATION COMPLETE: $OutDir"
exit 0
