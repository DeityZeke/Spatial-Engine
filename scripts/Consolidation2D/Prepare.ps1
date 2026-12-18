$ErrorActionPreference='Stop'
$base="$PSScriptRoot/../Consolidation1B"
$out=New-Item -ItemType Directory -Force "$PSScriptRoot/obj"
$timing=Get-Content -Raw -Encoding UTF8 "$base/Baseline.cs"
$timing=$timing.Substring(0,$timing.IndexOf('switch(args[0])'))+'Register(args[0]);'+[Environment]::NewLine+$timing.Substring($timing.IndexOf('        for(int w=-1;'))
# Compile a namespaced copy of the frozen S3 control. Never edit the original sources.
foreach($file in 'Inventory','Plume'){
    $source=git show "0d52f51:experiments/Spatial.Activity/$file.cs"
    if($LASTEXITCODE){throw 'Missing 2C control revision'}
    $source.Replace('namespace Spatial.Activity;', 'namespace Frozen; using PointOccupancy=Spatial.Next.PointOccupancy; using OccupancyView=Spatial.Next.OccupancyView;') | Set-Content "$out/$file.cs" -Encoding UTF8
}
$timing | Set-Content "$out/Host.cs" -Encoding UTF8
