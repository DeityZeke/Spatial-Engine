param([string]$Revision,[string]$Folder,[string]$Godot='D:\Program Files\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe',[switch]$Candidate)
# From repository root. Export sources only, never reuse editor build output.
$ErrorActionPreference='Stop'
$root=(New-Item -ItemType Directory $Folder).FullName
git rev-parse $Revision | Set-Content "$root/revision.txt"
$game='games/Spatial.PlayableWorld'
$paths=@('Directory.Build.props','global.json',$game,'src/Spatial.Core.Next','src/Spatial.Objects','src/Spatial.Volumes','src/Spatial.Observations')
if($Candidate){$paths+=@('src/Spatial.Core/CellRayStepper.cs','experiments/Environmental.Dynamics')}
else{$paths+=@('src/Spatial.Core','src/Spatial.Thermal')}
git archive --format=zip -o "$root/source.zip" $Revision -- $paths
if($LASTEXITCODE){throw 'archive'}
Add-Type -AssemblyName System.IO.Compression.FileSystem
[IO.Compression.ZipFile]::ExtractToDirectory("$root/source.zip","$root/src")
$path="$root/src/$game"
dotnet build "$path/Spatial.PlayableWorld.csproj" > "$root/build.log"
if($LASTEXITCODE){throw 'build'}
& $Godot --headless --path $path --import > "$root/import.log"
if($LASTEXITCODE){throw 'import'}
function Invoke-Route([string]$mode,[string]$name,[int]$cap){
    $env:PW_TEST="buildSurvey$mode"
    $env:PW_CLIP='0'
    $env:PW_DIR=(New-Item -ItemType Directory "$root/$name").FullName
    $p=Start-Process -FilePath $Godot -ArgumentList "--path `"$path`" --resolution 1920x1080 --disable-vsync --quit-after 90000 --max-fps $cap" -WindowStyle Hidden -PassThru -Wait -RedirectStandardOutput "$root/$name.log" -RedirectStandardError "$root/$name.err"
    if($p.ExitCode -or !(Select-String "$root/$name.log" -Pattern ' PASS') -or (Select-String "$root/$name.err" -Pattern 'ERROR:|Exception')){throw $name}
}
foreach($i in 1..3){Invoke-Route HeatLong "minute$i" 60}
foreach($cap in 60,0){
    Invoke-Route Baseline "base$cap" $cap
    Invoke-Route HeatTime "metrics$cap" $cap
    if($Candidate){
        Invoke-Route Wind "wind$cap" $cap
        Invoke-Route Isolated "heat$cap" $cap
    }
}
