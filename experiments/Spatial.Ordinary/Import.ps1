param([string]$Config)
$ErrorActionPreference='Stop'
$src="$PSScriptRoot/../../src/Spatial.Core"
$cases="$PSScriptRoot/../../scripts"
function Read-Section($path,$first,$last=''){
    $s=Get-Content -Encoding utf8 -Raw $path
    $lo=$s.IndexOf($first)
    $hi=if($last){$s.IndexOf($last,$lo)}else{$s.Length}
    if($lo -lt 0 -or $hi -le $lo){throw "Missing section $first in $path"}
    $s.Substring($lo,$hi-$lo)
}
$chunks="$cases/Consolidation1C/Chunks.cs"
$layout="$cases/Consolidation1CL/Layouts.cs"
$rays="$src/BrickRayTraversal.cs"
# Pin shared kernels to the original controls without adding access to Core internals.
$code=@(
    'global using SpatialLab;'
    'global using System.Numerics;'
    'using System.Runtime.CompilerServices;'
    'namespace Ordinary;'
    (Read-Section "$src/PartitionedRootDirectory.cs" 'internal enum RootDirectoryMode' '// Logical per-snapshot')
    (Read-Section $chunks 'internal enum EncodingPolicy' 'internal sealed partial class ChunkView').Replace('internal enum Travel','public enum Travel')
    (Read-Section $layout 'internal enum LocalOrder' 'internal sealed partial class ChunkWriter')
    (Read-Section $layout 'internal sealed class QueryWork' 'internal sealed partial class ChunkView').Replace('unknown==null&&Exceptions==1','unknown==null&&Exceptions==1&&!Dense')
    'public sealed partial class Snapshot {'
    (Read-Section $chunks '    private static void Validate(' '    internal OccupiedCells Copy')
    (Read-Section $layout '    private (ulong bits,ulong gaps) Aligned(')
    (Read-Section "$PSScriptRoot/../Spatial.Micro/Stepper.cs" 'internal struct Stepper').Replace('Stepper','CellRayStepper')
    (Read-Section $rays 'internal readonly record struct BrickRayResult' 'internal readonly record struct BrickStep').Replace('internal readonly','public readonly')
    'internal static class BrickRayTraversal {'
    (Read-Section $rays '    internal static void ValidateRay(')
    (Read-Section "$cases/Consolidation1C/Travel.cs" 'internal sealed class PathTrace').Replace('internal sealed partial class ChunkView','public sealed partial class Snapshot').Replace('internal sealed class PathTrace','public sealed class PathTrace').Replace('internal BrickRayResult Cast','public BrickRayResult Cast')
)
$code|Set-Content "$PSScriptRoot/obj/$Config/Shared.cs" -Encoding utf8
