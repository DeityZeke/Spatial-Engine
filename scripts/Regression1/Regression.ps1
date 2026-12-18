param([switch]$Full,[switch]$Offline,[string]$Revision='HEAD',
      [string]$Output="artifacts/smoke-$([guid]::NewGuid().ToString('N').Substring(0,8))")
# From the repository root. No time gate in ordinary correctness verification.
$ErrorActionPreference='Stop'
if(Test-Path $Output){throw 'Choose a fresh output path'}
$dest="$Output/evidence"
$trees="$Output/trees"
$run=@{Out=$trees;Evidence=$dest;Candidate=$Revision}
if($Offline){
    $saved="docs/evidence/regression.1"
    New-Item -ItemType Directory $dest -Force | Out-Null
    Copy-Item "$saved/*.jsonl","$saved/launches.csv" $dest
}else{
    & "$PSScriptRoot/Run.ps1" @run -Build 'H0,H2,P'
    & "$PSScriptRoot/Proof.ps1" -Out $trees
    $sets=@('H0 H2 P')
    if($Full){$sets+=@('P H2 H0','H2 H0 P')}
    for($i=1;$i -le $sets.Count;$i++){
        foreach($id in $sets[$i-1].Split(' ')){
            $jobs="integrated-$id-short-$i"
            if($Full){$jobs="history-$id-accumulation-$i,canonical-$id-full-$i"}
            & "$PSScriptRoot/Run.ps1" @run -Jobs $jobs
        }
    }
}
dotnet run --file "$PSScriptRoot/Report.cs" -- $dest
if($LASTEXITCODE){throw 'State or evidence mismatch'}
if($Offline){
    foreach($file in 'summary.csv','phases.csv','windows.csv','pairs.csv','states.json','diagnostics.json','index.html'){
        $old=[IO.File]::ReadAllText((Resolve-Path "$saved/$file")).Replace("`r","")
        $new=[IO.File]::ReadAllText((Resolve-Path "$dest/$file")).Replace("`r","")
        if($old -cne $new){throw "Changed output $file"}
    }
    "PASS regenerated report and dashboard"
}
$rows=Import-Csv "$dest/summary.csv"
$flags=0
foreach($id in 'H0','H2'){
    foreach($r in $rows|Where-Object {$_.id -eq 'P' -and $_.lane -eq 'C3' -and $_.name -in 'advance-total','loaded-advance250'}){
        $ref=$rows|Where-Object {$_.id -eq $id -and $_.series -eq $r.series -and $_.name -eq $r.name -and $_.lane -eq $r.lane}
        if(!$ref){throw "Missing $id"}
        $pct=[Math]::Round(100*([double]$r.ms/[double]$ref.ms-1),1)
        "$($r.series) $($r.name) P vs $id $pct% elapsed"
        if($Full -and ($ref.stable -ne 'True' -or $r.stable -ne 'True')){
            Write-Warning 'Unstable series. Inspect worker ranges.'
            $flags++
        }elseif($pct -gt 5){
            Write-Warning 'Potential slowdown. Inspect duplicates and repeat on an idle machine.'
            $flags++
        }
    }
}
"Review flags $flags. Evidence in $dest"
