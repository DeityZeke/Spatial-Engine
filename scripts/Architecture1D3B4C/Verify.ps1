param([string]$Root='artifacts/b4c')
$ErrorActionPreference='Stop'
$dest=(Resolve-Path $Root).Path
$env:DOTNET_GCHeapHardLimit='100000000'
& "$PSScriptRoot/Build.ps1" $dest -Kind fault
$ref=$null
foreach($kind in 'fault','canonical'){
    foreach($id in 'Next','S64Six','Set','Count','Key','Mask','Policy'){
        if($kind -eq 'fault' -and $id -in 'Next','S64Six'){continue}
        "$kind $id"
        $log=dotnet "$dest/$kind/$id/bin/Release/net11.0/$id.dll"
        $log
        if($LASTEXITCODE){throw $id}
        if($kind -eq 'canonical'){
            $trace=@($log|Where-Object {$_ -match '^(TRACE|GROUP) '})
            if(!$ref){$ref=$trace}
            if($trace.Count -lt 4 -or (Compare-Object $ref $trace[0..3])){throw "trace $id"}
            if($id -eq 'Policy' -and $trace[4] -ne $ref[3]){throw 'logical'}
        }
    }
}
