param(
    [switch]$SkipBuild,
    [switch]$SkipTests,
    [string]$JsonReport = "",
    [ValidateSet('all','biolum','s8','guardian_catalog','build','selftest','catalog_test')]
    [string]$Check = 'all'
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
$GateDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$BuildOutDir = Join-Path $RepoRoot 'build\e2e_species_gate'
New-Item -ItemType Directory -Force -Path $BuildOutDir | Out-Null

$SlnPath = Join-Path $RepoRoot 'Vivarium.sln'
$ReprSelfTestProj = Join-Path $RepoRoot 'experiments\representation_rebuild\selftest\ReprSelfTest.csproj'
$ReprSelfTestDll = Join-Path $RepoRoot 'experiments\representation_rebuild\selftest\bin\Debug\net8.0\ReprSelfTest.dll'
$PlantCatalogProj = Join-Path $RepoRoot 'experiments\plant_catalog_test\plant_catalog_test.csproj'
$PlantCatalogJson = Join-Path $BuildOutDir 'plant_catalog_results.json'
$GuardianCheckProj = Join-Path $GateDir 'guardian_catalog_check\GuardianCatalogCheck.csproj'
$StaticPy = Join-Path $GateDir 'verify_static_and_sim.py'

$NonExportPlantFilters = @(
    'sheet',
    'plant.forbSystem',
    'plant.matureCrown',
    'plant.shapeFacing',
    'plant.determinism',
    'plant.monotone',
    'plant.attachment',
    'plant.sanity',
    'plant.compiler',
    'plant.distinct',
    'plant.footprint',
    'plant.emberfanSupport',
    'plant.glowbriarJunction',
    'plant.axisGnarling',
    'plant.sagittateOutline',
    'plant.continuousBole',
    'plant.hollowOpening',
    'plant.radialOpenings'
)

$CheckResults = [ordered]@{}
$OverallPassed = $true

function Record-Result {
    param([string]$Name, [string]$Status, [double]$DurationSec, [object]$Details)
    $CheckResults[$Name] = [ordered]@{
        name       = $Name
        status     = $Status
        duration_s = [math]::Round($DurationSec, 3)
        details    = $Details
    }
    if ($Status -eq 'FAIL') {
        $script:OverallPassed = $false
    }
    Write-Host "[$Status] $Name (${DurationSec}s)"
}

function Should-Run {
    param([string]$Target)
    return ($Check -eq 'all' -or $Check -eq $Target)
}

# Check 1: Build Vivarium.sln
if (Should-Run 'build') {
    $sw = [System.Diagnostics.Stopwatch]::StartNew()
    if ($SkipBuild) {
        $sw.Stop()
        Record-Result 'build' 'SKIP' $sw.Elapsed.TotalSeconds @{ reason = '-SkipBuild specified' }
    } else {
        $buildRes = Invoke-Step -FilePath 'dotnet' -ArgumentList @('build', $SlnPath, '--nologo', '-v', 'minimal')
        $code = $buildRes.ExitCode
        $sw.Stop()
        $outText = $buildRes.Output
        if ($code -eq 0) {
            Record-Result 'build' 'PASS' $sw.Elapsed.TotalSeconds @{ exit_code = $code }
        } else {
            Record-Result 'build' 'FAIL' $sw.Elapsed.TotalSeconds @{ exit_code = $code; output = $outText }
        }
    }
}

# Check 2: ReprSelfTest (28 non-export plant.* tests; NEVER plant.export)
if (Should-Run 'selftest') {
    $sw = [System.Diagnostics.Stopwatch]::StartNew()
    if ($SkipTests) {
        $sw.Stop()
        Record-Result 'selftest' 'SKIP' $sw.Elapsed.TotalSeconds @{ reason = '-SkipTests specified' }
    } else {
        $errors = @()
        if (-not $SkipBuild) {
            $bRes = Invoke-Step -FilePath 'dotnet' -ArgumentList @('build', $ReprSelfTestProj, '--nologo', '-v', 'minimal')
            if ($bRes.ExitCode -ne 0) {
                $errors += "Failed to build ReprSelfTest.csproj: $($bRes.Output)"
            }
        }
        if (-not (Test-Path $ReprSelfTestDll)) {
            $errors += "Compiled ReprSelfTest.dll not found at $ReprSelfTestDll"
        }

        $miscExistsBefore = Test-Path 'C:\Misc\Vivarium'
        $p1MaxWriteBefore = $null
        if (Test-Path 'C:\Misc\Vivarium\build\overhaul\P1') {
            $p1MaxWriteBefore = (Get-ChildItem 'C:\Misc\Vivarium\build\overhaul\P1' -File -ErrorAction SilentlyContinue | Measure-Object -Property LastWriteTime -Maximum).Maximum
        }
        $totalMatched = 0
        $totalFailed = 0
        $filterSummaries = @()

        if ($errors.Count -eq 0) {
            foreach ($flt in $NonExportPlantFilters) {
                $runRes = Invoke-Step -FilePath 'dotnet' -ArgumentList @($ReprSelfTestDll, $flt)
                $runCode = $runRes.ExitCode
                $runText = $runRes.Output
                if ($runText -match 'plant\.export') {
                    $errors += "FORBIDDEN plant.export executed under filter '$flt'!"
                }
                if ($runText -match 'REPR_SELFTEST tests=(\d+) failed=(\d+)') {
                    $mCount = [int]$Matches[1]
                    $fCount = [int]$Matches[2]
                    $totalMatched += $mCount
                    $totalFailed += $fCount
                    $filterSummaries += @{ filter = $flt; tests = $mCount; failed = $fCount; exit_code = $runCode }
                } else {
                    $errors += "Unexpected ReprSelfTest output for filter '$flt': $runText"
                }
                if ($runCode -ne 0) {
                    $errors += "ReprSelfTest filter '$flt' exited with code $runCode`:`n$runText"
                }
            }
        }

        $miscExistsAfter = Test-Path 'C:\Misc\Vivarium'
        if (-not $miscExistsBefore -and $miscExistsAfter) {
            $errors += 'C:\Misc\Vivarium was created during ReprSelfTest!'
        }
        if (Test-Path 'C:\Misc\Vivarium\build\overhaul\P1') {
            $p1MaxWriteAfter = (Get-ChildItem 'C:\Misc\Vivarium\build\overhaul\P1' -File -ErrorAction SilentlyContinue | Measure-Object -Property LastWriteTime -Maximum).Maximum
            if ($p1MaxWriteAfter -and ($null -eq $p1MaxWriteBefore -or $p1MaxWriteAfter -gt $p1MaxWriteBefore)) {
                $errors += "C:\Misc\Vivarium\build\overhaul\P1 was modified during ReprSelfTest ($p1MaxWriteAfter)!"
            }
        }
        if ($totalMatched -lt 28) {
            $errors += "Expected >= 28 matched non-export tests, got $totalMatched"
        }
        if ($totalFailed -gt 0) {
            $errors += "Expected 0 failed tests, got $totalFailed"
        }

        $sw.Stop()
        $status = if ($errors.Count -eq 0) { 'PASS' } else { 'FAIL' }
        Record-Result 'selftest' $status $sw.Elapsed.TotalSeconds @{
            total_tests = $totalMatched
            total_failed = $totalFailed
            filters = $filterSummaries
            errors = $errors
        }
        foreach ($e in $errors) { Write-Host "  - $e" }
    }
}

# Check 3: plant_catalog_test (125 species, 0 errors, 0 duplicate fingerprints)
if (Should-Run 'catalog_test') {
    $sw = [System.Diagnostics.Stopwatch]::StartNew()
    if ($SkipTests) {
        $sw.Stop()
        Record-Result 'catalog_test' 'SKIP' $sw.Elapsed.TotalSeconds @{ reason = '-SkipTests specified' }
    } else {
        $errors = @()
        $runArgs = @('run', '--project', $PlantCatalogProj)
        if ($SkipBuild) { $runArgs += '--no-build' }
        $runArgs += @('--', (Join-Path $RepoRoot 'game\content'), $PlantCatalogJson)
        $catRes = Invoke-Step -FilePath 'dotnet' -ArgumentList $runArgs
        $code = $catRes.ExitCode
        $outText = $catRes.Output
        if ($code -ne 0) {
            $errors += "plant_catalog_test exited with code $code`: $outText"
        }

        $contentCount = 0
        $catalogCount = 0
        $errCount = -1
        $dupCount = -1
        if (Test-Path $PlantCatalogJson) {
            $rep = Get-Content -Raw -Path $PlantCatalogJson | ConvertFrom-Json
            if ($rep.PSObject.Properties['errors']) { $errCount = @($rep.errors).Count }
            elseif ($rep.PSObject.Properties['Errors']) { $errCount = @($rep.Errors).Count }
            if ($rep.PSObject.Properties['duplicateFingerprints']) { $dupCount = @($rep.duplicateFingerprints).Count }
            elseif ($rep.PSObject.Properties['DuplicateFingerprints']) { $dupCount = @($rep.DuplicateFingerprints).Count }
            elseif ($rep.PSObject.Properties['duplicate_fingerprints']) { $dupCount = @($rep.duplicate_fingerprints).Count }
            if ($rep.PSObject.Properties['results']) { $catalogCount = @($rep.results).Count }
            elseif ($rep.PSObject.Properties['Results']) { $catalogCount = @($rep.Results).Count }
        } else {
            $errors += "Missing plant_catalog_test JSON report at $PlantCatalogJson"
        }

        if ($outText -match 'Catalog (\d+), content (\d+), completed (\d+), errors (\d+), duplicate fingerprints (\d+)') {
            $catalogCount = [int]$Matches[1]
            $contentCount = [int]$Matches[2]
            $errCount = [int]$Matches[4]
            $dupCount = [int]$Matches[5]
        }

        if ($contentCount -ne 125) { $errors += "Expected 125 content species, got $contentCount" }
        if ($catalogCount -ne 125) { $errors += "Expected 125 catalog species, got $catalogCount" }
        if ($errCount -ne 0) { $errors += "Expected 0 errors, got $errCount" }
        if ($dupCount -ne 0) { $errors += "Expected 0 duplicate fingerprints, got $dupCount" }

        $sw.Stop()
        $status = if ($errors.Count -eq 0) { 'PASS' } else { 'FAIL' }
        Record-Result 'catalog_test' $status $sw.Elapsed.TotalSeconds @{
            exit_code = $code
            catalog_count = $catalogCount
            content_count = $contentCount
            errors_count = $errCount
            duplicate_fingerprints = $dupCount
            report_path = $PlantCatalogJson
            errors = $errors
        }
        foreach ($e in $errors) { Write-Host "  - $e" }
    }
}

# Check 4: Zero New Bioluminescence
if (Should-Run 'biolum') {
    $sw = [System.Diagnostics.Stopwatch]::StartNew()
    $bioJson = Join-Path $BuildOutDir 'biolum_check.json'
    $bioRes = Invoke-Step -FilePath 'python' -ArgumentList @($StaticPy, '--repo-root', $RepoRoot, '--check', 'biolum', '--json-out', $bioJson)
    $code = $bioRes.ExitCode
    $sw.Stop()
    $parsed = if (Test-Path $bioJson) { (Get-Content -Raw $bioJson | ConvertFrom-Json).checks.biolum } else { @{ output = $bioRes.Output } }
    $status = if ($code -eq 0) { 'PASS' } else { 'FAIL' }
    Record-Result 'biolum' $status $sw.Elapsed.TotalSeconds $parsed
    if ($code -ne 0 -and $bioRes.Output) { Write-Host $bioRes.Output }
}

# Check 5: S8 Cleanup
if (Should-Run 's8') {
    $sw = [System.Diagnostics.Stopwatch]::StartNew()
    $s8Json = Join-Path $BuildOutDir 's8_check.json'
    $s8Res = Invoke-Step -FilePath 'python' -ArgumentList @($StaticPy, '--repo-root', $RepoRoot, '--check', 's8', '--json-out', $s8Json)
    $code = $s8Res.ExitCode
    $sw.Stop()
    $parsed = if (Test-Path $s8Json) { (Get-Content -Raw $s8Json | ConvertFrom-Json).checks.s8 } else { @{ output = $s8Res.Output } }
    $status = if ($code -eq 0) { 'PASS' } else { 'FAIL' }
    Record-Result 's8' $status $sw.Elapsed.TotalSeconds $parsed
    if ($code -ne 0 -and $s8Res.Output) { Write-Host $s8Res.Output }
}

# Check 6: GuardianCatalog Renames
if (Should-Run 'guardian_catalog') {
    $sw = [System.Diagnostics.Stopwatch]::StartNew()
    $runArgs = @('run', '--project', $GuardianCheckProj)
    if ($SkipBuild) { $runArgs += '--no-build' }
    $runArgs += @('--', '--json')
    $gRes = Invoke-Step -FilePath 'dotnet' -ArgumentList $runArgs
    $code = $gRes.ExitCode
    $sw.Stop()
    $outText = $gRes.Output
    $parsed = $null
    try {
        $jsonStart = $outText.IndexOf('{')
        if ($jsonStart -ge 0) {
            $parsed = $outText.Substring($jsonStart) | ConvertFrom-Json
        }
    } catch {
        $parsed = @{ raw_output = $outText }
    }
    if (-not $parsed) { $parsed = @{ raw_output = $outText } }
    $status = if ($code -eq 0) { 'PASS' } else { 'FAIL' }
    Record-Result 'guardian_catalog' $status $sw.Elapsed.TotalSeconds $parsed
    if ($code -ne 0 -and $parsed.errors) {
        foreach ($e in $parsed.errors) { Write-Host "  - $e" }
    }
}

if ($JsonReport) {
    $repDir = Split-Path -Parent $JsonReport
    if ($repDir) { New-Item -ItemType Directory -Force -Path $repDir | Out-Null }
    $payload = [ordered]@{
        passed    = $OverallPassed
        timestamp = (Get-Date).ToUniversalTime().ToString('o')
        checks    = $CheckResults
    }
    $payload | ConvertTo-Json -Depth 10 | Set-Content -Path $JsonReport -Encoding UTF8
    Write-Host "Wrote JSON report: $JsonReport"
}

if ($OverallPassed) {
    Write-Host 'ALL SELECTED STATIC/SIM CHECKS PASSED.'
    exit 0
} else {
    Write-Host 'ONE OR MORE STATIC/SIM CHECKS FAILED.'
    exit 1
}
