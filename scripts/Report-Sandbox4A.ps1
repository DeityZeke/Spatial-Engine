param([string]$Directory='docs/evidence/sandbox.4a')
$ErrorActionPreference='Stop'
$out=(Resolve-Path $Directory).Path
function Read-Result($key) { Get-Content "$out/$key.json" -Encoding utf8 -Raw | ConvertFrom-Json }
function Get-Percentile($values,[double]$q=.5) {
    [double[]]$data=$values
    [Array]::Sort($data)
    if (!$data.Length) { throw "No observations" }
    $data[[math]::Ceiling($data.Length*$q)-1]
}
function Get-Drift($v) {
    $first=Get-Percentile $v[0..2]
    $last=Get-Percentile $v[6..8]
    [math]::Round(100*($last/$first-1),2)
}
function Get-Total($values) { ($values|Measure-Object -Sum).Sum }
function Write-Table($rows,$file) { $rows | Export-Csv "$out/$file.csv" -NoTypeInformation -Encoding UTF8 }
$records=@{}
$aggregate=foreach($mode in 'static','edit') {
    foreach($round in 1..3) {
        foreach($label in 'F','Repeat','N','M') {
            $r=Read-Result "$label-$mode-$round"
            $ms=1000/$r.Frequency
            $e=@($r.episodes|Where-Object e -ge 0)
            $t=[double[]]$e.ticks
            $changes=@($r.episodes.edits|Where-Object t -gt 0)
            $records["$mode-$round-$label"]=$e
            $cpu=(Get-Total $e.cpu100ns)/90000
            [pscustomobject]@{
                mode=$mode;round=$round;label=$label;pid=$r.ProcessId
                coldMs=$r.episodes[0].edits[0].PrepareTicks*$ms; firstMs=$r.episodes[0].elapsed*$ms
                propMs=(Get-Percentile $e.propagate)*$ms; pubMs=(Get-Percentile $e.published)*$ms
                episodeMs=(Get-Percentile $e.elapsed)*$ms;meanCpuMs=$cpu
                geometryMs=(Get-Percentile $e.geometry)*$ms
                driftProp=Get-Drift $e.propagate;driftPub=Get-Drift $e.published;driftEpisode=Get-Drift $e.elapsed
                tick50=(Get-Percentile $t)*$ms;tick95=(Get-Percentile $t .95)*$ms
                tick99=(Get-Percentile $t .99)*$ms;tickMax=(Get-Percentile $t 1)*$ms
                change50=$(if($changes){(Get-Percentile $changes.response)*$ms})
                change95=$(if($changes){(Get-Percentile $changes.response .95)*$ms})
                change99=$(if($changes){(Get-Percentile $changes.response .99)*$ms})
                changeMax=$(if($changes){(Get-Percentile $changes.response 1)*$ms})
                allocation=Get-Percentile $e.allocation; peakHeap=Get-Percentile $e.live 1
                gen0=Get-Total ($e|ForEach-Object {$_.collections[0]})
                gen1=Get-Total ($e|ForEach-Object {$_.collections[1]})
                gen2=Get-Total ($e|ForEach-Object {$_.collections[2]})
                pauseMs=(Get-Total $e.pause100ns)/10000;loh=Get-Percentile $e.lohAfter 1
                samples=$e[0].Samples;checksum=$e[0].checksum
            }
        }
    }
}
Write-Table $aggregate workers
$windows=foreach($mode in 'static','edit') {
    foreach($round in 1..3) {
        foreach($label in 'F','Repeat','N','M') {
            $e=$records["$mode-$round-$label"]
            foreach($start in 0,3,6) {
                $slice=$e[$start..($start+2)]
                [pscustomobject]@{mode=$mode;round=$round;label=$label;first=$start
                    propMs=(Get-Percentile $slice.propagate)*$ms
                    publishedMs=(Get-Percentile $slice.published)*$ms
                    fullMs=(Get-Percentile $slice.elapsed)*$ms}
            }
        }
    }
}
Write-Table $windows windows
$verdicts=foreach($mode in 'static','edit') {
    foreach($key in 'propagate','published','elapsed') {
        $noise=0.0
        $minimum=[double]::PositiveInfinity
        $rows=foreach($round in 1..3) {
            $med=@{}
            foreach($label in 'F','Repeat','N','M') {
                $values=$records["$mode-$round-$label"].$key
                $minimum=[math]::Min($minimum,(Get-Percentile $values .01))
                $med[$label]=Get-Percentile $values
            }
            $noise=[math]::Max($noise,[math]::Abs($med.Repeat/$med.F-1))
            $fine=[math]::Min($med.F,$med.Repeat)
            [pscustomobject]@{N=1-$med.N/$fine;M=1-$med.M/$fine;Merge=1-$med.M/$med.N}
        }
        $gate=[math]::Max(.1,2*$noise)
        foreach($comparison in 'N','Merge','M') {
            $s=$rows.$comparison
            [pscustomobject]@{mode=$mode;phase=$key;candidate=$comparison
                noise=[math]::Round(100*$noise,2);threshold=[math]::Round(100*$gate,2)
                r1=[math]::Round(100*$s[0],2);r2=[math]::Round(100*$s[1],2);r3=[math]::Round(100*$s[2],2)
                gate=if($minimum -lt 100){'inconclusive'}elseif(($s|Measure-Object -Minimum).Minimum -ge $gate){'met'}else{'missed'}
            }
        }
    }
}
Write-Table $verdicts verdicts
$verdicts|Format-Table
$reuse=foreach($label in 'F','Repeat','N','M') {
    foreach($round in 1..3) {
        foreach($ticks in 1,10,100) {
            $e=$records["static-$round-$label"]
            $times=@($e|ForEach-Object {Get-Total $_.ticks[0..($ticks-1)]})
            [pscustomobject]@{label=$label;round=$round;ticks=$ticks;ms=(Get-Percentile $times)*$ms;
                reuseMs=(Get-Percentile @($e|ForEach-Object {Get-Total $_.ticks[1..99]}))*$ms}
        }
    }
}
Write-Table $reuse reuse
$detail=foreach($mode in 'static','edit') {
    foreach($label in 'F','N','M') {
        $d=Read-Result "$label-$mode-detail"
        $e=@($d.episodes|Where-Object e -ge 0)
        $w=$e[0].edits[0].work
        $builds=$e.edits.work
        [pscustomobject]@{mode=$mode;label=$label;queries=$w.Queries;visits=$w.Visits;
            split=$w.Splits;merge=$w.Merges;fine=$w.Cells;sends=$w.Sends;writes=$w.Writes
            evidenceUs=(Get-Percentile $builds.EvidenceTicks)*$ms*1000
            frontsUs=(Get-Percentile $builds.FrontTicks)*$ms*1000
            routingUs=(Get-Percentile $builds.RoutingTicks)*$ms*1000
            mergeUs=(Get-Percentile $builds.MergeTicks)*$ms*1000
            clearUs=(Get-Percentile $builds.ClearTicks)*$ms*1000
            scratch=$w.ScratchBytes;payload=$e[0].edits[0].PayloadBytes
            samplesMs=(Get-Percentile $e.SamplingTicks)*$ms;movementMs=(Get-Percentile $e.MovementTicks)*$ms
            totalMs=(Get-Percentile $e.elapsed)*$ms}
    }
}
Write-Table $detail detail
$diag=Read-Result diagnostic
$upstream=foreach($row in $diag.rows) {
    $w=$row.proof.work
    [pscustomobject]@{distance=$row.variant;onset=$row.profile.onset;opening=$row.opening;bypass=$row.bypass
        rejected=$w.Capacity+$w.EarlyRejected+$w.Inaccessible;early=$w.EarlySent;lookups=$w.Lookups;updates=$w.Updates;
        sends=$w.EarlySends;prepUs=(Get-Percentile $row.ticks)*$ms*1000;stationary=$row.still.Count
        turn95=$row.summary.angles.p95;peak=$row.summary.angles.max;sharp=$row.summary.angles.sharp
        attempts=$row.summary.Attempts;trapped=Get-Total $row.summary.sites.status.trapped
        passed=Get-Total $row.summary.sites.passage;outside=Get-Total $row.summary.sites.bypass}
}
Write-Table $upstream upstream
$counts=foreach($trial in $diag.counts) {
    $n=$trial.size
    $pass=Get-Total $trial.summary.sites.passage
    $outside=Get-Total $trial.summary.sites.bypass
    [pscustomobject]@{n=$n;ms=$trial.elapsed*$ms;steps=$trial.summary.Samples;
        opening=$pass-$outside;bypass=$outside;nonpass=$n-$pass
        openFraction=($pass-$outside)/$n;downstreamRms8=$trial.clouds[7].downstream.rms}
}
Write-Table $counts counts
$cohorts=foreach($r in 3,5) {
    foreach($smooth in $false,$true) {
        foreach($toggle in $false,$true) {
            $replay=Read-Result "wall-$r-6-$smooth-$toggle"
            foreach($g in ($replay.Points|Group-Object Cohort)) {
                foreach($route in 'gap','bypass','none') {
                    $subset=@($g.Group|Where-Object {
                        if ($route -eq 'none') {$_.Passage -eq 0}
                        elseif ($route -eq 'gap') {$_.Passage -gt 0 -and !$_.Exterior}
                        else {$_.Exterior}
                    })
                    [pscustomobject]@{radius=$r;smooth=$smooth;toggle=$toggle;cohort=$g.Name;total=$g.Count
                        route=$route;resolved=$subset.Count
                        exited=@($subset|Where-Object Status -eq exited).Count
                        engulfed=@($subset|Where-Object Status -eq engulfed).Count
                        trapped=@($subset|Where-Object Status -eq trapped).Count
                        pending=@($subset|Where-Object Status -eq pending).Count
                        unresolved=@($subset|Where-Object Status -eq unresolved).Count}
                }
            }
        }
    }
}
Write-Table $cohorts cohorts
$planes=foreach($case in (Read-Result proofs)) {
    if(!$case.name){$case=$case.edited}
    for($k=0;$k -lt $case.sums.Count;$k++) {
        $q=$case.sums[$k]
        [pscustomobject]@{case=$case.name;k=$k;flux=$q;residual=if($k){$case.sums[$k-1]-$q}else{$case.work.Prescribed-$q}}
    }
}
Write-Table $planes planes
$hosts=foreach($i in 1..3) {
    if(Test-Path "$out/render-$i.json") {
        $hostData=Read-Result "render-$i"
        foreach($case in $hostData.results) {
            $t=$case.frames
            [pscustomobject]@{round=$i;smoke=$case.smoke;frames=$t.Count;p50=Get-Percentile $t
                p95=Get-Percentile $t .95;p99=Get-Percentile $t .99;peak=Get-Percentile $t 1
                over25=@($t|Where-Object {$_ -gt 25}).Count;closeUs=$case.changes[0].response*$ms*1000
                openUs=$case.changes[1].response*$ms*1000;checksum=$case.checksum}
        }
    }
}
if($hosts){Write-Table $hosts hosts}

