param([string]$Directory='docs/evidence/sandbox.4b')
$ErrorActionPreference='Stop'
$out=(Resolve-Path $Directory).Path
function Read-Data($name) { Get-Content "$out/$name.json" -Encoding UTF8 -Raw | ConvertFrom-Json }
function Write-Data($name,$items) { $items | Export-Csv "$out/$name.csv" -Encoding UTF8 -NoTypeInformation }
function Get-Q($v,[double]$q=.5) {
    if($null -eq $v){return $null}
    [double[]]$s=$v
    [array]::Sort($s)
    $n=$s.Length
    if (!$n) {return $null}
    if($q -eq .5 -and ($n%2 -eq 0)){return ($s[$n/2-1]+$s[$n/2])/2}
    $s[[math]::Ceiling($n*$q)-1]
}
function Get-Sum($v) { ($v | Measure-Object -Sum).Sum }
$windows=[Collections.Generic.List[object]]::new()
$phases=[Collections.Generic.List[object]]::new()
$counts=[Collections.Generic.List[object]]::new()
$detail=[Collections.Generic.List[object]]::new()
$workers=foreach($file in Get-ChildItem "$out/perf-*.json"){
    $r=Read-Data $file.BaseName
    $us=1000000/$r.Hz
    $ms=$us/1000
    $key=$file.BaseName.Substring(5)
    $pairs=$r.windows.Episodes
    if($r.memory.Count) {
        $w=$r.memory.work
        $detail.Add([pscustomobject]@{key=$key;builds=$w.Count;scratch=$w[0].ScratchBytes
            field=$r.memory[0].PayloadBytes;held=Get-Q $r.memory.heldBytes 1
            initUs=(Get-Q $w.InitializeTicks)*$us;evidenceUs=(Get-Q $w.EvidenceTicks)*$us
            frontUs=(Get-Q $w.FrontTicks)*$us;mixUs=(Get-Q $w.MixTicks)*$us
            mergeUs=(Get-Q $w.MergeTicks)*$us;clearSpanUs=(Get-Q $w.ClearTicks)*$us
            continueUs=(Get-Q $w.WriteTicks)*$us;publishTotalUs=(Get-Sum $w.PublishTicks)*$us
            visits=$w[0].Visits;edges=$w[0].Edges;writes=$w[0].Writes})
    }
    $labels='prop','pub','full'
    foreach($type in 'Static','Dynamic') {
        $events=if($type -eq 'Static'){$pairs.Steady}else{$pairs.Dynamic}
        for($j=0;$j -lt 3;$j++){
            [double[]]$values=foreach($v in $r.windows){$v.$type[$j]*$ms}
            $early=Get-Q $values[0..2]
            $late=Get-Q $values[7..9]
            $phases.Add([pscustomobject]@{
                key=$key;label=$r.label;round=$r.round;type=$type;phase=$labels[$j]
                early=$early;middle=Get-Q $values[3..6];late=$late;ms=Get-Q $values
                drift=100*($late/$early-1);stable=$r.stable
            })
        }
        $totalMs=Get-Q $events.Cost
        $acq=Get-Q $events.Acquisition
        $sampling=Get-Q $events.Sampling
        $counts.Add([pscustomobject]@{key=$key;type=$type;episodes=$events.Count
            samples=$events[0].Samples;reuses=$(if($type -eq 'Static'){99}else{89})
            build50us=(Get-Q $events.Builds)*$us
            bind50us=(Get-Q $events.Edits)*$us
            bind95us=(Get-Q $events.Edits .95)*$us
            bind99us=(Get-Q $events.Edits .99)*$us
            bindMaxUs=(Get-Q $events.Edits 1)*$us
            reuseTotalUs=(Get-Q $events.Reuse)*$us
            geometryUs=(Get-Q $events.Geometry)*$us
            msPerSimSecond=$totalMs*$ms/10;usPerDisplayTick=$totalMs*$us/600
            allocBytes=Get-Q $events.Alloc;pauseOverlap=Get-Sum $events.Overlap
            acquisitionUs=$(if($r.memory){$acq*$us});liveMax=$(if($r.memory){Get-Q $events.High 1})
            sampleMs=$(if($r.memory){$sampling*$ms});motionMs=$(if($r.memory){(Get-Q $events.Motion)*$ms})
            samplesPerSecond=$(if($sampling){$events[0].Samples*$r.Hz/$sampling})
            checksum=$events[0].Checksum})
    }
    foreach($stage in 'warm','windows'){
        $i=0
        foreach($t in $r.$stage){
            $windows.Add([pscustomobject]@{key=$key;stage=$stage;i=$i;seconds=$t.Seconds;pairs=$t.Episodes.Count
                staticPrep=$t.Static[0]*$ms;staticPub=$t.Static[1]*$ms;staticTotal=$t.Static[2]*$ms
                editPrep=$t.Dynamic[0]*$ms;editPub=$t.Dynamic[1]*$ms;editTotal=$t.Dynamic[2]*$ms
                pairMedian=$t.Median*$ms;cpuMs=$t.Cpu100ns/10000;pauseMs=$t.Pause100ns/10000
                gen0=$t.GCCounts[0];gen1=$t.GCCounts[1];gen2=$t.GCCounts[2];heap=$t.Heap;loh=$t.LOH})
            $i++
        }
    }
    [pscustomobject]@{key=$key;pid=$r.ProcessId;warm=$r.warm.Count;stable=$r.stable;drift=$r.drift
        processMs=$r.processToEntry/10000;setupMs=$r.setup*$ms;firstPrepMs=$r.cold.Steady.Prepare*$ms
        firstEpisodeMs=$r.cold.Steady.Cost*$ms;seconds=Get-Sum $r.windows.Seconds;pairs=$pairs.Count
        cpuMsPerPair=(Get-Sum $r.windows.Cpu100ns)/10000/$pairs.Count
        cpuMsPerSimSecond=(Get-Sum $r.windows.Cpu100ns)/200000/$pairs.Count
        cpuUsPerDisplayTick=(Get-Sum $r.windows.Cpu100ns)/12000/$pairs.Count
        wallMsPerPair=(Get-Sum $r.windows.Seconds)*1000/$pairs.Count
        gen2=Get-Sum @($r.windows|ForEach-Object {$_.GCCounts[2]})
        pauseMs=(Get-Sum $r.windows.Pause100ns)/10000;peakHeap=Get-Q $r.windows.Heap 1
        peakLoh=Get-Q $r.windows.LOH 1}
}
if($workers) {
    Write-Data windows $windows
    Write-Data phases $phases
    Write-Data workers $workers
    Write-Data costs $counts
    if($detail.Count){Write-Data detail $detail}
}
if(@($workers | Where-Object key -match '-[123]$').Count -eq 15){
    $verdicts=foreach($type in 'Static','Dynamic'){
        foreach($phase in 'prop','pub','full'){
            $noise=0.0
            $data=foreach($round in 1..3){
                $v=@{}
                foreach($row in $phases){
                    if($row.type -eq $type -and $row.phase -eq $phase -and $row.round -eq "$round") {
                        $v[$row.label]=$row.ms
                    }
                }
                $noise=[math]::Max($noise,[math]::Abs($v.R/$v.F-1))
                $fine=[math]::Min($v.F,$v.R)
                [pscustomobject]@{Split=1-$v.N/$fine;Merged=1-$v.M/$fine;MergeOnly=1-$v.M/$v.N;Price=$v.M/$v.A-1}
            }
            $limit=[math]::Max(.1,2*$noise)
            foreach($test in 'Split','Merged','MergeOnly','Price'){
                $z=$data.$test
                [pscustomobject]@{type=$type;phase=$phase;test=$test;noise=[math]::Round(100*$noise,2)
                    threshold=[math]::Round(100*$limit,2);r1=[math]::Round(100*$z[0],2)
                    r2=[math]::Round(100*$z[1],2);r3=[math]::Round(100*$z[2],2)
                    numeric=$(if($test -eq 'Price'){'cost'}elseif(($z|Measure-Object -Minimum).Minimum -ge $limit){'met'}else{'missed'})}
            }
        }
    }
    Write-Data verdicts $verdicts
    $verdicts | Format-Table
}
$hosts=foreach($file in Get-ChildItem "$out/paced-*.json"){
    $r=Read-Data $file.BaseName
    [pscustomobject]@{hostName=$file.BaseName;frames=$r.frames.Count;p50=Get-Q $r.frames
        meanMs=(Get-Sum $r.frames)/$r.frames.Count
        p95=Get-Q $r.frames .95;p99=Get-Q $r.frames .99;peak=Get-Q $r.frames 1
        over25=@($r.frames|Where-Object {$_ -gt 25}).Count
        maxRebuildMs=(Get-Q $r.changes.rebuild 1)*1000/$r.Frequency
        maxTotalMs=(Get-Q @($r.changes|ForEach-Object {$_.geometry+$_.rebuild}) 1)*1000/$r.Frequency}
}
if($hosts){Write-Data hosts $hosts}
$continuity=foreach($model in 'A3','Early2','Blend2'){
    foreach($smooth in 'False','True'){
        $v=Read-Data "$model-$smooth"
        $s=$v.sample
        $g=$v.grid.run.summary
        [pscustomobject]@{model=$model;smooth=$smooth;stationary=$v.grid.cold;m3=$v.grid.volume;
            gridTrapped=[int]$g.sites[0].status.trapped;gridPending=[int]$g.sites[0].status.pending
            gridPassed=$g.sites[0].passage;gridBypass=$g.sites[0].bypass
            residence=$g.sites[0].residence.p50;linePassed=$g.sites[1].passage
            lineTrapped=[int]$g.sites[1].status.trapped;linePending=[int]$g.sites[1].status.pending
            fallback=$g.Fallbacks;gridSamples=$g.Samples;attempts=$g.Attempts;invalid=$g.AcceptedInvalid
            onset=$v.profile.onset;adjacent=$v.profile.angles.max;turns30=$s.path.over30;turns60=$s.path.turning.sharp
            perMetre=$s.turnsPerMetre;median=$s.path.turning.p50;p95=$s.path.turning.p95;peak=$s.path.turning.max
            entry=$s.entry.turning.max;exit=$s.exit.turning.max;movementFallback=$s.summary.Fallbacks
            offsetPassed=Get-Sum $v.offsets.summary.sites.passage
            ordinaryPassed=Get-Sum $s.summary.sites.passage}
    }
}
Write-Data continuity $continuity
# The common tracker carries a wall-specific Exterior flag. Reclassify posts at their own crossing plane.
$postMetrics=foreach($key in 'baseline','control','narrow','wide','channel','shift','short'){
    $r=Read-Data "posts-$key"
    $gap=if($key -eq 'wide'){3}elseif($key -eq 'narrow'){1}else{2}
    $middle=if($key -eq 'shift'){16}else{15}
    $countsByRoute=@{left=0;right=0;exterior=0;over=0;none=0;blocked=0}
    foreach($particle in $r.motion.Points){
        $x=$particle.PassageX
        $route=if(!$particle.Passage){'none'}
            elseif($x -lt 13-$gap -or $x -ge 19+$gap){'exterior'}
            elseif($key -eq 'short' -and $particle.PassageY -ge 4){'over'}
            elseif($x -ge 15-$gap -and $x -lt $middle){'left'}
            elseif($x -ge $middle+2 -and $x -lt 17+$gap){'right'}
            else{'blocked'}
        $countsByRoute[$route]++
    }
    $p=$r.planes
    $peak=Get-Q $p.rows.beam.Beams 1
    $s=$r.motion.summary.sites[0]
    [pscustomobject]@{case=$key;left=$r.screen.left;right=$r.screen.right;over=$r.screen.over;outside=$r.screen.bypass
        leftMax=$r.screen.lmax;rightMax=$r.screen.rmax;split=$p.Splits;merge=$p.Merges
        initial=$p.rows[0].beam.Beams;peak=$peak;final=$p.rows[-1].beam.Beams
        leftPoints=$countsByRoute.left;rightPoints=$countsByRoute.right;outsidePoints=$countsByRoute.exterior
        overPoints=$countsByRoute.over;none=$countsByRoute.none;blocked=$countsByRoute.blocked
        launched=$s.launched;residence50=$s.residence.p50;residence95=$s.residence.p95}
}
Write-Data posts $postMetrics
$profiles=foreach($key in 'posts-control','posts-baseline','posts-wide','posts-narrow','posts-short','posts-shift','posts-channel',
    'free0','free-16','free8','free16','duct0','duct-16','duct8','duct16'){
    $v=Read-Data $key
    $p=if($key.StartsWith('posts')){$v.planes}else{$v}
    $peak=Get-Q $p.rows.beam.Beams 1
    $denom=$peak-$p.rows[0].beam.Beams
    foreach($r in $p.rows) {
        [pscustomobject]@{fixture=$key;d=$r.k-8;area=$r.beam.Area;beams=$r.beam.Beams;mean=$r.meanArea;fraction=$r.unitFraction
            fragmentation=$r.fragmentation;recovered=$(if($denom){($peak-$r.beam.Beams)/$denom})
            flux=$r.sum;expected=$r.expected;peak=$r.peak;active=$r.active;still=$r.still;mad=$r.mad;std=$r.sigma;rms=$r.rms
            edges=$r.beam.Edges;visits=$r.beam.Visits;supply=$r.beam.Supply;damping=$r.beam.Damping}
    }
}
Write-Data profiles $profiles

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


