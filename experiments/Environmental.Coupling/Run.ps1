param([string]$Output='artifacts/ef2a/replay')
$ErrorActionPreference='Stop'
Push-Location "$PSScriptRoot/../.."
$tier=$env:DOTNET_TieredCompilation
$pgo=$env:DOTNET_TieredPGO
try {
    $root=(New-Item -ItemType Directory -Force $Output).FullName
    git rev-parse HEAD | Set-Content -Encoding ascii "$root/revision.txt"
    dotnet build experiments/Environmental.Coupling -c Release
    if($LASTEXITCODE){throw 'Build failed'}
    $exe='experiments/Environmental.Coupling/bin/Release/net11.0/Coupling.dll'
    $env:DOTNET_TieredCompilation=$env:DOTNET_TieredPGO=$null
    foreach($worker in 0..3){
        $name="default$worker"
        if($worker -eq 3){$name='pinned';$env:DOTNET_TieredCompilation=$env:DOTNET_TieredPGO='0'}
        dotnet $exe "$root/$name" ($worker%3)
        if($LASTEXITCODE){throw $name}
        if(!$worker){$control=Import-Csv "$root/$name/cost.csv"}
        foreach($row in Import-Csv "$root/$name/cost.csv"){
            $ref=$control | Where-Object policy -eq $row.policy
            if($row.signature -ne $ref.signature -or $row.sweeps -ne $ref.sweeps){throw $row.policy}
        }
        Write-Output "Verified $name"
    }
    $env:DOTNET_TieredCompilation=$env:DOTNET_TieredPGO=$null
    dotnet $exe $root check
    if($LASTEXITCODE){throw 'Diagnostics failed'}
    $rows=Import-Csv "$root/outcomes.csv" | Where-Object scenario -eq main
    foreach($row in $rows){
        if(($control | Where-Object policy -eq $row.policy).sweeps -ne $row.sweeps){throw $row.policy}
    }
} finally {
    $env:DOTNET_TieredCompilation=$tier
    $env:DOTNET_TieredPGO=$pgo
    Pop-Location
}
