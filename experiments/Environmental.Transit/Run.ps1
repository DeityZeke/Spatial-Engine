param([string]$Root='artifacts/ef2g/replay',[string[]]$Stages=@('attribute','duct','canonical','held','persistence','time'))
$ErrorActionPreference='Stop'
dotnet build $PSScriptRoot -c Release
if($LASTEXITCODE){throw 'Build failed'}
$t=$env:DOTNET_TieredCompilation
$p=$env:DOTNET_TieredPGO
try{
    foreach($stage in $Stages){
        foreach($i in 0..3){
            $env:DOTNET_TieredCompilation=$env:DOTNET_TieredPGO=$null
            $dest=$Root
            if($stage -eq 'time'){
                $dest="$Root/default$i"
                if($i -eq 3){
                    $dest="$Root/pinned"
                    $env:DOTNET_TieredCompilation=$env:DOTNET_TieredPGO='0'
                }
            }
            Write-Host "$stage worker $i"
            dotnet "$PSScriptRoot/bin/Release/net11.0/Transit.dll" $dest $stage $i
            if($LASTEXITCODE){throw "$stage worker $i failed"}
            if($stage -ne 'time'){break}
        }
    }
}finally{
    $env:DOTNET_TieredCompilation=$t
    $env:DOTNET_TieredPGO=$p
}
