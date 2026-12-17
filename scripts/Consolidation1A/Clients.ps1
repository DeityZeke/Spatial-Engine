param([string]$Output='artifacts/audit1a/replay')
$ErrorActionPreference='Stop'
$dest=(New-Item -ItemType Directory -Force -Path $Output).FullName
$log=Join-Path $dest clients.txt
if(Test-Path $log){throw 'Use fresh storage'}
$root=Join-Path (Resolve-Path artifacts) ("clients-"+[guid]::NewGuid())
foreach($mode in 'ADDRESS','OCC','WIND','FLOW','HEAT','SMOKE','SMOKEW','SMOKET','SMOKEBOTH','OBJECTS','BALANCE','PRIVATE'){
    $folder=Join-Path $root $mode
    $build=dotnet build "$PSScriptRoot/Client" -c Release --nologo "-p:Trial=$mode" --artifacts-path $folder
    if($mode -eq 'PRIVATE'){
        $lines=@($build|Where-Object {$_ -match 'error CS0122'}|Select-Object -Unique)
        if(!$LASTEXITCODE -or $lines.Count -ne 2){throw ($build -join [Environment]::NewLine)}
        $lines|ForEach-Object {$_.Replace($pwd.Path,'<root>')}|Tee-Object -Append -FilePath $log
        continue
    }
    if($LASTEXITCODE){throw ($build -join [Environment]::NewLine)}
    $probe=Join-Path $folder 'bin/Client/release'
    $deps=(Get-ChildItem "$probe/Spatial*.dll").BaseName -join ' '
    "$mode local DLLs [$deps]"|Tee-Object -Append -FilePath $log
    $binary=switch($mode){
        OBJECTS {'tests/Spatial.Tests/bin/Release/net11.0/Spatial.Tests.dll'}
        BALANCE {'examples/Spatial.Scaling.Sample/bin/Release/net11.0/Spatial.Scaling.Sample.dll'}
        default {'-'}
    }
    dotnet "$probe/Client.dll" $mode $binary |Tee-Object -Append -FilePath $log
    if($LASTEXITCODE){throw $mode}
}
