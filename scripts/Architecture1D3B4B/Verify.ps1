param([string]$Root='artifacts/b4b')
$ErrorActionPreference='Stop'
$dest=(Resolve-Path $Root).Path
$env:DOTNET_GCHeapHardLimit='100000000'
& "$PSScriptRoot/Generate.ps1" $dest -Fault
$ref=$null
foreach($dir in 'inject','canonical'){
    foreach($id in 'Next','Fast','Six','Index','S64','S64Six','S64Index','S256','S256Six'){
        if($dir -eq 'inject' -and $id -notmatch 'Index|Six'){continue}
        $argsList=if($dir -eq 'inject'){'fault'}
        Write-Output "$dir $id"
        $log=dotnet "$dest/$dir/$id/bin/Release/net11.0/$id.dll" @argsList
        $log
        if($LASTEXITCODE){throw $id}
        if($dir -eq 'canonical'){
            $traces=@($log|Where-Object{$_ -like 'TRACE *'})
            if($traces.Count -ne 3){throw 'missing trace'}
            if(!$ref){$ref=$traces}
            if(Compare-Object $ref $traces){throw "ray mismatch $id"}
        }
    }
}