Add-Type -AssemblyName System.Windows.Forms.DataVisualization
Add-Type -AssemblyName System.Drawing
function New-WindPlot($name,$title,$xlabel,$ylabel,$series,[switch]$Columns,[switch]$Log,[switch]$Zoom) {
    $chart=[Windows.Forms.DataVisualization.Charting.Chart]::new()
    try {
        $chart.Width=1120
        $chart.Height=540
        $area=$chart.ChartAreas.Add('Data')
        $area.AxisX.Title=$xlabel
        $area.AxisY.Title=$ylabel
        $area.AxisX.MajorGrid.Enabled=$false
        $area.AxisX.IsStartedFromZero=$false
        $area.AxisY.MajorGrid.LineColor=[Drawing.Color]::Gainsboro
        $area.AxisY.IsStartedFromZero=!$Zoom
        $area.AxisY.IsLogarithmic=$Log.IsPresent
        foreach ($axis in $area.AxisX,$area.AxisY) {
            $axis.TitleFont=[Drawing.Font]::new('Segoe UI',11)
            $axis.LabelStyle.Font=[Drawing.Font]::new('Segoe UI',10)
        }
        if ($Columns) { $area.AxisX.Interval=1 }
        else { $area.AxisX.Minimum=0 }
        $area.AxisY.LabelStyle.Format='0.####'
        $chart.Titles.Add($title).Font=[Drawing.Font]::new('Segoe UI',16,[Drawing.FontStyle]::Bold)
        $chart.Legends.Add('Legend').Docking='Bottom'
        $colors='#17668D','#D56722','#118775','#734899'
        $i=0
        foreach($pair in $series.GetEnumerator()) {
            $line=$chart.Series.Add($pair.Key)
            $line.Color=[Drawing.ColorTranslator]::FromHtml($colors[$i])
            $line.ChartType=if($Columns){'Column'}else{'Line'}
            $line.BorderWidth=3
            if (!$Columns) {
                $line.MarkerStyle='Circle'
                $line.MarkerSize=4
                if ($i -eq 1) { $line.BorderDashStyle='Dash' }
            }
            $x=$pair.Value.X
            $y=$pair.Value.Y
            if ($x.Count -lt 2 -or $x.Count -ne $y.Count) { throw "Invalid plot $name" }
            for ($j=0; $j -lt $x.Count; $j++) {
                if ($Columns) { [void]$line.Points.AddXY([string]$x[$j],[double]$y[$j]) }
                else { [void]$line.Points.AddXY([double]$x[$j],[double]$y[$j]) }
            }
            $i++
        }
        $chart.SaveImage("$out/$name.png",'Png')
    } finally { $chart.Dispose() }
}

foreach($mode in 'static','edit') {
    $series=[ordered]@{}
    foreach($label in 'F','Repeat','N','M') {
        $list=@($aggregate|Where-Object {$_.label -eq $label -and $_.mode -eq $mode})
        $series[$label]=@{X=@(1,2,3);Y=$list.propMs}
    }
    New-WindPlot "prep-$mode" "Propagation per $mode episode" 'Independent round' 'Median ms' $series -Columns
}
$series=[ordered]@{}
$series['Turns over 60 degrees']=@{X=@('A3','1','2','3','4','Blend 2');Y=$upstream.sharp}
New-WindPlot 'turns' 'Sharp turns in 512 diagnostic paths' 'Upstream distance in cells' 'Turn events' $series -Columns
