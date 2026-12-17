# Isolate the experimental partial classes. Preserve original C method bodies.
param([string]$Config)
$ErrorActionPreference='Stop'
$code=foreach($file in (Get-ChildItem "$PSScriptRoot/../Spatial.Micro/*.cs" | Sort-Object Name)){
    (Get-Content -Encoding utf8 -Raw $file.FullName) -replace '(?m)^global using .*','' -replace 'namespace Micro;',''
}
@('global using SpatialLab;','global using System.Numerics;','global using static SpatialLab.PointOccupancy;','namespace Tuned;')+$code |
    Set-Content "$PSScriptRoot/obj/$Config/Parent.cs" -Encoding utf8
