param([string] $Output = "artifacts/sandbox.2", [switch] $Rendered,
    [string] $Godot = "D:/Program Files/Godot_v4.7.2-stable_mono_win64/Godot_v4.7.2-stable_mono_win64_console.exe")
$ErrorActionPreference = 'Stop'
$revision = git rev-parse HEAD
if (git status --porcelain -- src benchmarks tools fixtures) { throw 'Commit implementation before measurement' }
if (Get-ChildItem Env: | Where-Object Name -Match '^(DOTNET|COMPlus)_(Tiered|gc|ReadyToRun)') { throw 'Runtime override' }
$dir = (New-Item -ItemType Directory -Force "$Output/workers").FullName
function Get-WorkerPath($name) {
    $file = "$dir/$name.json"
    if (Test-Path -LiteralPath $file) { throw "Already measured $file" }
    return $file
}
if ($Rendered) {
    dotnet build tools/Spatial.Viewer/Spatial.Viewer.csproj -c Debug -p:Optimize=true --nologo
    if ($LASTEXITCODE) { throw 'Viewer build' }
    foreach ($name in 'A1','C1','C2','A2','Cgc') {
        $path = Get-WorkerPath "host-$name"
        $responsive = $name.StartsWith('C')
        $gcTrace = $name -eq 'Cgc'
        $options = @('--sandbox-run=ordinary','--sandbox-seconds=45',"--sandbox-revision=$revision","--sandbox-output=$path")
        if ($responsive) { $options += '--sandbox-responsive' }
        if (!$gcTrace) { $options += '--sandbox-clean' }
        & $Godot --path tools/Spatial.Viewer --resolution 1440x930 res://Sandbox.tscn -- @options *> "$path.log"
        if ($LASTEXITCODE) { throw "Host $name" }
        $r = Get-Content $path -Raw -Encoding UTF8 | ConvertFrom-Json
        $s = $r.Settings
        $n = $r.Batches.Count
        $rays = $r.Batches[-1].TotalTracerRays - $r.InitialTracerQueries
        if ($r.Implementation -ne $revision -or $r.Responsive -ne $responsive -or $s.PauseTrace -ne $gcTrace -or
            $r.Workload -ne 'ordinary' -or $s.Backend -ne 'compact' -or $s.Expanded -or $s.TerrainOnly -or
            $r.FrameCap -ne 60 -or $r.VSync -ne 'Disabled' -or $r.Viewport -ne '(1440, 930)' -or
            $r.Renderer -ne 'gl_compatibility' -or $r.Timer.Scoped -or $s.Seconds -ne 45 -or
            $r._advanceHz -ne 20 -or $r._publishHz -ne 12 -or $r.ConsumerHz -ne 30 -or
            $r.FlowParticles -ne 192 -or $r.WindParticles -ne 320 -or $r.WindSeed -ne 713 -or $r.FlowSeed -ne 291 -or
            $r.Summary.SteadyEnd.ElapsedMs -lt 45000 -or $n -lt 1 -or $r.Batches[-1].Unresolved -or
            $rays -ne (192 * $n * [int]$responsive) -or $r.Summary.SteadyEnd.FlowSamples - $r.Summary.Start.FlowSamples -ne 192 * $n -or
            @($options | Where-Object { $_ -notin $s.Arguments }).Count) { throw "Invalid host settings or counters $name" }
        Write-Output "PASS host $name"
    }
    return
}

dotnet build benchmarks/Spatial.Benchmarks -c Release --nologo
if ($LASTEXITCODE) { throw 'Worker build' }
$dll = 'benchmarks/Spatial.Benchmarks/bin/Release/net11.0/Spatial.Benchmarks.dll'
$checksums = @{}
foreach ($trace in 'stationary','moving','large','stress') {
    $modes = if ($trace -eq 'stress') { 'A','C' } else { 'A','B','C' }
    $n = if ($trace -eq 'large') { 1920 } else { 192 }
    $sources = if ($trace -eq 'stress') { 1024 } else { 1 }
    foreach ($repeat in 1..3) {
        for ($i = 0; $i -lt $modes.Count; $i++) {
            $mode = $modes[($i + $repeat - 1) % $modes.Count]
            $name = "$trace-$mode-$repeat"
            $path = Get-WorkerPath $name
            dotnet $dll sandbox.2 $mode $trace $repeat $revision $path
            if ($LASTEXITCODE) { throw "Worker failed $name" }
            $r = Get-Content $path -Raw -Encoding UTF8 | ConvertFrom-Json
            $x = $r.result
            if ($r.Revision -ne $revision -or $r.Build -ne 'Release' -or $r.Architecture -ne 'X64' -or
                $r.Mode -ne $mode -or $r.Trace -ne $trace -or $r.Repeat -ne $repeat -or $r.Seed -ne 291 -or
                $r.Profile -ne 'Compact' -or $r.AdvanceHz -ne 20 -or $r.PublishHz -ne 12 -or $r.ConsumeHz -ne 30 -or
                $x.WarmUs.Count -ne 8 -or $x.MeasuredUs.Count -ne 7 -or $x.Samples -ne $n -or $x._peakSources -ne $sources -or
                $x.Advance.Microseconds.Count -ne 280 -or $x.Publish.Microseconds.Count -ne 168 -or
                $x.Sample.Microseconds.Count -ne 420 -or $x.Mutation.Microseconds.Count -ne 35 -or
                $x.unresolved -or $x.diagnostics.Unresolved -or ($mode -eq 'C' -and ($x.queries -ne 420*$n -or $x.diagnostics.Calls -ne 60*$n))) {
                throw "Invalid configuration or response counters $name"
            }
            $key = "$trace-$mode"
            $hash = $x.checksum | ConvertTo-Json -Compress
            if ($checksums[$key] -and $checksums[$key] -ne $hash) { throw "Inconsistent output $name" }
            $checksums[$key] = $hash
            Write-Output "PASS $name"
        }
    }
}
