param([Parameter(Mandatory)][string]$OutDir,[switch]$Prepare)
$ErrorActionPreference='Stop'
Set-Location "$PSScriptRoot/../.."
$env:DOTNET_GCHeapHardLimit='80000000'
$rev='85f03d4e76d9b4e5273a79c50a7e542b20261b7d'
$old='experiments/Environmental.Mixing'
$vert='experiments/Environmental.VerticalMomentum'
git diff --exit-code $rev -- $old $vert
if($LASTEXITCODE){throw 'history drift'}
if($Prepare){
    $null=New-Item -ItemType Directory "$OutDir/source"
    git archive --format=tar -o "$OutDir/history.tar" $rev Directory.Build.props $old $vert docs/evidence/ed.1b.1/summary.csv
    if($LASTEXITCODE){throw 'archive'}
    tar -xf "$OutDir/history.tar" -C "$OutDir/source"
    if($LASTEXITCODE){throw 'extract'}
}
$dir=(Resolve-Path $OutDir).Path
Push-Location "$dir/source"
try{
    dotnet run -c Release --project $old -- control
    if($LASTEXITCODE){throw 'historical parity'}
}finally{Pop-Location}
dotnet build $PSScriptRoot -c Release "-p:HistoryRoot=$dir/source/experiments"
if($LASTEXITCODE){throw 'build'}
dotnet "$PSScriptRoot/bin/Release/net11.0/Transport.dll" control $dir
if($LASTEXITCODE){throw 'parity'}
