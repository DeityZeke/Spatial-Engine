param([string]$Output='artifacts/replay-4b',
    [string]$Godot='D:/Program Files/Godot_v4.7.2-stable_mono_win64/Godot_v4.7.2-stable_mono_win64_console.exe',
    [ValidateSet('Verify','Release','Rendered','All')] [string]$Phase='All')
$ErrorActionPreference='Stop'
$out=(New-Item -ItemType Directory -Force $Output).FullName
$bin='examples/Spatial.Downstream.Sample/bin/Release/net11.0/Spatial.Downstream.Sample.dll'
function Invoke-RecoveryHost([string]$Name,[string[]]$Settings,[string]$Mode) {
    & $Godot --path tools/Spatial.Viewer @Settings -- --continuity $Mode "--wind-output=$out" *> "$out/$Name.log"
    if ($LASTEXITCODE -or !(Select-String -Quiet -Path "$out/$Name.log" -Pattern 'RECOVERY PASS')) {throw "Viewer $Name"}
}
if($Phase -in 'Verify','All') {
    git rev-parse HEAD > "$out/revision.txt"
    dotnet --info > "$out/dotnet.txt"
    Get-CimInstance Win32_Processor | Select-Object Name,NumberOfLogicalProcessors | ConvertTo-Json > "$out/cpu.json"
    powercfg /getactivescheme > "$out/power.txt"
    Get-ChildItem Env: | Where-Object Name -Match '^(COMPlus|DOTNET)_(GC|Tier|ReadyToRun)' | Out-String > "$out/overrides.txt"
    dotnet build SpatialLab.slnx -c Release --nologo > "$out/build.txt"
    if($LASTEXITCODE){throw 'Release'}
    dotnet $bin $out 4b > "$out/checks.txt"
    if($LASTEXITCODE){throw '4B checks'}
    dotnet build tools/Spatial.Viewer -c Debug -p:Optimize=true --nologo > "$out/viewer.txt"
    if($LASTEXITCODE){throw 'Viewer'}
    Invoke-RecoveryHost headless @('--headless','--quit-after','240') '--check-recovery'
    Invoke-RecoveryHost rendered @('--resolution','1440x930','--quit-after','240') '--check-recovery'
    if((Get-FileHash "$out/rendered.json").Hash -ne (Get-FileHash "$out/headless.json").Hash) { throw 'Replay mismatch' }
}
function Invoke-RecoveryWorker($label,$round) {
    $file="$out/perf-$label-$round.json"
    if(Test-Path $file){throw "Output already exists $file"}
    & dotnet $bin $out 4b $label $round
    if($LASTEXITCODE){throw "Failed $label $round"}
}
if($Phase -in 'Release','All') {
    $round=0
    foreach($order in 'AFNMR','MRANF','NRFMA') {
        $round++
        foreach($letter in $order.ToCharArray()) { Invoke-RecoveryWorker "$letter" $round }
    }
    foreach($label in 'F','N','M'){ Invoke-RecoveryWorker $label 'detail' }
    $unstable=Get-ChildItem "$out/perf-?-[123].json" | Select-String -Quiet -Pattern '"drift":true|"stable":false'
    if($unstable) {
        $original=$env:DOTNET_TieredCompilation
        try {
            $env:DOTNET_TieredCompilation='0'
            foreach($label in 'F','M'){Invoke-RecoveryWorker $label 'notier'}
        } finally { $env:DOTNET_TieredCompilation=$original }
    }
}
if($Phase -in 'Rendered','All') {
    foreach($i in 1..3) {
        Invoke-RecoveryHost "paced-$i" @('--resolution','1440x930','--disable-vsync','--max-fps','60','--quit-after','2400') "--paced=$i"
    }
}
