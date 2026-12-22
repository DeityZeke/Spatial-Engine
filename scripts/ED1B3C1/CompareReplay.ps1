param([string]$Root='artifacts/ed3c1')
$ErrorActionPreference='Stop'
Set-Location "$PSScriptRoot/../.."
dotnet "$Root/clean/src/examples/Environmental.Dynamics.Sample/bin/Release/net11.0/Dynamics.Sample.dll" "$Root/frames.json"
if($LASTEXITCODE){throw 'sample'}
$stored=[IO.File]::ReadAllText((Resolve-Path docs/evidence/ed.1b.3c/replay.html))
$old=[IO.File]::ReadAllText((Resolve-Path "$Root/control/frames.json")).Trim()
$new=[IO.File]::ReadAllText((Resolve-Path "$Root/frames.json")).Trim()
if(!$stored.Contains($old)){throw 'stored 3C replay differs from rebuilt 3C'}
# Compare serialized doubles before PowerShell parses numbers.
$pattern='"Budget":\{[^}]+\}'
if(($old -creplace $pattern,'') -cne ($new -creplace $pattern,'')){throw 'physical, event, crossing or single-owner mismatch'}
$x=($old|ConvertFrom-Json).frames
$y=($new|ConvertFrom-Json).frames
if($x.Count -ne 89 -or $y.Count -ne 89){throw 'duration'}
foreach($k in 'smoke','dust'){
    $peak=[ordered]@{}
    foreach($p in $x[0].$k.Budget.PSObject.Properties.Name){$peak[$p]=0.0}
    $air=0.0;$system=0.0
    foreach($i in 0..88){
        $q=$y[$i].$k
        $b=$q.Budget
        if($q.Time -ne $i){throw 'time'}
        foreach($p in @($peak.Keys)){
            $peak[$p]=[Math]::Max($peak[$p],[Math]::Abs([double]$b.$p-$x[$i].$k.Budget.$p))
            if(!($peak[$p] -le 1e-9)){throw $p}
        }
        [decimal]$mass=0
        $sealed=0.0
        foreach($cell in $q.Cells){
            $mass+=[decimal]$cell[1]
            if($cell[0] -eq 134){$sealed=$cell[1]}
        }
        if($sealed -ne .5 -or [Math]::Abs([double]$mass-$q.AirMass) -gt 1e-9){throw 'cavity or mass'}
        $air=[Math]::Max($air,[Math]::Abs([double]($mass-[decimal]$b.InitialAir-[decimal]$b.Released+[decimal]$b.Removed)))
        foreach($s in $q.Stores){$mass+=[decimal]$s}
        $system=[Math]::Max($system,[Math]::Abs([double]($mass-[decimal]$b.InitialSystem-[decimal]$b.Added+[decimal]$b.Lost)))
    }
    if(!($air -le 1e-9 -and $system -le 1e-9)){throw 'independent balance'}
    "PASS $k 89 exact serialized records outside Budget. Sealed 0.5 g. Final stores $($q.Stores). Decimal re-sum peak residuals air $air system $system g"
    "Maximum absolute change (g) $($peak|ConvertTo-Json -Compress)"
}
"PASS stored and rebuilt control identical. Final east $($y[-1].east) west $($y[-1].west)"
