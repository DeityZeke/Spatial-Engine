# Compile unchanged loops from the accepted baseline with only routing / view type substituted.
$ErrorActionPreference='Stop'
$base="$PSScriptRoot/../Consolidation1B"
$out=New-Item -ItemType Directory -Force "$PSScriptRoot/obj"
$timing=Get-Content -Raw -Encoding UTF8 "$base/Baseline.cs"
$timing=$timing.Substring(0,$timing.IndexOf('switch(args[0])'))+'Register(args[0]);'+[Environment]::NewLine+$timing.Substring($timing.IndexOf('        for(int w=-1;'))
$timing | Set-Content "$out/Host.cs" -Encoding UTF8
$surface=Get-Content -Raw -Encoding UTF8 "$base/../../tools/Spatial.Viewer/SandboxSurface.cs"
$surface.Replace('SandboxRead view','Baseline.Observation view')|Set-Content "$out/Surface.cs" -Encoding UTF8
$cases=Get-Content -Raw -Encoding UTF8 "$base/Spatial.cs"
$cases.Substring(0,$cases.IndexOf('    sealed class Store')).Replace('static readonly DomainLattice Grid','internal static readonly DomainLattice Grid')+'}' | Set-Content "$out/Shapes.cs" -Encoding UTF8
# Compare the actual 1E adapter with the initializer moved to the normal constructor.
$hybrid="$base/../../experiments/Spatial.Hybrids"
$chunks=Get-Content -Raw "$base/../Consolidation1C/Chunks.cs"
$local=$chunks.Substring($chunks.IndexOf('internal enum EncodingPolicy'))
$local=$local.Substring(0,$local.IndexOf('internal sealed partial class ChunkView'))
$local=$local.Replace('private readonly ulong[] bits = new ulong[64];','private readonly ulong[] bits;')
$local=$local.Replace('public Edit(Block before)', 'public Edit(ulong[] plane,ulong[]? coverage){bits=plane;gaps=coverage;foreach(ulong w in bits)count+=BitOperations.PopCount(w);} public Edit(Block before)').Replace('count = before.Count;', 'bits=new ulong[64];count = before.Count;')
$words=Get-Content -Raw "$base/../Consolidation1CL/Layouts.cs"
$words=$words.Substring($words.IndexOf('internal sealed class QueryWork'))
$words=$words.Substring(0,$words.IndexOf('    private static RegionResult Result'))+'}'
$pairs=Get-Content -Raw "$hybrid/Pairs.cs"
$pairs=$pairs.Substring($pairs.IndexOf('public interface ILocal'))
$pairs=$pairs.Substring(0,$pairs.IndexOf('public readonly struct Ranked'))+$pairs.Substring($pairs.IndexOf('public sealed class Pair'))
@('#pragma warning disable CS0649','using System.Runtime.CompilerServices; using Tuned; namespace Corrected;', $local, $words, $pairs) |
    Set-Content "$out/Correction.cs" -Encoding utf8
# Specialize the read boundary including optional direct masks.
foreach($f in Get-ChildItem "$base/../../src/Spatial.Thermal/Room*.cs" -Exclude RoomObservation.cs){
    if($f.Name -eq 'RoomObservation.cs'){continue}
    # Standalone copy has no external instrumentation subscribers.
    @('#pragma warning disable CS0649')+(Get-Content -Raw -Encoding utf8 $f.FullName).Replace('RoomHeat','TestHeat').Replace('OccupancyView','Baseline.Observation').Replace('var r=view.Classify(l.ResolveFinest(o,l.MaxDepth-2));','if(view.DirectHeat){Classes++;var word=view.Mask(o);if(word.gaps!=0)throw new InvalidOperationException("Unknown block");return word.bits;}var r=view.Classify(l.ResolveFinest(o,l.MaxDepth-2));') |
        Set-Content "$out/$($f.Name)" -Encoding utf8
}
