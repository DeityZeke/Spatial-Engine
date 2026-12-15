param([string]$Directory='docs/evidence/sandbox.4b-d')
$ErrorActionPreference='Stop'
$out=(Resolve-Path $Directory).Path
function Read-Result($key){ Get-Content "$out/$key.json" -Raw -Encoding utf8 | ConvertFrom-Json }
function Save-Table($name,$rows){$rows|Export-Csv "$out/$name.csv" -NoTypeInformation -Encoding utf8}
function Get-Sum($values){ ($values|Measure-Object -Sum).Sum }
function Get-Q($values,[double]$q=.5){
    [double[]]$a=$values
    if(!$a.Length){return $null}
    [array]::Sort($a)
    $n=$a.Length
    if($q -eq .5 -and $n%2 -eq 0){return ($a[$n/2-1]+$a[$n/2])/2}
    $a[[math]::Ceiling($q*$n)-1]
}
$matrix=Read-Result matrix
$ms=1000/$matrix.Frequency
$rates=[Collections.Generic.List[object]]::new()
$names='Rays','GeometryCalls','CyanRays','AmberRays','Regions','FineReads','Visits','BeamPlanes','Splits','Merges','Neighbors','Approach','Eligible','Adjusted','Starts','Resets','Expired','Cut','Live','Recovery','Supplied','Damped','Edges','Exchanges','Scanned','Candidates','GeometryRejected','Inactive','Equal','Tiny','Modified','RecoveryOnly','MixingPlanes','Writes','CueWrites','Builds','Reuse','DirectBindings','FieldSamples','DirectSamples','FlowSamples','SolidSamples','Fallback','Selection','Collision','Hud','Edits','Updates','Publishes','Changed','Frames','Batches'
$summary=foreach($r in $matrix.rows){
    $w=$r.windows
    $key="$($r.condition)-$($r.model)-$($r.population)-$($r.shared)"
    $v=[ordered]@{key=$key}
    foreach($k in $names){$v[$k]=Get-Sum $w.$k}
    if($v.Edges -ne $v.Equal+$v.Tiny+$v.Exchanges -or $v.Candidates -ne $v.GeometryRejected+$v.Inactive+$v.Edges){throw "Edges $key"}
    if($r.model -eq 'local' -and (!$v.Adjusted -or !$v.Recovery)){throw "Missing local participation $key"}
    $v.prepMs=(Get-Sum $w.BuildTimes)*$ms
    $v.readyMs=(Get-Sum $w.Prepare.Ticks)*$ms
    $v.handoffMs=(Get-Sum $w.HandOff)*$ms
    $v.initMs=(Get-Sum $w.InitTicks)*$ms
    $v.continueMs=(Get-Sum $w.WriteTicks)*$ms
    $v.sampleMs=(Get-Sum $w.Sample.Ticks)*$ms
    $v.motionMs=(Get-Sum $w.Integrate.Ticks)*$ms
    $v.elapsedMs=$r.elapsed*$ms
    $v.cpuMs=$r.cpu/10000
    $v.alloc=$r.allocated
    $v.pauseMs=$r.pause/10000
    foreach($i in 0..2){$v["gen$i"]=$r.gc[$i]}
    foreach($unit in 'second','update','batch','frame','build'){
        $div=@{second=45;update=900;batch=1350;frame=2700;build=$v.Builds}[$unit]
        if(!$div){continue}
        $rate=[ordered]@{key=$key;unit=$unit;n=$div}
        foreach($k in $v.Keys){if($k -ne 'key'){$rate[$k]=$v[$k]/$div}}
        $rates.Add([pscustomobject]$rate)
    }
    foreach($i in 0..5){$v["bin$i"]=Get-Sum @($w |Where-Object {$_.Magnitudes.Length}|ForEach-Object {$_.Magnitudes[$i]})}
    $v.scratch=($w.Scratch|Measure-Object -Maximum).Maximum
    $v.utilization=if($v.Edges){$v.Exchanges/$v.Edges}
    $v.checksum=$r.checksum
    [pscustomobject]$v
}
if($summary.Count -ne 25){throw 'Incomplete matrix'}
$base=$summary|Where-Object key -eq 'B-local-512-True'
foreach($n in 2048,8192){
    $row=$summary|Where-Object key -eq "B-local-$n-True"
    foreach($k in $names){
        $mult=if($k -in 'FieldSamples','SolidSamples','Fallback'){$n/512}else{1}
        if($row.$k -ne $base.$k*$mult){throw "$n $k"}
    }
}
Save-Table matrix $summary
Save-Table rates $rates
$exchange=foreach($e in (Read-Result 'exchange')){
    [pscustomobject]@{fixture=$e.id;cells=$e.Scanned;activePlanes=$e.MixingPlanes
        idlePlanes=$(if($e.id -match '^sparse'){64-$e.MixingPlanes}elseif($e.id -match '^(duct|wall|posts)'){48-$e.MixingPlanes}else{40-$e.MixingPlanes})
        candidates=$e.Candidates;geometryRejected=$e.GeometryRejected;inactive=$e.Inactive
        eligible=$e.Edges;equal=$e.Equal;tiny=$e.Tiny;meaningful=$e.Exchanges
        utilization=$(if($e.Edges){$e.Exchanges/$e.Edges})
        distinctModified=$e.Modified;unchanged=$e.Scanned-$e.Modified;recoveryOnly=$e.RecoveryOnly
        bin0=$e.Magnitudes[0];bin1=$e.Magnitudes[1];bin2=$e.Magnitudes[2]
        bin3=$e.Magnitudes[3];bin4=$e.Magnitudes[4];bin5=$e.Magnitudes[5]
        writes=$e.Writes;cueOverwrites=$e.CueWrites}
}
Save-Table exchange $exchange

