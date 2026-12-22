$ErrorActionPreference='Stop'
Set-Location "$PSScriptRoot/../.."
$d='docs/evidence/architecture.1d.3b.1'
$payload=[ordered]@{
    layouts=@(Import-Csv "$d/layouts.csv")
    work=@(Import-Csv "$d/work.csv")
    replay=@([IO.File]::ReadAllLines((Resolve-Path "$d/Voxel-Project.txt"))|Where-Object {$_ -match '^section '})
    selections=@(Import-Csv "$d/selection.csv")
}|ConvertTo-Json -Compress -Depth 5
$html=[IO.File]::ReadAllText((Resolve-Path "$PSScriptRoot/Inspector.html")).Replace('/*DATA*/',$payload)
[IO.File]::WriteAllText((Join-Path (Resolve-Path $d) 'index.html'),$html,[Text.UTF8Encoding]::new($false))
