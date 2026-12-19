param([string]$Root='artifacts/ef2g/replay',[switch]$SummaryOnly)
$ErrorActionPreference='Stop'
$Root=(Resolve-Path $Root).Path
function Export-Medians($Source,$Dest,$Keys){
    $groups=Import-Csv $Source | Group-Object -Property $Keys
    $groups|ForEach-Object {
        $group=$_.Group
        $row=[ordered]@{}
        foreach($name in $group[0].PSObject.Properties.Name){
            if($Keys -contains $name){$row[$name]=$group[0].$name}
            elseif($name -ne 'repeat'){
                $values=@($group|ForEach-Object {[double]$_.$name}|Sort-Object)
                $row[$name]=$values[[int][math]::Floor($values.Length/2)]
            }
        }
        [pscustomobject]$row
    }| ConvertTo-Csv -NoTypeInformation|ForEach-Object {$_.Replace('"','')}|Set-Content "$Dest.csv" -Encoding ascii
}
foreach($name in 'runtime','world','pipes'){
    $keys=switch($name){
        'runtime' {'model'}
        'world' {'extent','count','active','demand','rich'}
        'pipes' {'model','channels','signal'}
    }
    foreach($worker in 'default0','default1','default2','pinned'){
        Export-Medians "$Root/$worker/$name.csv" "$Root/$worker/$name-median" @($keys)
    }
    $files=0..2|ForEach-Object {"$Root/default$_/$name-median.csv"}
    Export-Medians $files "$Root/$name-median" @($keys)
}
if($SummaryOnly){return}
$page=[IO.File]::ReadAllText("$PSScriptRoot/View.html")
foreach($name in 'room','quality','regions','slices','duct','pulse','chain','bridge','runtime-median','world-median','journey','held'){
    $rows=Get-Content "$Root/$name.csv"
    if($name -in 'room','slices'){$rows=$rows|Where-Object {$_ -match '^(scene|original),'}}
    if($name -eq 'pulse'){$rows=$rows|Where-Object {$_ -match '^(event|pulse|reverse|pause|variable),'}}
    $page=$page.Replace("__${name}__",($rows -join [char]10))
}
[IO.File]::WriteAllText("$Root/visual.html",$page)
