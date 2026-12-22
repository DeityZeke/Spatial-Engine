param([string]$Root='artifacts/b3',[string]$Output='docs/evidence/architecture.1d.3b.3')
$ErrorActionPreference='Stop'
Set-Location "$PSScriptRoot/../.."
$dest=(New-Item -ItemType Directory $Output -Force).FullName
$rows=@{}
$counts=@{}
foreach($lane in 'pre','post'){
    $base="$Root/$lane/inventory"
    $counts[$lane]=Import-Csv "$base/counts.csv"
    $edges=Get-Content "$base/edges.json" -Raw|ConvertFrom-Json
    $projects=Get-Content "$base/projects.json" -Raw|ConvertFrom-Json
    foreach($p in $projects){
        $id=$p.id
        $entry=[ordered]@{id=$id;name=$p.assembly;refs=$p.refs;dll=$p.assemblyRefs;friends=$p.friends;packages=$p.packages;inputs=$p.sources.Count;linked=@($edges|Where-Object {$_.from -eq $id -and $_.type -eq 'linked source'}).Count}
        if($rows.ContainsKey($id)){
            if(($rows[$id]|ConvertTo-Json -Compress) -ne ($entry|ConvertTo-Json -Compress)){throw "review changed project $id"}
        }else{$rows[$id]=$entry}
    }
    $counts["$lane-ids"]=$projects.id
}
$data=@{rows=@($rows.Values|Sort-Object { $_.id });counts=$counts}|ConvertTo-Json -Compress -Depth 6
if($data -match '(?i)</script|[a-z]:\\'){throw 'unsafe embedded data'}
$template=[IO.File]::ReadAllText("$PSScriptRoot/Explorer.html")
[IO.File]::WriteAllText("$dest/index.html",$template.Replace('/*INVENTORY*/',$data))
