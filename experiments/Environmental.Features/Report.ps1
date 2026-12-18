param([string]$Evidence='artifacts/ef2e/replay')
$ErrorActionPreference='Stop'
[Threading.Thread]::CurrentThread.CurrentCulture=[Globalization.CultureInfo]::InvariantCulture
$root=(Resolve-Path $Evidence).Path
& "$PSScriptRoot/Verify.ps1" $root
foreach($set in 'cost','demand'){
    $index=@{}
    foreach($tag in 'default0','default1','default2','pinned'){
        foreach($r in ((Import-Csv "$root/$tag/$set.csv")+@(Import-Csv "$root/$tag/local$set.csv"))){
            $key=$r.mode+'_'+$r.demand
            if(!$index.ContainsKey($key)){$index[$key]=@()}
            $index[$key]+=$r
        }
    }
    $metric=if($set -eq 'cost'){'us'}else{'totalUs'}
    $summary=foreach($key in ($index.Keys|Sort-Object)){
        $group=$index[$key]
        $item=[ordered]@{mode=$group[0].mode}
        foreach($field in $group[0].PSObject.Properties.Name){
            if($field -eq 'mode'){continue}
            $item[$field]=($group[0..2]|ForEach-Object {[double]$_.$field}|Sort-Object)[1]
        }
        foreach($i in 0..3){$item["worker$i"]=$group[$i].$metric}
        [pscustomobject]$item
    }
    $summary|ConvertTo-Csv -NoTypeInformation|ForEach-Object {$_.Replace('"','')}|Set-Content -Encoding ASCII "$root/$set-summary.csv"
}
$html=Get-Content -Raw -Encoding UTF8 "$PSScriptRoot/View.html"
foreach($file in 'demand-summary','cost-summary','quality','cadence','local/quality','local/trace','local/slices','slices','trace'){
    $lines=Get-Content "$root/$file.csv"
    if($file -in 'slices','trace'){$lines=@($lines[0])+@($lines|Where-Object {$_ -like 'liner,*'})}
    $html=$html.Replace("__${file}__",($lines -join "`n"))
}
[IO.File]::WriteAllText("$root/visual.html",$html,[Text.UTF8Encoding]::new($false))
