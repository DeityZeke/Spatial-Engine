param([string]$Output = "artifacts/ef.4c")
$ErrorActionPreference = 'Stop'
Push-Location "$PSScriptRoot/../.."
try {
    $dest = (New-Item -ItemType Directory -Force $Output).FullName
    dotnet build examples/Spatial.Observations.Sample -c Release
    if ($LASTEXITCODE) { throw "Build failed" }
    foreach ($i in 1..3) {
        $path = "$dest/worker$i.csv"
        if (Test-Path -LiteralPath $path) { throw "Select an empty output directory" }
        dotnet examples/Spatial.Observations.Sample/bin/Release/net11.0/Spatial.Observations.Sample.dll measure $path |
            Set-Content -Encoding UTF8 "$dest/worker$i.txt"
        if ($LASTEXITCODE) { throw "Worker $i failed" }
        Get-Content -LiteralPath "$dest/worker$i.txt"
    }
} finally { Pop-Location }
