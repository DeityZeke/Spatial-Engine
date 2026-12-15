param([string]$Output='artifacts/sandbox.3b')
$ErrorActionPreference='Stop'
$revision=git rev-parse HEAD
if (git status --porcelain -- src benchmarks tools fixtures) { throw 'Commit implementation first' }
if (Get-ChildItem Env: | Where-Object Name -Match '^(DOTNET|COMPlus)_(Tiered|gc|ReadyToRun)') { throw 'Unexpected runtime override' }
$dir=(New-Item -ItemType Directory -Force "$Output/workers").FullName
dotnet build benchmarks/Spatial.Benchmarks -c Release --nologo
if ($LASTEXITCODE) { throw 'Build failed' }
$meta=[ordered]@{ Revision=$revision; SDK=(dotnet --version); CPU=(Get-CimInstance Win32_Processor).Name.Trim()
    Os=[Environment]::OSVersion.Version.ToString(); RAM=(Get-CimInstance Win32_ComputerSystem).TotalPhysicalMemory
    Started=(Get-Date).ToString('o'); Plan='acf99210e3f70158ffd876df209faa494a97cbb3' }
if (Get-ChildItem "$dir/*.json") { throw 'Preserve existing campaign' }
[IO.File]::WriteAllText("$dir/../environment.json",($meta | ConvertTo-Json))
$checks=@{}
function Invoke-ThermalWorker($h,$trace,$every,$repeat) {
    $name="$h-$trace-$every-$repeat"
    $path="$dir/$name.json"
    dotnet benchmarks/Spatial.Benchmarks/bin/Release/net11.0/Spatial.Benchmarks.dll sandbox.3b $h $trace $every $repeat $revision $meta.Plan $path
    if ($LASTEXITCODE) { throw $name }
    $r=Get-Content -Raw $path | ConvertFrom-Json
    $p=$r.pipeline
    $n=if ($trace -eq "dynamic") {168} else {168*$h*$h}
    $steps=if ($h -eq 1 -and $trace -ne "physical") { 2*$n } else { $n }
    if ($r.Revision -ne $revision -or $r.Build -ne 'Release' -or $r.Arch -ne 'X64' -or
        $r.Trace -ne $trace -or $r.grid.CellMetres -ne $h -or $r.PublishEvery -ne $every -or $r.Repeat -ne $repeat -or
        $r.grid.Count -ne (131072/$h/$h/$h) -or  $r.Plan -ne $meta.Plan -or
        $r.AdvanceSeconds -ne 2 -or $r.AdvanceHz -ne 10 -or $p.Observations -ne $n -or
        $p.WarmCycleUs.Count -lt 8 -or $p.windows.Count -ne 7 -or $p.SimulationSeconds -ne (2*$n) -or
        $p.Substeps -ne $steps -or $p.Publications -ne ($n/$every) -or $p.Exchanges -ne ($steps*$r.grid.Faces)) {
        throw "Invalid worker $name"
    }
    $key="$h-$trace"
    $proof=$p.balance | ConvertTo-Json -Compress
    if ($checks[$key] -and $checks[$key] -ne $proof) { throw "Physical mismatch $name" }
    $checks[$key]=$proof
    Write-Output "PASS $name"
}
$traces='homogeneous','static','dynamic','physical'
foreach ($repeat in 1..3) {
    foreach ($h in 1,2,4) {
        foreach ($i in 0..3) { Invoke-ThermalWorker $h $traces[($i+$repeat-1)%4] 2 $repeat }
    }
    Invoke-ThermalWorker 1 static 4 $repeat
    Invoke-ThermalWorker 2 static 4 $repeat
}
