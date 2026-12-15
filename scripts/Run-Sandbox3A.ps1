param([string]$Output='artifacts/sandbox.3a')
$ErrorActionPreference='Stop'
$revision=git rev-parse HEAD
if (git status --porcelain -- src benchmarks tools fixtures) { throw 'Commit implementation first' }
if (Get-ChildItem Env: | Where-Object Name -Match '^(DOTNET|COMPlus)_(Tiered|gc|ReadyToRun)') { throw 'Unexpected runtime override' }
$dir=(New-Item -ItemType Directory -Force "$Output/workers").FullName
dotnet build benchmarks/Spatial.Benchmarks -c Release --nologo
if ($LASTEXITCODE) { throw 'Build failed' }
$meta=[ordered]@{ Revision=$revision; SDK=(dotnet --version); CPU=(Get-CimInstance Win32_Processor).Name.Trim()
    Os=[Environment]::OSVersion.Version.ToString(); RAM=(Get-CimInstance Win32_ComputerSystem).TotalPhysicalMemory
    Started=(Get-Date).ToString('o'); Plan='4c7043d0f1634e73f96ff5b69dca8c03e590824b' }
if (Get-ChildItem "$dir/*.json") { throw 'Preserve existing campaign' }
[IO.File]::WriteAllText("$dir/../environment.json",($meta | ConvertTo-Json))
$checks=@{}
function Invoke-ThermalWorker($h,$trace,$every,$repeat) {
    $name="$h-$trace-$every-$repeat"
    $path="$dir/$name.json"
    dotnet benchmarks/Spatial.Benchmarks/bin/Release/net11.0/Spatial.Benchmarks.dll sandbox.3a $h $trace $every $repeat $revision $path
    if ($LASTEXITCODE) { throw $name }
    $r=Get-Content -Raw $path | ConvertFrom-Json
    $p=$r.pipeline
    $n=168*$h*$h
    $steps=if ($h -eq 1) { 2*$n } else { $n }
    if ($r.Revision -ne $revision -or $r.Build -ne 'Release' -or $r.Arch -ne 'X64' -or
        $r.Trace -ne $trace -or $r.grid.CellMetres -ne $h -or $r.PublishEvery -ne $every -or $r.Repeat -ne $repeat -or
        $r.grid.Count -ne (131072/$h/$h/$h) -or $r.Seed -ne 317 -or $r.BatchSize -ne 256 -or
        $r.AdvanceSeconds -ne 2 -or $r.AdvanceHz -ne 10 -or $p.Samples -ne ($n*257) -or $p.Boxes -ne $n -or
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
$traces='uniform','stationary','moving'
foreach ($repeat in 1..3) {
    foreach ($h in 1,2,4) {
        foreach ($i in 0..2) { Invoke-ThermalWorker $h $traces[($i+$repeat-1)%3] 2 $repeat }
    }
    Invoke-ThermalWorker 2 moving 1 $repeat
}
