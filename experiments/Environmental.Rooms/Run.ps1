param([string]$Output='artifacts/ef1/replay')
$ErrorActionPreference='Stop'
Push-Location "$PSScriptRoot/../.."
$tier=$env:DOTNET_TieredCompilation
$pgo=$env:DOTNET_TieredPGO
try {
    $root=(New-Item -ItemType Directory -Force $Output).FullName
    git rev-parse HEAD | Set-Content -Encoding ascii "$root/revision.txt"
    dotnet build experiments/Environmental.Rooms -c Release
    if($LASTEXITCODE){throw 'Build failed'}
    $exe='experiments/Environmental.Rooms/bin/Release/net11.0/Rooms.dll'
    $env:DOTNET_TieredCompilation=$env:DOTNET_TieredPGO=$null
    dotnet $exe $root check
    if($LASTEXITCODE){throw 'Diagnostics failed'}
    $end=Import-Csv "$root/history.csv" | Where-Object { $_.hz -eq 10 -and $_.second -eq 180 -and $_.mirror -eq 'False' }
    foreach($mode in 'default','pinned'){
        if($mode -eq 'pinned'){$env:DOTNET_TieredCompilation=$env:DOTNET_TieredPGO='0'}
        foreach($rotation in 0..2){
            $target="$root/$mode$rotation"
            dotnet $exe $target $rotation
            if($LASTEXITCODE){throw $target}
            $rows=Import-Csv "$target/cost.csv"
            if($rows.Count -ne 5){throw 'Missing trajectory'}
            foreach($row in $rows){
                $expected=($end | Where-Object mode -eq $row.mode).massB
                if(!$expected -or $row.endMassB -ne $expected){throw "Timing output mismatch $target $($row.mode)"}
            }
            Write-Output "Verified $target"
        }
    }
} finally {
    $env:DOTNET_TieredCompilation=$tier
    $env:DOTNET_TieredPGO=$pgo
    Pop-Location
}
