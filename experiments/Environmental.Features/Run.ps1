param([string]$Root='artifacts/ef2e/replay',[ValidateSet('all','base','local')]$Stage='all')
$ErrorActionPreference='Stop'
dotnet build $PSScriptRoot -c Release
if($LASTEXITCODE){throw 'Build failed'}
$dll=Join-Path $PSScriptRoot 'bin/Release/net11.0/Features.dll'
$t=$env:DOTNET_TieredCompilation
$p=$env:DOTNET_TieredPGO
try {
    foreach($phase in @('base','local')){
        if($Stage -ne 'all' -and $Stage -ne $phase){continue}
        $env:DOTNET_TieredCompilation=$env:DOTNET_TieredPGO=$null
        if($phase -eq 'base'){
            dotnet $dll $Root quality
            if($LASTEXITCODE){throw 'Quality failed'}
            dotnet $dll $Root diagnostics
            if($LASTEXITCODE){throw 'Diagnostics failed'}
            $task='time'
        }else{
            dotnet $dll "$Root/local" hybrid
            if($LASTEXITCODE){throw 'Patch failed'}
            $task='localtime'
        }
        for($i=0;$i -lt 4;$i++){
            $name="default$i"
            if($i -eq 3){
                $name='pinned'
                $env:DOTNET_TieredCompilation=$env:DOTNET_TieredPGO='0'
            }
            dotnet $dll "$Root/$name" $task $i
            if($LASTEXITCODE){throw "$task $name failed"}
        }
    }
}finally{
    $env:DOTNET_TieredCompilation=$t
    $env:DOTNET_TieredPGO=$p
}