$phases=[Collections.Generic.List[object]]::new()
$trials=foreach($round in 1..3){
    $r=Read-Result "round$round"
    foreach($row in $r.rows){
        $t=$row.windows.Trials
        $m=$row.model
        $ref=if($m -eq 'repeat'){'a3'}else{$m}
        $checksum=($summary|Where-Object key -eq "B-$ref-512-True").checksum
        if(@($t|Where-Object {$_.Checksum -ne $checksum -or $_.Builds.Count -ne 61}).Count){throw "Replay mismatch $round $m"}
        foreach($j in 0..3){
            $a=@($row.windows|ForEach-Object {$_.Median[$j]*$ms})
            $phases.Add([pscustomobject]@{round=$round;model=$m;phase=@('prep','ready','sample','full')[$j]
              stable=$row.stable;early=Get-Q $a[0..2];middle=Get-Q $a[3..6];late=Get-Q $a[7..9]
              drift=$row.drift[$j]*100;ms=Get-Q $a})
        }
        $v=[ordered]@{round=$round;model=$m;coldMs=$row.cold.Total*$ms;coldPrepMs=$row.cold.Builds[0]*$ms
            warm=Get-Sum $row.warm.Seconds;stable=$row.stable;seconds=Get-Sum $row.windows.Seconds;episodes=$t.Count
            cpuMs=(Get-Q $t.Cpu100ns)/10000;alloc=Get-Q $t.Alloc;pauseMs=(Get-Sum $t.Pause100ns)/10000;lohMax=Get-Q $t.LOH 1
            handoffUs=(Get-Q $t.Handoff)*$ms*1000}
        foreach($i in 0..2){$v["gen$i"]=Get-Sum @($t|ForEach-Object {$_.GCCounts[$i]})}
        foreach($k in 'Builds','Available'){
            foreach($p in 50,95,99,100){$v["$k$p"]=(Get-Q $t.$k ($p/100))*$ms}
        }
        [pscustomobject]$v
    }
}
Save-Table phases $phases
Save-Table trials $trials
$verdicts=foreach($phase in 'prep','ready','sample','full'){
    $by=$phases|Where-Object phase -eq $phase
    $data=foreach($round in 1..3){
        $values=@{}
        foreach($case in $by|Where-Object round -eq $round){$values[$case.model]=$case.ms}
        $values.noise=[math]::Abs($values.repeat/$values.a3-1)
        $values.best=[math]::Min($values.repeat,$values.a3)
        [pscustomobject]$values
    }
    $noise=Get-Q $data.noise 1
    $threshold=[math]::Max(.10,2*$noise)
    foreach($model in 'blend','plane','local'){
        $differences=@($data|ForEach-Object {100*(1-$_.$model/$_.best)})
        $drift=@($by|Where-Object {$_.model -in 'a3','repeat',$model -and (!$_.stable -or [math]::Abs($_.drift) -gt 10)})
        [pscustomobject]@{phase=$phase;model=$model;noise=100*$noise;gate=100*$threshold
            r1=$differences[0];r2=$differences[1];r3=$differences[2];unstable=$drift.Count
            passed=(!$drift.Count -and ($differences|Measure-Object -Minimum).Minimum -ge 100*$threshold)}
    }
}
Save-Table verdicts $verdicts
if(Test-Path "$out/replay.json"){
    $render=foreach($name in 'capped','free','replay','batched'){
        $r=Read-Result $name
        foreach($g in $r.isolationFrames|Group-Object stage){
            $a=$g.Group
            $v=[ordered]@{name=$name;stage=$g.Name;frames=$a.Count;realSeconds=(Get-Sum $a.interval)/$r.Frequency
                simulated=$(if([int]$g.Name -ge 3){$a.Count/60}else{0});physics=Get-Sum $a.physics
                pauseMs=(Get-Sum $a.pause100ns)/10000;threadMs=(Get-Sum $a.threadCpu100ns)/10000
                builds=Get-Sum $a.builds;editFrameMs=(Get-Sum $a.rebuildTicks)*$ms}
            foreach($p in 50,95,99,100){$v["frame$p"]=(Get-Q $a.interval ($p/100))*$ms}
            foreach($k in 'script','gridCost','particleCost','hudCost'){$v[$k]=(Get-Q $a.$k)*$ms}
            foreach($k in 'process','physicsTime','setup','renderCpu','renderGpu','draws'){$v[$k]=Get-Q $a.$k}
            $v.fps=$a.Count/$v.realSeconds
            $v.physicsHz=$v.physics/$v.realSeconds
            [pscustomobject]$v
        }
    }
    Save-Table render $render
}
if(Test-Path "$out/stalls.txt"){
    $stall=foreach($model in 'a3','blend','local'){
        foreach($mode in 'raw','smooth'){
            $key="$model-$mode"
            $motion=Read-Result "motion-$key"
            $rec=Read-Result "stalls-$key"
            $a=@($rec.records|Where-Object Cohort -eq 'grid')
            $cold=@($a.start|Where-Object stationary)
            [pscustomobject]@{key=$key;stationary=$cold.Count;m3=.008*$cold.Count
                fallback=@($cold|Where-Object cause -eq 'fallback').Count
                center=@($cold|Where-Object cause -eq 'symmetric center').Count
                interp=@($cold|Where-Object cause -eq 'interpolated cancellation').Count
                rawOpposed=@($cold|Where-Object opposed).Count
                trapped=@($a|Where-Object Status -eq 'trapped').Count
                movingButTrapped=@($a|Where-Object {!$_.start.stationary -and $_.Status -eq 'trapped'}).Count
                offsetPass=@($rec.records|Where-Object {$_.Cohort -eq 'offset' -and $_.Passage}).Count
                sharp=$motion.motion.path.turning.sharp;over30=$motion.motion.path.over30
                adjacent=$motion.profile.angles.max;attempts=$rec.Attempts;invalid=$rec.AcceptedInvalid}
        }
    }
    Save-Table stalls $stall
}

