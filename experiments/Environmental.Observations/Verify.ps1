param([string]$Evidence='artifacts/ef2f/replay',[switch]$Summarize)
$ErrorActionPreference='Stop'
[Threading.Thread]::CurrentThread.CurrentCulture=[Globalization.CultureInfo]::InvariantCulture
$root=(Resolve-Path $Evidence).Path
function Assert-Check($ok,$name){if(!$ok){throw "EF.2F mismatch in $name"}}
$sets=@{
    'static'=@(475,'family pattern n route scale edge','total','built used unique cells hits misses check')
    'complete'=@(32,'family n route','total','iterations mass publications check')
    'palette'=@(25,'distinct rare kind','random','bytes expandedB check')
    'life'=@(60,'trace mode retain','total','built shared heldPages heldViews check')
    'dynamic'=@(21,'trace policy budget','total','reads built retired changes unused hits peakPages check')
    'frames'=@(1638,'trace policy budget frame','total','pattern reads revision strategy pages built hits retired dirty local remote demand')
}
foreach($name in $sets.Keys){
    $count,$key,$primary,$stable=$sets[$name]
    $index=@{}
    foreach($tag in 'default0','default1','default2','pinned'){
        $rows=Import-Csv "$root/$tag/$name.csv"
        Assert-Check ($rows.Count -eq $count) "$tag $name"
        $matched=@{}
        foreach($r in $rows){
            $id=''
            foreach($field in $key.Split(' ')){$id+='/'+$r.$field}
            if(!$index.ContainsKey($id)){$index[$id]=@()}
            $index[$id]+=$r
            $group=switch($name){
                'static'{
                    $snap=$r.route -in 'Lazy','Dense','Pages','Centre'
                    Assert-Check ([int]$r.used -le [int]$r.built -and ($r.n -ne '0' -or $r.alloc -eq '0')) $id
                    "$($r.family)/$($r.pattern)/$($r.n)/$($r.scale)/$snap"
                }
                'dynamic'{
                    Assert-Check ($r.endPages -eq '0' -and $r.built -eq $r.retired -and [int]$r.peakPages -le [int]$r.budget) $id
                    $r.trace
                }
                'life'{
                    Assert-Check ([int]$r.heldViews -eq (1+[int]$r.retain)) $id
                    $r.trace
                }
                'complete'{
                    Assert-Check ([math]::Abs([double]$r.mass-$(if($r.family -eq 'Tuned'){8.845000016269678}else{8.661836693785965})) -lt 1e-8) $id
                    "$($r.family)/$($r.n)"
                }
                'palette'{"$($r.distinct)/$($r.rare)"}
            }
            if($group){
                if($matched.ContainsKey($group)){Assert-Check ($matched[$group] -ceq $r.check) "$tag $name $group"}
                $matched[$group]=$r.check
            }
        }
    }
    Assert-Check ($index.Count -eq $count) "$name keys"
    $summary=foreach($id in ($index.Keys|Sort-Object)){
        $g=$index[$id]
        Assert-Check ($g.Count -eq 4) $id
        foreach($field in $stable.Split(' ')){
            foreach($j in 1..3){Assert-Check ($g[0].$field -ceq $g[$j].$field) "$name $id $field"}
        }
        if($Summarize){
            $out=[ordered]@{}
            foreach($field in $g[0].PSObject.Properties.Name){
                if($field -in ($key+' '+$stable).Split(' ')){$out[$field]=$g[0].$field}
                else{
                    [double[]]$v=@($g[0].$field,$g[1].$field,$g[2].$field)
                    [Array]::Sort($v)
                    $out[$field]=$v[1]
                }
            }
            foreach($j in 0..3){$out["worker$j"]=$g[$j].$primary}
            [pscustomobject]$out
        }
    }
    if($Summarize){
        $summary|ConvertTo-Csv -NoTypeInformation|ForEach-Object {$_.Replace('"','')}|Set-Content "$root/$name.csv" -Encoding ASCII
    }
}
$world=Import-Csv "$root/world.csv"
$concrete=Import-Csv "$root/concrete.csv"
Assert-Check ($concrete.Count -eq 25) 'native bypass'
foreach($group in ($concrete|Group-Object family)){
    Assert-Check (($group.Group.check|Select-Object -Unique).Count -eq 1) 'concrete observation'
}
Assert-Check ($world.Count -eq 36 -and ($world.check|Select-Object -Unique).Count -eq 1) 'world'
foreach($r in $world){Assert-Check ($r.heldPages -eq '64' -and $r.reads -eq '8192') 'extent'}
$readers=Import-Csv "$root/readers.csv"
Assert-Check ($readers.Count -eq 2) 'concurrency'
foreach($r in $readers){Assert-Check ($r.observations -eq 196608 -and $r.changedPageReleased -eq 'True') 'retirement'}
$accuracy=Import-Csv "$root/accuracy.csv"
$support=Import-Csv "$root/support.csv"
Assert-Check ($support.Count -eq 24 -and [double]$support[0].error -gt 1) 'preserve missed calm override'
foreach($r in $support){if($r.resolution -eq '0.25'){Assert-Check ($r.error -eq '0') 'fine support'}}
Assert-Check ($accuracy.Count -eq 15) 'accuracy'
foreach($r in $accuracy){
    Assert-Check ([double]$r.meanT -ge 0 -and [double]$r.maxV -ge 0) 'finite'
    if($r.source -eq 'Wind' -and $r.resolution -eq '0.25'){Assert-Check ($r.maxV -eq '0') 'aligned flow'}
}
'EF.2F passed across four workers, 475 access cases, 32 complete workloads, 60 lifetime cases, 25 palette comparisons, 21 replays, integrity and world checks.'
