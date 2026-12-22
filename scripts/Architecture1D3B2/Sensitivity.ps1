# One independent ordinary process. Keep A for generated code attribution.
# B and C now have identical caller binaries as well as identical Dynamics.
param([string]$Root='artifacts/b2')
$ErrorActionPreference='Stop'
Set-Location "$PSScriptRoot/../.."
$base=(Resolve-Path $Root).Path
$dest=(New-Item -ItemType Directory "$base/sensitivity").FullName
foreach($id in 'A','B','C','H'){
    $copy=if($id -eq 'C'){'B'}else{$id}
    Copy-Item -Recurse "$base/measure/$copy" "$dest/$id"
}
$env:DOTNET_GCHeapHardLimit='80000000'
$env:DOTNET_JitDisasm='Work:Probes Velocity:Sample PrescribedVelocity:Sample'
$env:DOTNET_JitStdOutFile="$dest/code.txt"
$exe="$PSScriptRoot/Timing/bin/Release/net11.0/Timing.dll"
Get-ChildItem "$dest/*/*.dll"|ForEach-Object {"$($_.Directory.Name) $($_.Name) $((Get-FileHash $_).Hash)"}|Set-Content "$dest/hashes.txt"
$busy=Get-Process dotnet,MSBuild,godot* -ErrorAction SilentlyContinue|Select-Object Id,CPU
Start-Sleep -Milliseconds 500
foreach($proc in $busy){
    $now=Get-Process -Id $proc.Id -ErrorAction SilentlyContinue
    if($now -and ($now.CPU-$proc.CPU) -gt .05){throw "busy $($proc.Id)"}
}
$run=Start-Process -FilePath dotnet -ArgumentList @(('"{0}"' -f $exe),('"{0}"' -f $dest),'1') -WindowStyle Hidden -PassThru -RedirectStandardOutput "$dest/worker1.log" -RedirectStandardError "$dest/errors.txt"
# Keep the handle open on Windows PowerShell until ExitCode is read.
$null=$run.Handle
if(!$run.WaitForExit(119000)){$run.Kill();throw 'limit'}
$run.WaitForExit()
if($null -ne $run.ExitCode -and $run.ExitCode -ne 0){throw 'sensitivity exit'}
& "$PSScriptRoot/CheckSensitivity.ps1" -Path $dest
Get-Content "$dest/worker1.log"
