param([string]$Root)
$ErrorActionPreference='Stop'
# Called by Build.ps1 after checking the pinned kernel hashes.
function Replace-Once([string]$old,[string]$new){
    if(!$script:text.Contains($old) -or $script:text.IndexOf($old) -ne $script:text.LastIndexOf($old)){throw $old}
    $script:text=$script:text.Replace($old,$new)
}
function Save-Source { [IO.File]::WriteAllText($script:path,$script:text) }
foreach($id in 'Next','S64','S256'){
    $stage=(New-Item -ItemType Directory -Force "$Root/$id").FullName
    if(Test-Path "$stage/tree"){throw 'Use fresh output for generation'}
    [IO.Compression.ZipFile]::ExtractToDirectory("$Root/input.zip","$stage/tree")
    $src="$stage/tree/src/Spatial.Core.Next"
    $flags='SPATIAL_NEXT_STEPPER'
    if($id -ne 'Next'){
        $flags+=';SEG'
        $path="$src/OccupancyView.cs"
        $text=[IO.File]::ReadAllText($path)
        $width=[int]$id.Substring(1)
        Replace-Once 'internal readonly Row[]?[] Rows;' "internal const int Width = $width;`n    internal readonly Row[]?[]?[] Rows;"
        Replace-Once ' & 255;' ' & (Width * Width - 1);'
        Replace-Once 'new Row[256][]' 'new Row[Width][][]'
        Replace-Once '(Row[]?[])s.Rows.Clone()' '(Row[]?[]?[])s.Rows.Clone()'
        Replace-Once 'var a = Rows[b];' 'var a = Rows[b / Width]?[b % Width];'
        Replace-Once 'foreach (var a in Rows)' 'foreach (var segment in Rows) if (segment != null) foreach (var a in segment)'
        Replace-Once 'new int[256]' 'new int[Width * Width]'
        Replace-Once 'Rows.Length * IntPtr.Size' '(Rows.Length + Rows.Count(s=>s!=null) * Width) * IntPtr.Size'
        Save-Source
        $path="$src/OccupancyWorld.cs"
        $text=[IO.File]::ReadAllText($path)
        Replace-Once 'Merge(Row[]?[] buckets' 'Merge(Row[]?[]?[] buckets'
        Replace-Once 'int copied = 0;' 'int copied = 0, segment = -1;'
        Replace-Once 'var old = buckets[b] ?? [];' @'
const int width = OccupancyView.Width;
            int slot = b % width;
            if (segment != b / width)
            {
                segment = b / width;
                buckets[segment] = buckets[segment] is { } existing
                    ? (Row[]?[])existing.Clone() : new Row[width][];
            }
            var page = buckets[segment]!;
            var old = page[slot] ?? [];
'@
        Replace-Once 'buckets[b] = length == 0 ? null : rows;' @'
page[slot] = length == 0 ? null : rows;
            if (length == 0 && (end == changes.Length || changes[end].Bucket / width != segment)
                && Array.TrueForAll(page, leaf => leaf == null)) buckets[segment] = null;
'@
        Save-Source
    }
    foreach($item in Get-ChildItem "$src/*.cs"){"$id $($item.Name) $((Get-FileHash $item.FullName).Hash)"}
    # Independent project clients use an uninstrumented library. Timed assemblies compile the same
    # exact sources into isolated, identically shaped executables for internal entry measurements.
    foreach($client in 'tests/Next.Tests','examples/Spatial.Voxel.Sample'){
        dotnet build "$stage/tree/$client" -c Release --nologo > "$stage/$(Split-Path $client -Leaf).log"
        if($LASTEXITCODE){throw $client}
    }
    Copy-Item "$Root/input/global.json","$Root/input/Directory.Build.props" $stage
    $project=@"
<Project Sdk="Microsoft.NET.Sdk">
<PropertyGroup><OutputType>Exe</OutputType><EnableDefaultCompileItems>false</EnableDefaultCompileItems><DefineConstants>$flags</DefineConstants></PropertyGroup>
<ItemGroup>
<Compile Include="tree/src/Spatial.Core.Next/*.cs;tree/src/Shared/CellRayStepper.cs;tree/examples/Spatial.Voxel.Sample/Tunnel.cs;*.cs"/>
</ItemGroup></Project>
"@
    $project|Set-Content "$stage/$id.csproj"
    foreach($file in 'Work','Layouts','Audit'){Copy-Item "$PSScriptRoot/$file.cs" $stage}
    dotnet build "$stage/$id.csproj" -c Release --nologo
    if($LASTEXITCODE){throw $id}
}
Build-Host Runner @("$PSScriptRoot/Schedule.cs")