# SVG plots have no browser dependencies.
function Start-Plot($w,$h,$title){
    $script:svg=[Text.StringBuilder]::new()
    [void]$script:svg.AppendLine("<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 $w $h' width='$w' height='$h' font-family='Segoe UI, sans-serif' fill='#172e42'><rect width='100%' height='100%' fill='#f7fafc'/><text x='32' y='40' font-weight='bold' font-size='24'>$title</text>")
}
function Add-Label($x,$y,$text,$color='#172e42'){
    [void]$script:svg.AppendLine("<text x='$x' y='$y' font-size='16' fill='$color'>$text</text>")
}
function Add-Cell($x,$y,$size,$color){
    [void]$script:svg.AppendLine("<rect x='$x' y='$y' width='$size' height='$size' rx='1' fill='$color'/>")
}
function Save-Plot($name){
    [IO.File]::WriteAllText("$out/$name.svg",$script:svg.AppendLine('</svg>').ToString())
}
$map=(Read-Result 'local-check').rows[0].observations[0].map
Start-Plot 1100 555 'Outdoor activity above terrain  /  +X wind at y = 3 m'
Add-Label 32 70 'Only cells with a verified open column to the top are plotted. The horizontal axis is world X and the vertical axis is Z.'
foreach($side in 0,1){
    $left=60+540*$side
    $kind=@('cue','recovery')[$side]
    Add-Label $left 109 @('Upstream cue','Background supply (teal) and damping (blue)')[$side]
    [void]$svg.AppendLine("<rect x='$left' y='130' width='450' height='350' fill='#e0e8f0'/>")
    foreach($e in $map|Where-Object Kind -eq $kind){
        $color=if(!$side){'#b9551e'}elseif($e.After -gt $e.Before){'#0b8379'}else{'#345594'}
        Add-Cell ($left+10*($e.Cell.X+22)) (130+10*($e.Cell.Z+17)) 9 $color
    }
    foreach($x in -20,-10,0,10,20){Add-Label ($left+10*($x+22)-4) 505 $x}
    foreach($z in -15,0,15){Add-Label ($left-35) (140+10*($z+17)) $z}
}
Add-Label 60 535 'Wind travels from left to right. Gray includes unmarked air, covered space and solid cells.'
Save-Plot terrain
if($stall){
    Start-Plot 970 402 'Opposing routes  /  local model with interpolation'
    Add-Label 32 70 'Rows show four axial sites. Each tile shows a 5 by 5 transverse grid. Travel is left to right across slices.'
    $a=(Read-Result 'stalls-local-smooth').records
    foreach($z in 0..4){
        Add-Label (125+115*$z) 102 ("z = "+(7.1+.2*$z))
        foreach($axis in 0..3){
            if(!$z){Add-Label 42 (140+64*$axis) @('+X','-X','+Y','-Y')[$axis]}
            foreach($x in 0..4){foreach($y in 0..4){
                $point=$a[125*$axis+25*$x+5*$y+$z]
                $color=switch($point.start.cause){
                    'fallback' {'#b9551e'}
                    'symmetric center' {'#142d46'}
                    'interpolated cancellation' {'#7055b1'}
                    default {'#56b4ad'}
                }
                Add-Cell (125+115*$z+10*$x) (112+64*$axis+10*(4-$y)) 9 $color
            }}
        }
    }
    $i=0
    foreach($label in 'Moving','Solid fallback','Symmetric center','Interpolated cancellation'){
        Add-Cell 714 (132+$i*39) 16 @('#56b4ad','#b9551e','#142d46','#7055b1')[$i]
        Add-Label 740 (146+$i*39) $label
        $i++
    }
    Add-Label 32 386 'Stationary threshold 0.05 m/s. Each square represents 0.008 cubic metres at release.'
    Save-Plot attribution
}
if($render){
    Start-Plot 980 445 'Workshop replay  /  frame cost as trails accumulate'
    Add-Label 32 72 'Median milliseconds per logical second of playback (60 intervals per point)'
    foreach($y in 0,10,20,30,40,50,60){
        $v=377-4.6*$y
        [void]$svg.AppendLine("<path d='M70 $v H930' stroke='#ccd7df'/>")
        Add-Label 34 ($v+4) $y
    }
    foreach($x in 0,8,16,24,32){Add-Label (68+26.5*$x) 402 "$x s"}
    $lines=@('interval','renderCpu','particleCost','interval')
    foreach($i in 0..3){
        $file=if($i -eq 3){'batched'}else{'replay'}
        $points=(Read-Result $file).isolationFrames
        $k=$lines[$i]
        $path=foreach($s in 0..31){
            $part=$points[($s*60)..($s*60+59)]
            $value=Get-Q $part.$k
            if($k -ne 'renderCpu'){$value*=$ms}
            "$(83+26.5*$s),$(377-4.6*$value)"
        }
        $color=@('#172e42','#0b8379','#7055b1','#b9551e')[$i]
        [void]$svg.AppendLine("<polyline fill='none' stroke='$color' stroke-width='3' points='$($path -join ' ')'/>")
        Add-Label (72+220*$i) 430 @('Frame','Viewport CPU','Trail commands','Batched frame')[$i] $color
    }
    Save-Plot frames
}
