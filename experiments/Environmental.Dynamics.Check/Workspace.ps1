param([string]$Base='artifacts/ed13b/baseline',[string]$Revision='HEAD')
$ErrorActionPreference='Stop'
Set-Location "$PSScriptRoot/../.."
foreach($rev in 'f9c155b',$Revision){
    $files=foreach($line in git ls-tree -r -l $rev -- experiments examples archive docs/evidence){
        if($line -notmatch '^\d+ blob \w+\s+(\d+)\t(.+)$'){continue}
        $path=$Matches[2];$bytes=[long]$Matches[1]
        $group=switch -Regex ($path){
            '^experiments/Environmental\.(Island|IslandFidelity|Mixing|Transport|VerticalMomentum)/'{'retired';break}
            '^experiments/Environmental\.Dynamics(\.Next)?/'{'implementation';break}
            '^experiments/Environmental\.Dynamics\.(Check|Tests)/'{'verification';break}
            '^examples/Environmental\.Dynamics\.Sample/'{'example';break}
            '^archive/Environmental(\.3A)?/'{'archive';break}
            '^docs/evidence/ed\.(0|1a|1b\.[123]a?)/'{'historical evidence';break}
            '^docs/evidence/ed\.1b\.3b/'{'new evidence';break}
        }
        if(!$group){continue}
        $source=if($rev -eq 'f9c155b'){"$Base/$path"}else{$path}
        $lines=if($path.EndsWith('.cs')){[IO.File]::ReadAllLines((Resolve-Path $source)).Length}else{0}
        [pscustomobject]@{group=$group;parent=(Split-Path $path -Parent);bytes=$bytes;lines=$lines}
    }
    foreach($g in $files|Group-Object group){
        [pscustomobject]@{revision=(git rev-parse --short $rev);category=$g.Name;files=$g.Count
            containingDirectories=($g.Group.parent|Sort-Object -Unique|Measure-Object).Count
            csLines=($g.Group|Measure-Object lines -Sum).Sum;bytes=($g.Group|Measure-Object bytes -Sum).Sum}
    }
}
