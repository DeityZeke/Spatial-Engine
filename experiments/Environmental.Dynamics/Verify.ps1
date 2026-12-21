param([string]$Output='artifacts/ed-current',[switch]$CleanExport,[switch]$History)
$ErrorActionPreference='Stop'
Set-Location "$PSScriptRoot/../.."
$env:DOTNET_GCHeapHardLimit='80000000'
$out=(New-Item -ItemType Directory -Path $Output).FullName
$owner='experiments/Environmental.Dynamics'
$tests=$owner+'.Tests'
$example='examples/Environmental.Dynamics.Sample'
$check=$owner+'.Check'
function Invoke-EDCommand([string[]]$Arguments){
    dotnet @Arguments
    if($LASTEXITCODE){throw ($Arguments -join ' ')}
}
if($CleanExport){
    if($History){throw 'Run historical controls separately from clean export'}
    $zip="$out/current.zip"
    git archive --format=zip --output $zip HEAD -- Directory.Build.props global.json $owner $tests $example
    if($LASTEXITCODE){throw 'export'}
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    [IO.Compression.ZipFile]::ExtractToDirectory($zip,"$out/src")
    Set-Location "$out/src"
    if((Test-Path archive) -or (Test-Path artifacts)){throw 'contaminated export'}
    "Exported $((Get-ChildItem -File -Recurse).Count) current files"
}
Invoke-EDCommand @('build',$tests,'-c','Release')
Invoke-EDCommand @('build',$example,'-c','Release')
$bin='bin/Release/net11.0'
Invoke-EDCommand @("$example/$bin/Dynamics.Sample.dll")
if(!$History){
    Invoke-EDCommand @("$tests/$bin/Dynamics.Tests.dll","$out/current",'--quick')
    return
}
& ./archive/Environmental.3A/Recover.ps1 -Destination "$out/baseline"
Invoke-EDCommand @('build',$check,'-c','Release',"-p:HistoryRoot=$out/baseline/experiments")
foreach($lane in 'before','current'){
    $path=if($lane -eq 'before'){"$out/baseline/$tests"}else{$tests}
    Invoke-EDCommand @("$path/$bin/Dynamics.Tests.dll","$out/$lane")
    & "$check/Evidence.ps1" -Run "$out/$lane" -Base "$out/baseline"
}
foreach($command in 'contracts','prior','islands','sections'){
    Invoke-EDCommand @("$check/$bin/Comparison.dll",$command,"$out/verified")
}
& "$check/ReplayAudit.ps1" -Run "$out/verified"
