param([Parameter(Mandatory)][string]$Folder,[string]$Godot='D:\Program Files\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe')
# Use one fresh process in an imported MeasureWorld export. No forced cache eviction.
$ErrorActionPreference='Stop'
$root=(Resolve-Path $Folder).Path
$path="$root/src/games/Spatial.PlayableWorld"
$env:PW_TEST='buildSurveyHeatEdit'
$env:PW_CLIP='0'
$env:PW_DIR=(New-Item -ItemType Directory "$root/cold").FullName
$clock=[Diagnostics.Stopwatch]::StartNew()
$p=Start-Process -FilePath $Godot -ArgumentList "--path `"$path`" --resolution 1920x1080 --disable-vsync --quit-after 90000 --max-fps 60" -WindowStyle Hidden -PassThru -RedirectStandardOutput "$root/cold.log" -RedirectStandardError "$root/cold.err"
while(!$p.HasExited -and !(Select-String "$root/cold.log" -Pattern '^DISPLAY ')){Start-Sleep -Milliseconds 10}
$ms=$clock.Elapsed.TotalMilliseconds
$p.WaitForExit()
if($p.ExitCode -or !(Select-String "$root/cold.log" -Pattern ' PASS') -or (Select-String "$root/cold.err" -Pattern 'ERROR:|Exception')){throw 'startup'}
"Process launch to DISPLAY line $ms ms" | Set-Content "$root/startup.txt"
