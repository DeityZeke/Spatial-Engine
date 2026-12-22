param([string]$Root='artifacts/b4b',[string]$Output='capture')
$ErrorActionPreference='Stop'
$dest=(Resolve-Path $Root).Path
$env:DOTNET_GCHeapHardLimit='100000000'
$out=(New-Item -ItemType Directory -Force "$dest/$Output").FullName
$clock=[Diagnostics.Stopwatch]::StartNew()
foreach($id in 'Next','Fast','Six','Index','S64','S64Six','S64Index','S256','S256Six'){
    if($clock.Elapsed.TotalMinutes -gt 27 -or (Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory -lt 7340032){throw 'resource stop'}
    $dir=(New-Item -ItemType Directory -Force "$dest/inspection/$id").FullName
    Get-ChildItem "$dest/canonical/$id" -File|Copy-Item -Destination $dir
    Copy-Item "$PSScriptRoot/Details.cs" $dir
    $file="$dir/$id.csproj"
    (Get-Content $file -Raw).Replace('</DefineConstants>',';DETAIL</DefineConstants>')|Set-Content $file
    # Reuse the pinned identity ledger unchanged, without the old driver.
    $old=[IO.File]::ReadAllText("$dest/base/scripts/Architecture1D3B4A/Audit.cs")
    $old=$old.Substring(0,$old.IndexOf('    static void History'))+$old.Substring($old.IndexOf('    static long Align'))
    $old=$old.Substring(0,$old.IndexOf('    static void Shape'))+$old.Substring($old.IndexOf('    [UnsafeAccessor'))
    $old=$old.Substring(0,$old.IndexOf('    static void Main'))+'}'
    [IO.File]::WriteAllText("$dir/Arrays.cs",$old.Replace('partial class Audit','partial class Details'))
    # Extra timing marks only in the separate original attribution copy.
    if($id -eq 'Next'){
        $file="$dir/OccupancyWorld.cs"
        $text=[IO.File]::ReadAllText($file)
        foreach($entry in @(
            @('var old = current.Find(key);',1),@('var block = edit.Freeze();',2),
            @('old.Present);',3),@('rescan = true;',4),@('next.Summary![group] = count;',5),
            @('out int partitions);',6),@('item.Key); rescans++; }',7))){
            $needle=$entry[0]
            if(!$text.Contains($needle)){throw $needle}
            $text=$text.Replace($needle,"$needle Details.Mark($($entry[1]));")
        }
        [IO.File]::WriteAllText($file,$text)
    }
    dotnet build $dir -c Release -v:q
    if($LASTEXITCODE){throw $id}
    New-Item -ItemType Directory -Force "$out/$id"|Out-Null
    dotnet "$dir/bin/Release/net11.0/$id.dll" "$out/$id" $id
    if($LASTEXITCODE){throw $id}
}
"Total $($clock.Elapsed.TotalSeconds) seconds"
