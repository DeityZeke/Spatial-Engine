[CmdletBinding()]
param(
    [ValidateSet('A','B','C','D')] [string] $Stage = 'A',
    [string] $Manifest = 'benchmarks/sandbox.0-d.json',
    [string] $Output = 'artifacts/sandbox.0-d',
    [string] $Godot = 'D:/Program Files/Godot_v4.7.2-stable_mono_win64/Godot_v4.7.2-stable_mono_win64_console.exe'
)
$ErrorActionPreference = 'Stop'
Push-Location -LiteralPath (Split-Path -Parent $PSScriptRoot)
try {
    $planPath = (Resolve-Path -LiteralPath $Manifest).Path
    $plan = Get-Content -LiteralPath $planPath -Raw | ConvertFrom-Json
    $out = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Output)
    [IO.Directory]::CreateDirectory($out) | Out-Null
    if ($Stage -eq 'A') {
        & powercfg /getactivescheme | Set-Content -LiteralPath (Join-Path $out 'power-plan.txt')
    }
    if ($Stage -in 'A','C') {
        $runtime = (Get-Content -Raw -LiteralPath $plan.SourceManifest | ConvertFrom-Json).Runtime
        foreach ($property in $runtime.PSObject.Properties) { [Environment]::SetEnvironmentVariable($property.Name,[string]$property.Value,'Process') }
        $bench = (Resolve-Path -LiteralPath 'benchmarks/Spatial.Benchmarks/bin/Release/net11.0/Spatial.Benchmarks.dll').Path
    }

    function ConsoleWorker($name,$verb,$owners,$pacing) {
        $path = Join-Path $out "$name.json"
        if (Test-Path -LiteralPath $path) { throw "$name already has evidence." }
        $arguments = @($bench,"sandbox.0-d-$verb",$planPath,[string]$owners)
        if ($pacing) { $arguments += $pacing }
        $json = & dotnet @arguments
        if ($LASTEXITCODE) { throw "$name failed with exit $LASTEXITCODE." }
        [IO.File]::WriteAllText($path, ($json -join "`n"))
        Write-Host "$name recorded"
    }

    function ViewerWorker($name,$workload,$mode,$seconds) {
        $path = Join-Path $out "$name.json"
        if (Test-Path -LiteralPath $path) { throw "$name already has evidence." }
        & $Godot --path tools/Spatial.Viewer --resolution 1440x930 res://Sandbox.tscn -- "--sandbox-run=$workload" "--sandbox-diagnostic=$mode" "--sandbox-seconds=$seconds" "--sandbox-output=$path"
        if ($LASTEXITCODE -or !(Test-Path -LiteralPath $path)) { throw "$name failed with exit $LASTEXITCODE." }
        Write-Host "$name recorded"
    }

    if ($Stage -eq 'A') {
        for ($run=1; $run -le $plan.Timer.PacedRepetitionsPerMode; $run++) {
            $conditions = if ($run -eq 1) { @(@('default',0),@('timer1',0),@('timer1',8),@('default',8)) }
                else { @(@('timer1',8),@('default',8),@('default',0),@('timer1',0)) }
            foreach ($case in $conditions) { ConsoleWorker "A-$($case[0])-$($case[1])-$run" 'timer' $case[1] $case[0] }
        }
        foreach ($owners in 0,8) { ConsoleWorker "A-unpaced-$owners-1" 'timer' $owners 'unpaced' }
    }
    if ($Stage -eq 'B') {
        foreach ($mode in 'current','held') { ViewerWorker "B-$mode-1" "stress-$mode" 'allocation' $plan.SustainedSeconds }
    }
    if ($Stage -eq 'C') {
        foreach ($owners in 0,8) { ConsoleWorker "C-$owners" 'recovery' $owners $null }
    }
    if ($Stage -eq 'D') {
        $material = $false
        foreach ($owners in 0,8) {
            $base = for($trial=1;$trial -le $plan.Timer.PacedRepetitionsPerMode;$trial++) {
                (Get-Content -LiteralPath (Join-Path $out "A-default-$owners-$trial.json") -Raw | ConvertFrom-Json).Wake.P99
            }
            $scoped = for($trial=1;$trial -le $plan.Timer.PacedRepetitionsPerMode;$trial++) {
                (Get-Content -LiteralPath (Join-Path $out "A-timer1-$owners-$trial.json") -Raw | ConvertFrom-Json).Wake.P99
            }
            if (($base | Measure-Object -Minimum).Minimum - ($scoped | Measure-Object -Maximum).Maximum -ge 1) { $material = $true }
        }
        ViewerWorker 'D-default' 'ordinary' 'surface' $plan.OrdinarySeconds
        $mode = if ($material) { 'surface-timer1' } else { 'surface' }
        ViewerWorker 'D-pacing-control' 'ordinary' $mode $plan.OrdinarySeconds
        [Environment]::SetEnvironmentVariable('DOTNET_TieredCompilation','0','Process')
        ViewerWorker 'D-tiering-off' 'ordinary' 'surface' $plan.OrdinarySeconds
    }
} finally { Pop-Location }
