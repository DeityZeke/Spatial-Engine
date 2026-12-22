param([string]$Root='artifacts/b4c',[string]$Output='capture')
$ErrorActionPreference='Stop'
$dest=(Resolve-Path $Root).Path
$clock=[Diagnostics.Stopwatch]::StartNew()
$env:DOTNET_GCHeapHardLimit='100000000'
& "$PSScriptRoot/Build.ps1" $dest -Kind audit
$out=(New-Item -ItemType Directory -Force "$dest/$Output").FullName
foreach($id in 'Next','S64Six','Set','Count','Key','Mask','Policy'){
    if($clock.Elapsed.TotalMinutes -gt 25 -or (Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory -lt 7340032){throw 'resource stop'}
    New-Item -ItemType Directory -Force "$out/$id"|Out-Null
    dotnet "$dest/audit/$id/bin/Release/net11.0/$id.dll" "$out/$id" $id
    if($LASTEXITCODE){throw $id}
}
"Total $($clock.Elapsed.TotalSeconds) s"
