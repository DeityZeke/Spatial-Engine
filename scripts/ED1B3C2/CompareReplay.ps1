param([string]$Root='artifacts/ed3c2')
$ErrorActionPreference='Stop'
Set-Location "$PSScriptRoot/../.."
dotnet "$Root/clean/src/examples/Environmental.Dynamics.Sample/bin/Release/net11.0/Dynamics.Sample.dll" "$Root/frames.json"
if($LASTEXITCODE){throw 'sample'}
$stored=[IO.File]::ReadAllText((Resolve-Path docs/evidence/ed.1b.3c/replay.html))
$old=[IO.File]::ReadAllText((Resolve-Path "$Root/original/frames.json")).Trim()
$new=[IO.File]::ReadAllText((Resolve-Path "$Root/frames.json")).Trim()
if(!$stored.Contains($old)){throw 'stored 3C replay differs from rebuilt 3C'}
# Compare serialized doubles before PowerShell parses numbers.
$pattern='"Budget":\{[^}]+\}|"(AirMass|singleSmoke|singleDust)":[-+0-9.eE]+'
if(($old -creplace $pattern,'') -cne ($new -creplace $pattern,'')){throw 'physical, event, crossing mismatch'}
$x=($old|ConvertFrom-Json).frames
$y=($new|ConvertFrom-Json).frames
if($x.Count -ne 89 -or $y.Count -ne 89){throw 'duration'}
foreach($k in 'smoke','dust'){
    $peak=[ordered]@{}
    foreach($p in $x[0].$k.Budget.PSObject.Properties.Name){$peak[$p]=0.0}
    $air=0.0;$system=0.0;$change=0.0
    $single="single$k"
    foreach($i in 0..88){
        $q=$y[$i].$k
        $b=$q.Budget
        if($y[$i].$single -ne $q.AirMass -or $x[$i].$single -ne $x[$i].$k.AirMass){throw 'single owner result'}
        $change=[Math]::Max($change,[Math]::Abs([double]$q.AirMass-$x[$i].$k.AirMass))
        if(!($change -le 1e-9)){throw 'mass change'}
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
    "PASS $k 89 exact serialized records outside Budget and derived air totals. Peak total change $change g. Sealed 0.5 g. Final stores $($q.Stores). Decimal re-sum peak residuals air $air system $system g"
    "Maximum absolute change (g) $($peak|ConvertTo-Json -Compress)"
}
"PASS stored and rebuilt control identical. Final east $($y[-1].east) west $($y[-1].west)"
