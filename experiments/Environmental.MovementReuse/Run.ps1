param([string]$Root='artifacts/ef3c/replay')
$ErrorActionPreference='Stop'
dotnet build $PSScriptRoot -c Release
if($LASTEXITCODE){throw 'Build failed'}
$dll="$PSScriptRoot/bin/Release/net11.0/MovementReuse.dll"
$t=$env:DOTNET_TieredCompilation
$p=$env:DOTNET_TieredPGO
try {
    $env:DOTNET_TieredCompilation=$env:DOTNET_TieredPGO=$null
    dotnet $dll $Root
    if($LASTEXITCODE){throw 'Audit failed'}
    foreach($i in 0..3){
        $dest="$Root/default$i"
        if($i -eq 3){
            $dest="$Root/pinned"
            $env:DOTNET_TieredCompilation=$env:DOTNET_TieredPGO='0'
        }
        Write-Host "Timing $dest"
        dotnet $dll $dest $i
        if($LASTEXITCODE){throw "Timing worker $i failed"}
    }
}finally{
    $env:DOTNET_TieredCompilation=$t
    $env:DOTNET_TieredPGO=$p
}
& "$PSScriptRoot/Verify.ps1" -Root $Root -Summary
& "$PSScriptRoot/Dashboard.ps1" -Root $Root
