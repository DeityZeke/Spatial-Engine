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

