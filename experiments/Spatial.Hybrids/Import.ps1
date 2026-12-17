# Isolate the experimental partial classes. Preserve original C method bodies.
param([string]$Config)
$ErrorActionPreference='Stop'
$code=foreach($file in (Get-ChildItem "$PSScriptRoot/../Spatial.Micro/*.cs" | Sort-Object Name)){
    (Get-Content -Encoding utf8 -Raw $file.FullName) -replace '(?m)^global using .*','' -replace 'namespace Micro;',''
}
@('global using SpatialLab;','global using System.Numerics;','global using static SpatialLab.PointOccupancy;','namespace Tuned;')+$code |
    Set-Content "$PSScriptRoot/obj/$Config/Parent.cs" -Encoding utf8
# Reuse L2's exact descriptor and C2 conversion with the common staging plane.
$l2=Get-Content -Raw "$PSScriptRoot/../../scripts/Consolidation1C/Chunks.cs"
$words=Get-Content -Raw "$PSScriptRoot/../../scripts/Consolidation1CL/Layouts.cs"
$l2=$l2.Substring($l2.IndexOf('internal enum EncodingPolicy')).Split([string[]]@('internal sealed partial class ChunkView'),0)[0]
$l2=$l2.Replace('public Edit(Block before)', 'public Edit(ulong[] plane,ulong[]? coverage){bits=plane;gaps=coverage;foreach(ulong w in bits)count+=BitOperations.PopCount(w);} public Edit(Block before)')
$words=$words.Substring($words.IndexOf('internal sealed class QueryWork'))
$l2+"\n".Replace('\n',[Environment]::NewLine)+$words.Substring(0,$words.IndexOf('    private static RegionResult Result'))+'}' |
    Add-Content "$PSScriptRoot/obj/$Config/Parent.cs" -Encoding utf8
