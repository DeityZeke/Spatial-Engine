param([string]$Output='artifacts/ar1d3a')
$ErrorActionPreference='Stop'
Set-Location "$PSScriptRoot/../.."
$out=(New-Item -ItemType Directory $Output).FullName
git archive --format=zip -o "$out/base.zip" ddd5f93 -- global.json Directory.Build.props SpatialLab.slnx eng src examples tests experiments fixtures tools games scripts benchmarks archive docs/evidence/ed.1a docs/evidence/ed.1b.1 docs/evidence/ed.1b.2 docs/evidence/ed.1b.3 docs/evidence/ed.1b.3a docs/evidence/consolidation.2e docs/evidence/sandbox.6b
if($LASTEXITCODE){throw 'archive'}
Add-Type -AssemblyName System.IO.Compression.FileSystem
[IO.Compression.ZipFile]::ExtractToDirectory("$out/base.zip","$out/base")
Set-Location "$out/base"
function Invoke-Review([string]$name,[string]$file,[string[]]$options){
    powershell -NoProfile -ExecutionPolicy Bypass -File $file -Output "$out/$name" @options > "$out/$name.log"
    if($LASTEXITCODE){throw $name}
    "PASS $name"
}
Invoke-Review ordinary eng/Verify.ps1 @()
Invoke-Review full eng/Verify.ps1 @('-Full')
$game='games/Spatial.PlayableWorld'
dotnet build "$game/Spatial.PlayableWorld.csproj" > "$out/game.log"
if($LASTEXITCODE){throw 'game'}
dotnet run -c Release --project tests/Windward.Replay -- "$game/.godot/mono/temp/bin/Debug" > "$out/replay.log"
if($LASTEXITCODE){throw 'replay'}
Invoke-Review history experiments/Environmental.Dynamics/Verify.ps1 @('-History')