$beamPlot=[ordered]@{}
$velocityPlot=[ordered]@{}
$widthPlot=[ordered]@{}
foreach($key in 'posts-control','posts-baseline'){
    $p=Read-Data $key
    $title=if($key -eq 'posts-control'){'A3'}else{'Blend 2 with recovery'}
    $beamPlot[$title]=@{X=0..32;Y=$p.planes.rows[8..40].beam.Beams}
    $velocityPlot[$title]=@{X=0..32;Y=$p.planes.rows[8..40].peak}
}
foreach($key in 'duct0','duct16'){
    $p=Read-Data $key
    $title=if($key -eq 'duct0'){'A3'}else{'Redistribution only'}
    $widthPlot[$title]=@{X=0..32;Y=$p.rows[8..40].rms}
}
New-WindPlot 'fragmentation' 'Three posts   |   Computational footprints' 'Distance from obstacle plane (m)' 'Beams' $beamPlot
New-WindPlot 'peak' 'Three posts   |   Peak downstream speed' 'Distance from obstacle plane (m)' 'Normal speed (m/s)' $velocityPlot
New-WindPlot 'width' 'Duct   |   Spread at constant accepted transport' 'Distance from obstacle plane (m)' 'RMS radius (m)' $widthPlot
$post=Read-Data 'posts-baseline'
$map=[ordered]@{}
foreach($d in 0,1,4,16){
    $map["$d m"]=@{X=0..31;Y=$post.planes.rows[8+$d].profile}
}
New-WindPlot 'sections' 'Three posts   |   Velocity profiles' 'Transverse lane' 'Normal speed (m/s)' $map
if($verdicts){
    $bars=[ordered]@{}
    foreach($label in 'A','F','N','M'){
        $v=@($phases|Where-Object {$_.label -eq $label -and $_.phase -eq 'full' -and $_.type -eq 'Dynamic' -and $_.round -match '^[123]$'})
        $bars[$label]=@{X=1..3;Y=$v.ms}
    }
    New-WindPlot 'dynamic' 'Integrated sparse edit workload' 'Independent round' 'Median ms per episode' $bars -Columns
}
