param([string]$Root='artifacts/b1')
$ErrorActionPreference='Stop'
Set-Location "$PSScriptRoot/../.."
$r=(Resolve-Path $Root).Path
$out=(New-Item -ItemType Directory "$r/differential2").FullName
if((Get-FileHash "$r/before/surface.txt").Hash -ne (Get-FileHash "$r/after/surface.txt").Hash){throw 'public surface'}
"Surface SHA256 $((Get-FileHash "$r/after/surface.txt").Hash)"
$bin='bin/Release/net11.0'
function Test-Transcript([string]$id,[string]$math,[string]$libs,[string]$mode){
    $lane=(New-Item -ItemType Directory "$out/$id").FullName
    Copy-Item "$math/Spatial.Benchmarks.*" $lane
    foreach($module in 'Core','Core.Next','Thermal','Smoke'){
        Copy-Item "$libs/Spatial.$module.dll" $lane
    }
    $exe="$lane/Spatial.Benchmarks.dll"
    dotnet $exe --inventory > "$lane/inventory.txt"
    if($LASTEXITCODE){throw 'inventory'}
    foreach($run in 'ordinary','pinned'){
        if($run -eq 'pinned'){
            $env:DOTNET_TieredCompilation='0'
            $env:DOTNET_ReadyToRun='0'
            $env:DOTNET_JitDisasm='*CellRayStepper:* *BlockRayTraversal:InitialCell *BrickRayTraversal:InitialBrick *RootLine:TryCreate'
            $env:DOTNET_JitStdOutFile="$lane/jit.txt"
        }
        $argv=if($mode){$mode}
        dotnet $exe @argv > "$lane/$run.txt"
        if($LASTEXITCODE){throw "$id $run"}
        if($run -eq 'pinned'){
            foreach($key in 'DOTNET_TieredCompilation','DOTNET_ReadyToRun','DOTNET_JitDisasm','DOTNET_JitStdOutFile'){
                Remove-Item -LiteralPath "Env:$key"
            }
        }
    }
}
function Compare-Lanes([string]$a,[string]$b){
    foreach($file in 'ordinary','pinned','inventory'){
        $hash=(Get-FileHash "$out/$a/$file.txt").Hash
        if($hash -ne (Get-FileHash "$out/$b/$file.txt").Hash){throw "$a $file"}
        "PASS $a $b $file $hash"
    }
}
# Historical 1D.2 payloads. Avoid the old runner's worktree requirement.
foreach($rev in 'ef0e627','27fb83c'){
    $entry=if($rev -eq 'ef0e627'){'eng/SpatialLab.Runtime.slnx'}else{'tests/PrivateMath'}
    git archive -o "$out/$rev.zip" $rev -- global.json Directory.Build.props src $entry
    if($LASTEXITCODE){throw 'archive'}
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    [IO.Compression.ZipFile]::ExtractToDirectory("$out/$rev.zip","$out/$rev")
    dotnet build "$out/$rev/$entry" -c Release > "$out/$rev.log"
    if($LASTEXITCODE){throw $rev}
}
foreach($rev in 'ef0e627','27fb83c'){
    $folder=(New-Item -ItemType Directory "$out/$rev/lib").FullName
    foreach($name in 'Core','Core.Next','Thermal','Smoke'){Copy-Item "$out/$rev/src/Spatial.$name/$bin/Spatial.$name.dll" $folder}
    Test-Transcript "legacy-$rev" "$out/27fb83c/tests/PrivateMath/$bin" $folder ''
}
Compare-Lanes 'legacy-ef0e627' 'legacy-27fb83c'
foreach($id in 'before','after'){
    Test-Transcript $id "$r/after/tree/tests/PrivateMath/$bin" "$r/$id/dll" '--strict'
}
Compare-Lanes before after
foreach($id in 'before','after'){
    $jit=Get-Content "$out/$id/jit.txt"
    if(!($jit -match 'CellRayStepper')){throw 'no JIT'}
    $jit|Where-Object {$_ -match '^; (Assembly listing|Total bytes)'}|Set-Content "$out/$id-code.txt" -Encoding ascii
    "JIT $id $((Get-FileHash "$out/$id/jit.txt").Hash)"
}
if(Compare-Object (Get-Content "$out/before-code.txt") (Get-Content "$out/after-code.txt") -SyncWindow 0){throw 'native code sizes'}
"PASS JIT method list and sizes"
