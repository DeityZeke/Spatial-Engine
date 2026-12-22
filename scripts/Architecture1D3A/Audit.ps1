param([string]$Root='artifacts/ar1d3a',[string]$Output='docs/evidence/architecture.1d.3a')
$ErrorActionPreference='Stop'
Set-Location "$PSScriptRoot/../.."
$projects=Get-Content "$Output/projects.json" -Raw|ConvertFrom-Json
$edges=Get-Content "$Output/edges.json" -Raw|ConvertFrom-Json
$rows=Import-Csv "$Output/files.tsv" -Delimiter "`t"
$paths=@{}
foreach($item in $rows){$paths.Add($item.path,$item.object)}
$tracked=git -c core.quotepath=false ls-tree -r --name-only ddd5f93
if(Compare-Object $tracked $rows.path -SyncWindow 0 -CaseSensitive){throw 'files'}
if(Compare-Object @($tracked -like '*.csproj') $projects.id){throw 'projects'}
$links=0
foreach($p in $projects){
    foreach($r in $p.refs){if($projects.id -cnotcontains $r){throw "unresolved $r"}}
    foreach($r in $p.sources){
        if($r.StartsWith('@recovery/')){
            if(!(Test-Path "$Root/history/baseline/experiments/$($r.Substring(10))")){throw $r}
        }elseif($r -match '/obj/'){
            "Generated $r exists=$(Test-Path "$Root/base/$r")"
        }elseif(!$paths.ContainsKey($r)){throw "untracked compile input $r"}
        $links++
    }
}
"PASS $($rows.Count) ordered tracked paths, $($projects.Count) evaluated projects and $links compile entries including repeated links"
foreach($kind in 'project','friend','binary input','package','linked source','recovered source','PE'){
    "$kind $(($edges|Where-Object type -eq $kind).Count)"
}
$runtime=([xml](Get-Content "$Root/base/eng/SpatialLab.Runtime.slnx" -Raw)).Solution.Project.Path -replace '^\.\./',''
foreach($id in $runtime){
    $p=$projects|Where-Object id -eq $id
    $pe=@($edges|Where-Object {$_.type -eq 'PE' -and $_.from -eq $id})
    if(!$pe.Count){throw "no PE $id"}
    $closure=@($p.refs)
    foreach($child in $p.refs){$closure+=@(($projects|Where-Object id -eq $child).refs)}
    foreach($asm in ($pe.to -like 'Spatial.*')){
        if(($projects|Where-Object {$_.id -in $closure}).assembly -notcontains $asm){throw "$id PE $asm"}
    }
    foreach($r in $p.refs){if($pe.to -notcontains ($projects|Where-Object id -eq $r).assembly){throw "missing compiled edge $r"}}
}
"PASS all $($runtime.Count) runtime PEs, direct project references and observed spatial edges within transitive closure"
$shared=$projects.sources|Group-Object|Where-Object Count -gt 1
"Repeated compile inputs $($shared.Count)"
foreach($id in 'Spatial.Core.Next','Dynamics','Spatial.PlayableWorld'){
    $p=$projects|Where-Object assembly -eq $id
    "$id PE "+(($edges|Where-Object {$_.type -eq 'PE' -and $_.from -eq $p.id}).to -join ', ')
}
$files=$rows|Where-Object {$_.path -match '\.cs$' -and $_.path -notin $projects.sources}
"Tracked C# paths outside evaluated Compile $($files.Count)"
$files|Group-Object category|ForEach-Object {"$($_.Name) $($_.Count)"}
