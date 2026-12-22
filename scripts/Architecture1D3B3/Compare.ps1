param([string]$Root='artifacts/b3')
$ErrorActionPreference='Stop'
Set-Location "$PSScriptRoot/../.."
$base=(Resolve-Path $Root).Path
$pre="$base/pre"
$post="$base/post"
foreach($file in 'surface.txt','game.csv','Replay.log','spatial/selection.csv','numbers/Dynamics.Public.Tests-dll.txt','numbers/Dynamics.Public.Sample-dll.txt','numbers/Dynamics.Observation.Sample-dll.txt'){
    $hash=(Get-FileHash "$pre/$file").Hash
    if($hash -ne (Get-FileHash "$post/$file").Hash){throw $file}
    "MATCH $file $hash"
}
foreach($name in 'game','engine'){
    $path=if($name -eq 'game'){'tree/games/Spatial.PlayableWorld/.godot/mono/temp/bin/Debug'}else{'dll'}
    foreach($f in Get-ChildItem "$pre/$path" -Filter *.dll){
        if($f.Length -ne (Get-Item "$post/$path/$($f.Name)").Length){throw $f.Name}
        "SIZE $name $($f.Name) $($f.Length)"
    }
}
$scratch=(New-Item -ItemType Directory "$base/clients-$([guid]::NewGuid())").FullName
foreach($id in 'Dynamics.Public.Tests','Windward.Replay'){
    $target="$scratch/$id"
    Copy-Item "$pre/tree/tests/$id/bin/Release/net11.0" $target -Recurse
    $options=if($id -eq 'Windward.Replay'){"$post/tree/games/Spatial.PlayableWorld/.godot/mono/temp/bin/Debug"}
    foreach($lane in 'original','swap'){
        if($lane -eq 'swap'){Copy-Item "$post/tree/experiments/Environmental.Dynamics/bin/Release/net11.0/Dynamics.dll" $target -Force}
        $result=dotnet "$target/$id.dll" @options
        if($LASTEXITCODE){throw $id}
        if($lane -eq 'original'){$expected=$result}
        elseif(!$result -or (Compare-Object $expected $result -SyncWindow 0)){throw "client $id"}
    }
    "PASS unchanged $id executable with new Dynamics.dll"
}
