param([Parameter(Mandatory)][string]$Output)
$ErrorActionPreference='Stop'
Set-Location "$PSScriptRoot/../.."
$dir=(New-Item -ItemType Directory $Output).FullName
$rev='27fb83c10aef0995c40647bba5304d9cc91f2c72'
git archive --format=tar "--output=$dir/source.tar" $rev -- Directory.Build.props global.json src eng/SpatialLab.Runtime.slnx tests/PrivateMath
if($LASTEXITCODE){throw 'source export'}
tar -xf "$dir/source.tar" -C $dir
if($LASTEXITCODE){throw 'unpack'}
Get-ChildItem "$dir/src","$dir/tests" -Recurse -File |ForEach-Object {$_.IsReadOnly=$true}
dotnet build "$dir/eng/SpatialLab.Runtime.slnx" -c Release *> "$dir/runtime.log"
if($LASTEXITCODE){throw 'runtime'}
dotnet build "$dir/tests/PrivateMath" -c Release *> "$dir/build.log"
if($LASTEXITCODE){throw 'control'}
$math="$dir/tests/PrivateMath/bin/Release/net11.0/Spatial.Benchmarks.dll"
dotnet $math --strict | Set-Content "$dir/historical.txt" -Encoding ascii
if($LASTEXITCODE -ne 1 -or (Select-String -Path "$dir/historical.txt" -Pattern 'PASS .* differential').Count -ne 3){throw 'expected historical digests and strict failure'}
Get-Content "$dir/historical.txt"
