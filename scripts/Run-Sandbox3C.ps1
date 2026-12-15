param([string]$Output='artifacts/sandbox.3c')
$ErrorActionPreference='Stop'
$revision=git rev-parse HEAD
if (git status --porcelain -- src benchmarks tools fixtures) { throw 'Commit implementation first' }
if (Get-ChildItem Env: | Where-Object Name -Match '^(DOTNET|COMPlus)_(Tiered|gc|ReadyToRun)') { throw 'Unexpected runtime override' }
$dir=(New-Item -ItemType Directory -Force "$Output/workers").FullName
dotnet build benchmarks/Spatial.Benchmarks -c Release --nologo
if ($LASTEXITCODE) { throw 'Build failed' }
$meta=[ordered]@{ Revision=$revision; SDK=(dotnet --version); CPU=(Get-CimInstance Win32_Processor).Name.Trim()
    Os=[Environment]::OSVersion.Version.ToString(); RAM=(Get-CimInstance Win32_ComputerSystem).TotalPhysicalMemory
    Started=(Get-Date).ToString('o'); Plan='a4fa859fe3d9d6c618caed4c23ccabe8a93d0da2' }
if (Get-ChildItem "$dir/*.json") { throw 'Preserve existing campaign' }
[IO.File]::WriteAllText("$dir/../environment.json",($meta | ConvertTo-Json))
$cases='wall-fine-0','wall-patch-0','source-coarse-0','source-fine-0','source-patch-1',
    'physical-fine-0','physical-patch-1','distributed-patch-1','distributed-patch-8','distributed-patch-64','distributed-patch-256'
$checks=@{}
foreach ($repeat in 1..3) {
    foreach ($i in 0..10) {
        $case=$cases[($i+4*($repeat-1))%11]
        $trace,$mode,$pins=$case.Split('-')
        $path="$dir/$case-$repeat.json"
        dotnet benchmarks/Spatial.Benchmarks/bin/Release/net11.0/Spatial.Benchmarks.dll sandbox.3c $trace $mode $pins $repeat $revision $meta.Plan $path
        if ($LASTEXITCODE) { throw $case }
        $r=Get-Content -Raw $path | ConvertFrom-Json
        $p=$r.pipeline
        if ($r.Revision -ne $revision -or $r.Plan -ne $meta.Plan -or $r.Build -ne 'Release' -or $r.Arch -ne 'X64' -or
            $r.Trace -ne $trace -or $r.Mode -ne $mode -or $r.Repeat -ne $repeat -or $r.Pins -ne $pins -or
            $p.warm.Count -lt 8 -or $p.windows.Count -ne 7 -or $p.Seconds -ne 336 -or
            $p.published -ne 84 -or $p.ProcessedFaces -ne ($p.steps*$p.faces) -or $p.ProcessedLeaves -ne ($p.steps*$p.leaves)) {
            throw "Invalid worker $case"
        }
        $proof=$p.balance | ConvertTo-Json -Compress
        if ($checks[$case] -and $checks[$case] -ne $proof) { throw "Physical mismatch $case" }
        $checks[$case]=$proof
        Write-Output "PASS $case-$repeat"
    }
}
