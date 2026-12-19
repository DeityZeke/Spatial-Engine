param([string]$Root='artifacts/ef2f/replay',[string[]]$Stages=@('screen','change','dynamic','audit'))
$ErrorActionPreference='Stop'
dotnet build $PSScriptRoot -c Release
if($LASTEXITCODE){throw 'Build failed'}
$t=$env:DOTNET_TieredCompilation
$p=$env:DOTNET_TieredPGO
try{
    foreach($stage in $Stages){
        foreach($i in 0..3){
            $env:DOTNET_TieredCompilation=$env:DOTNET_TieredPGO=$null
            $dest="$Root/default$i"
            if($i -eq 3){
                $dest="$Root/pinned"
                $env:DOTNET_TieredCompilation=$env:DOTNET_TieredPGO='0'
            }
            if($stage -eq 'audit'){$dest=$Root}
            dotnet "$PSScriptRoot/bin/Release/net11.0/Observations.dll" $dest $stage $i
            if($LASTEXITCODE){throw "$stage worker $i failed"}
            if($stage -eq 'audit'){break}
        }
    }
}finally{
    $env:DOTNET_TieredCompilation=$t
    $env:DOTNET_TieredPGO=$p
}
