param([string]$Root='artifacts/b1')
$ErrorActionPreference='Stop'
Set-Location "$PSScriptRoot/../.."
$dest=(New-Item -ItemType Directory "$Root/identical").FullName
foreach($lane in 'A','B'){
    Copy-Item -LiteralPath "$Root/measure/A" -Destination "$dest/$lane" -Recurse
}
foreach($file in Get-ChildItem "$dest/A/*.dll"){
    $hash=(Get-FileHash $file.FullName).Hash
    if($hash -ne (Get-FileHash "$dest/B/$($file.Name)").Hash){throw $file.Name}
    "$($file.Name) $hash"|Add-Content "$dest/binaries.txt" -Encoding ascii
}
$env:DOTNET_GCHeapHardLimit='80000000'
dotnet "$PSScriptRoot/Timing/bin/Release/net11.0/Timing.dll" $dest 1 |Tee-Object "$dest/worker1.log"
if($LASTEXITCODE){throw 'sensitivity'}
