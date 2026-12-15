param([string]$Directory='docs/evidence/sandbox.4b/original')
$ErrorActionPreference='Stop'
$out=(Resolve-Path $Directory).Path
function Read-Study($name){ Get-Content "$out/$name.json" -Raw -Encoding UTF8 | ConvertFrom-Json }
$primary=Read-Study forward
$other=Read-Study reverse
$trace=Read-Study trace
$metrics='CyanRays','AmberRays','Rays','GeometryCalls','Regions','FineReads','Visits','BeamPlanes','Splits','Merges','Neighbors','Edges','Approach','Builds','Reuse','Writes','DirectBindings','DirectSamples','FlowSamples','FieldSamples','SolidSamples','Selection','Collision','Hud','Updates','Publishes','Changed','Batches','Frames','Edits','Supplied','Damped'
function Get-Key($r){ "$($r.condition)-$($r.model)-$($r.population)-$($r.shared)" }
function Get-Sum($values){ ($values | Measure-Object -Sum).Sum }
function Assert-Study($ok,$message){ if(!$ok){ throw $message } }
$seen=@{}
$perUnit=[Collections.Generic.List[object]]::new()
$rows=foreach($hostData in $primary,$other,$trace){
    foreach($r in $hostData.rows){
        $w=$r.windows
        $key=Get-Key $r
        $fields=[ordered]@{worker=$hostData.mode;case=$key}
        Assert-Study ($w.Count -eq 45) "$key windows"
        foreach($name in $metrics){$fields[$name]=Get-Sum $w.$name}
        $fields.peakBeams=($w.PeakBeams|Measure-Object -Maximum).Maximum
        $fields.lastOutlet=$w[-1].OutletBeams
        $fields.checksum=$r.checksum
        if($hostData.mode -eq 'forward'){
            Assert-Study (!$seen.ContainsKey($key)) "Duplicate $key"
            $seen[$key]=$fields
        }else{
            foreach($name in $metrics+@('peakBeams','lastOutlet','checksum')){
                Assert-Study ($seen[$key][$name] -eq $fields[$name]) "Inconsistent $key $name"
            }
        }
        if($hostData.mode -eq 'trace'){
            Assert-Study ((Get-Sum $w.ShadowRays) -eq $fields.Rays) "$key ray evidence"
            continue
        }
        foreach($phase in 'Prepare','Sample','Integrate','SelectionCost'){
            $fields[$phase+'Ms']=(Get-Sum $w.$phase.Ticks)*1000/$hostData.Frequency
            $fields[$phase+'ThreadMs']=(Get-Sum $w.$phase.Cpu100Ns)/10000
            $fields[$phase+'Cycles']=Get-Sum $w.$phase.Cycles
        }
        $fields.elapsedMs=$r.elapsed*1000/$hostData.Frequency
        $fields.processCpuMs=$r.cpu/10000
        $fields.threadBytes=$r.allocated
        $fields.pauseMs=$r.pause/10000
        foreach($i in 0..2){$fields["gen$i"]=$r.gc[$i]}
        foreach($denom in 'Second','Update','Batch','Frame'){
            $n=@{Second=45;Update=$fields.Updates;Batch=$fields.Batches;Frame=$fields.Frames}[$denom]
            $rate=[ordered]@{worker=$hostData.mode;case=$key;per=$denom;denominator=$n}
            foreach($name in $fields.Keys){
                if($name -notin 'case','worker','peakBeams','lastOutlet','checksum'){$rate[$name]=$fields[$name]/$n}
            }
            $perUnit.Add([pscustomobject]$rate)
        }
        [pscustomobject]$fields
    }
}
Assert-Study ($rows.Count -eq 28 -and $trace.rows.Count -eq 2 -and $seen.Count -eq 15) 'Incomplete campaign'
foreach($size in 2048,8192){
    $base=$seen['B-4B-512-True']
    $scaled=$seen["B-4B-$size-True"]
    foreach($name in $metrics+@('peakBeams','lastOutlet')){
        $multiple=if($name -in 'FieldSamples','SolidSamples'){$size/512}else{1}
        Assert-Study ($scaled[$name] -eq $base[$name]*$multiple) "Unexpected scaling $size $name"
    }
    Assert-Study ([math]::Abs($scaled.checksum/($size/512)-$base.checksum) -lt 1e-6) "Unexpected checksum $size"
}
$shadow=foreach($r in $trace.rows){
    $counts=[ordered]@{case=Get-Key $r}
    foreach($name in 'ShadowRays','RootProbes','NodeVisits','ChildTests','TerminalLoads','LocalSteps'){
        $counts[$name]=Get-Sum $r.windows.$name
        $counts[$name+'PerSecond']=$counts[$name]/45
        $counts[$name+'PerUpdate']=$counts[$name]/900
        $counts[$name+'PerBatch']=$counts[$name]/1350
        $counts[$name+'PerFrame']=$counts[$name]/2700
    }
    [pscustomobject]$counts
}
$rows|Export-Csv "$out/totals.csv" -NoTypeInformation -Encoding UTF8
$perUnit|Export-Csv "$out/rates.csv" -NoTypeInformation -Encoding UTF8
$shadow|Export-Csv "$out/hierarchy.csv" -NoTypeInformation -Encoding UTF8
$template=Get-Content "$PSScriptRoot/Sandbox4BOriginal.html" -Encoding UTF8 -Raw
$data=(@($primary,$other)|ConvertTo-Json -Depth 10 -Compress).Replace('<','\u003c')
[IO.File]::WriteAllText("$out/dashboard.html",$template.Replace('__DATA__',$data))
$rows|Format-Table worker,case,Rays,GeometryCalls,Builds,elapsedMs,processCpuMs
