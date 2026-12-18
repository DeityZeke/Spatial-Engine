param([string]$Output='artifacts/ef2c/replay')
$ErrorActionPreference='Stop'
Push-Location "$PSScriptRoot/../.."
$tier=$env:DOTNET_TieredCompilation
$pgo=$env:DOTNET_TieredPGO
try {
    $root=(New-Item -ItemType Directory -Force $Output).FullName
    git rev-parse HEAD | Set-Content -Encoding ascii "$root/revision.txt"
    dotnet build experiments/Environmental.Pressure -c Release
    if($LASTEXITCODE){throw 'Build failed'}
    $exe='experiments/Environmental.Pressure/bin/Release/net11.0/Pressure.dll'
    $env:DOTNET_TieredCompilation=$env:DOTNET_TieredPGO=$null
    foreach($worker in 0..3){
        $name="default$worker"
        if($worker -eq 3){
            $name='pinned'
            $env:DOTNET_TieredCompilation=$env:DOTNET_TieredPGO='0'
        }
        dotnet $exe "$root/$name" ($worker%3)
        if($LASTEXITCODE){throw $name}
        Write-Output "Completed $name"
    }
    $env:DOTNET_TieredCompilation=$env:DOTNET_TieredPGO=$null
    dotnet $exe $root check
    if($LASTEXITCODE){throw 'Diagnostics failed'}
    & "$PSScriptRoot/Verify.ps1" -Evidence $root
} finally {
    $env:DOTNET_TieredCompilation=$tier
    $env:DOTNET_TieredPGO=$pgo
    Pop-Location
}
