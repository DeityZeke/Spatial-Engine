param([string]$Output='artifacts/ef2d/replay')
$ErrorActionPreference='Stop'
Push-Location "$PSScriptRoot/../.."
$tier=$env:DOTNET_TieredCompilation
$pgo=$env:DOTNET_TieredPGO
try {
    $root=(New-Item -ItemType Directory -Force $Output).FullName
    git rev-parse HEAD | Set-Content -Encoding ascii "$root/revision.txt"
    dotnet build experiments/Environmental.Hierarchy -c Release
    if($LASTEXITCODE){throw 'Build failed'}
    $exe='experiments/Environmental.Hierarchy/bin/Release/net11.0/Hierarchy.dll'
    $env:DOTNET_TieredCompilation=$env:DOTNET_TieredPGO=$null
    foreach($worker in 0..3){
        $name="default$worker"
        if($worker -eq 3){
            $name='pinned'
            $env:DOTNET_TieredCompilation=$env:DOTNET_TieredPGO='0'
        }
        dotnet $exe "$root/$name" ($worker%4)
        if($LASTEXITCODE){throw $name}
        Write-Output "Completed $name"
    }
    $env:DOTNET_TieredCompilation=$env:DOTNET_TieredPGO=$null
    dotnet $exe $root check
    if($LASTEXITCODE){throw 'Diagnostics failed'}
    dotnet $exe $root samples
    if($LASTEXITCODE){throw "Sampling failed"}
    dotnet $exe $root repeat
    if($LASTEXITCODE){throw "Warm sensitivity failed"}
    $env:DOTNET_TieredCompilation=$env:DOTNET_TieredPGO="0"
    dotnet $exe $root probe
    if($LASTEXITCODE){throw "Projections failed"}
    dotnet $exe "$root/pinned" samples
    if($LASTEXITCODE){throw "Pinned sampling failed"}
    dotnet $exe $root supplement
    if($LASTEXITCODE){throw "Supplement failed"}
    & "$PSScriptRoot/Verify.ps1" -Evidence $root
} finally {
    $env:DOTNET_TieredCompilation=$tier
    $env:DOTNET_TieredPGO=$pgo
    Pop-Location
}
