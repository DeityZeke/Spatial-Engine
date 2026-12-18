param([string]$Source='docs/evidence/consolidation.2e',[string]$Dest='artifacts/report2e',[switch]$Verify)
$ErrorActionPreference='Stop'
if($Verify -and (Test-Path $Dest) -and ((Resolve-Path $Source).Path -eq (Resolve-Path $Dest).Path)){
    throw 'Use a separate output directory for verification.'
}
dotnet run -c Release --project "$PSScriptRoot/Report" -- $Source $Dest "$PSScriptRoot/Dashboard.html"
if($LASTEXITCODE){throw 'Report failed'}
foreach($name in 'summary.csv','workers.csv','pairs.csv','phases.csv','index.html','dashboard.json','latency.json','diagnostics.json','ownership.json'){
    $file=(Resolve-Path (Join-Path $Dest $name)).Path
    # Match the repository's LF text policy even on Windows.
    if($name.EndsWith('.csv')){
        [IO.File]::WriteAllText($file,[IO.File]::ReadAllText($file).Replace("`r`n","`n"))
    }
    if($Verify){
        $expected=[IO.File]::ReadAllText((Resolve-Path (Join-Path $Source $name)).Path).Replace("`r`n","`n")
        if(![string]::Equals($expected,[IO.File]::ReadAllText($file),[StringComparison]::Ordinal)){
            throw "Evidence mismatch in $name"
        }
        Write-Output "Verified $name"
    }
}
