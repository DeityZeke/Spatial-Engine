param([string]$Output='artifacts/replay-4a',
    [string]$Godot='D:/Program Files/Godot_v4.7.2-stable_mono_win64/Godot_v4.7.2-stable_mono_win64_console.exe',
    [ValidateSet('Verify','Release','Diagnostics','Rendered','All')] [string]$Phase='All')
$ErrorActionPreference='Stop'
$out=(New-Item -ItemType Directory -Force $Output).FullName
$proj='examples/Spatial.Downstream.Sample'
$bin="$proj/bin/Release/net11.0/Spatial.Downstream.Sample.dll"
function Invoke-DownstreamSample([string[]]$Arguments) {
    & dotnet $bin $out @Arguments
    if ($LASTEXITCODE) {throw "Sample failed $Arguments"}
}
function Invoke-DownstreamHost([string]$Name,[string[]]$Settings,[string]$Mode) {
    & $Godot --path tools/Spatial.Viewer @Settings -- --downstream $Mode "--wind-output=$out" *> "$out/$Name.log"
    if ($LASTEXITCODE -or !(Select-String -Quiet -Path "$out/$Name.log" -Pattern 'DOWNSTREAM PASS')) {
        Get-Content "$out/$Name.log" -Tail 12
        throw "Viewer failed $Name"
    }
}
if ($Phase -in 'All','Verify') {
    git rev-parse HEAD > "$out/revision.txt"
    dotnet --info > "$out/dotnet.txt"
    Get-CimInstance Win32_Processor | Select-Object Name,NumberOfLogicalProcessors | ConvertTo-Json > "$out/cpu.json"
    powercfg /getactivescheme > "$out/power.txt"
    Get-ChildItem Env: | Where-Object Name -Match '^(COMPlus|DOTNET)_(GC|Tier|ReadyToRun)' | Select-Object Name,Value | ConvertTo-Json > "$out/overrides.json"
    dotnet build SpatialLab.slnx -c Release --nologo > "$out/build.txt"
    if ($LASTEXITCODE) {throw 'Release build'}
    dotnet tests/Spatial.Tests/bin/Release/net11.0/Spatial.Tests.dll > "$out/tests.txt"
    if ($LASTEXITCODE) {throw 'Suite failed'}
    Invoke-DownstreamSample @() > "$out/independent.txt"
    dotnet build tools/Spatial.Viewer -c Debug -p:Optimize=true --nologo > "$out/viewer.txt"
    if ($LASTEXITCODE) {throw 'Viewer build'}
    Invoke-DownstreamHost headless @('--headless','--quit-after','300') '--wind-verify'
    Invoke-DownstreamHost rendered @('--resolution','1440x930','--quit-after','300') '--wind-verify'
    if ((Get-FileHash "$out/rendered.json").Hash -ne (Get-FileHash "$out/headless.json").Hash) {throw 'Replay mismatch'}
}
if ($Phase -in 'All','Release') {
    $orders=@('FNMR','MRFN','RMNF')
    foreach ($round in 1..3) {
        $modes=if ($round -eq 2) { 'edit','static' } else { 'static','edit' }
        foreach ($mode in $modes) {
            foreach ($letter in $orders[$round-1].ToCharArray()) {
                $label=if($letter -eq 'R'){'Repeat'}else{[string]$letter}
                Write-Output "$round $mode $label"
                Invoke-DownstreamSample @($label,$mode,"$round")
            }
        }
    }
}
if ($Phase -in 'All','Diagnostics') {
    foreach ($label in 'F','N','M') {Invoke-DownstreamSample @($label,'detail','detail')}
    Invoke-DownstreamSample @('diagnostic')
}
if ($Phase -in 'All','Rendered') {
    foreach ($round in 1..3) {
        Invoke-DownstreamHost "render-$round" @('--resolution','1440x930','--disable-vsync','--max-fps','60','--quit-after','4200') "--wind-worker=$round"
    }
}
