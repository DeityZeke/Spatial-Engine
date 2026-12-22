param([string]$Output='docs/evidence/architecture.1d.3a/index.html')
$ErrorActionPreference='Stop'
Set-Location "$PSScriptRoot/../.."
$d='docs/evidence/architecture.1d.3a'
function Read-ReviewText([string]$path){[IO.File]::ReadAllText((Resolve-Path -LiteralPath $path)).Replace("`r","")}
function Read-ReviewMatrix([string]$suffix){
    $report=Read-ReviewText "docs/Architecture-Review.1D.3A-$suffix.md"
    if($report -notmatch '(?s)<!-- compare -->(.+?)<!-- /compare -->'){throw $suffix}
    $Matches[1].Trim()
}
$payload=[ordered]@{
    nodes=@(Read-ReviewText "$d/components.json"|ConvertFrom-Json|ForEach-Object {$_})
    edges=@(Read-ReviewText "$d/edges.json"|ConvertFrom-Json|ForEach-Object {$_})
    space=@(Read-ReviewText "$d/workspace.json"|ConvertFrom-Json|ForEach-Object {$_})
    spatial=(Read-ReviewMatrix spatial)
    environmental=(Read-ReviewMatrix environmental)
}
$data=($payload|ConvertTo-Json -Compress -Depth 8).Replace('<','\u003c')
$html=(Read-ReviewText "$PSScriptRoot/Explorer.html").Replace('/*DATA*/',$data)
[IO.File]::WriteAllText([IO.Path]::GetFullPath($Output),$html,[Text.UTF8Encoding]::new($false))
