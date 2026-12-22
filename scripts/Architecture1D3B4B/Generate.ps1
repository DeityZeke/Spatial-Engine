param([string]$Root,[switch]$Fault)
$ErrorActionPreference='Stop'
$base="$Root/base"
$prior="$base/scripts/Architecture1D3B4A"
$dir=if($Fault){"$Root/inject"}else{"$Root/canonical"}
New-Item -ItemType Directory -Force $dir|Out-Null
foreach($id in 'Next','Fast','Six','Index','S64','S64Six','S64Index','S256','S256Six'){
    if($Fault -and $id -notmatch 'Six|Index'){continue}
    $stage=(New-Item -ItemType Directory -Force "$dir/$id").FullName
    $layout=if($id -match '^S\d+'){$Matches[0]}else{'Next'}
    $flags='SPATIAL_NEXT_STEPPER'
    if($layout -ne 'Next'){$flags+=';SEG'}
    if($Fault){$flags+=';FAULT'}
    Copy-Item "$Root/priorBuild/$layout/tree/src/Spatial.Core.Next/*.cs","$base/src/Shared/CellRayStepper.cs","$base/global.json","$base/Directory.Build.props","$base/examples/Spatial.Voxel.Sample/Tunnel.cs","$prior/Layouts.cs" $stage
    foreach($f in 'Scene','Faces','Maintenance','Proof','Work','Details'){
        if($f -ne 'Details' -and (Test-Path "$PSScriptRoot/$f.cs")){Copy-Item "$PSScriptRoot/$f.cs" $stage}
    }
    [IO.File]::WriteAllText("$stage/PriorWork.cs",([IO.File]::ReadAllText("$prior/Work.cs") -creplace '\bWork\b','PriorWork'))
    $tests=[IO.File]::ReadAllText("$base/tests/Next.Tests/Program.cs")
    $tests=$tests.Replace('static void Check(', 'static class Original { public static void Run(string[] args){ static void Check(')
    [IO.File]::WriteAllText("$stage/Original.cs",$tests+"}}")
    if($id -match 'Fast|Six|Index'){
        $file="$stage/OccupancyWorld.cs"
        $t=[IO.File]::ReadAllText($file).Replace('public sealed class OccupancyWorld','public sealed partial class OccupancyWorld')
        function Substitute([string]$start,[string]$stop,[string]$to){
            $i=$script:t.IndexOf($start)
            $j=$script:t.IndexOf($stop,$i)
            if($i -lt 0 -or $j -le $i){throw $start}
            $script:t=$script:t.Substring(0,$i)+$to+[Environment]::NewLine+$script:t.Substring($j)
        }
        if($id -eq 'Fast'){
            $flags+=';FAST'
            Substitute '        if (rescan)' '        Last = new(pos' '        if(rescan) next.Envelope=Scan(next,out rescans).Bounds;'
        }else{
            if($id.EndsWith('Six')){$flags+=';SIX'}else{$flags+=';TABLE'}
            $t=$t.Replace('        bool rescan = false;','')
            Substitute '            if (block.Present)' '            if (next.Mode != Travel.Coarse)' ''
            Substitute '        if (rescan)' '        Volatile.Write' @'
        if(next.Mode==Travel.Direct)Discard();
        else Maintain(next,changes.AsSpan(0,pos),out rescans);
        Last = new(pos, copied, prior, frozen, rescans, partitions);
'@
        }
        [IO.File]::WriteAllText($file,$t)
    }
    "<Project Sdk='Microsoft.NET.Sdk'><PropertyGroup><OutputType>Exe</OutputType><DefineConstants>$flags</DefineConstants></PropertyGroup></Project>"|Set-Content "$stage/$id.csproj"
    dotnet build $stage -c Release -v:q
    if($LASTEXITCODE){throw $id}
}
Get-ChildItem $dir -Directory | ForEach-Object {Get-ChildItem $_.FullName -File}|Sort-Object FullName|ForEach-Object{
    "$($_.Directory.Name)/$($_.Name) $((Get-FileHash $_.FullName).Hash)"
}|Set-Content "$dir/hashes.txt"
