param([string]$Root='artifacts/b4c',[ValidateSet('canonical','fault','audit')][string]$Kind='canonical')
$ErrorActionPreference='Stop'
$dest=(Resolve-Path $Root).Path
$dir=(New-Item -ItemType Directory -Force "$dest/$Kind").FullName
foreach($id in 'Next','S64Six','Set','Count','Key','Mask','Policy'){
    $base=if($id -eq 'Next'){'Next'}else{'S64Six'}
    if($Kind -eq 'fault' -and $id -eq $base){continue}
    $stage=(New-Item -ItemType Directory -Force "$dir/$id").FullName
    $prior="$dest/priorBuild/canonical/$base"
    Get-ChildItem $prior -File|Where-Object {$_.Extension -ne '.csproj'}|Copy-Item -Destination $stage
    $flags=''
    foreach($f in 'Pages','Lookup','Update','Study','Check','Workload','Geometry'){
        if(Test-Path "$PSScriptRoot/$f.cs"){Copy-Item "$PSScriptRoot/$f.cs" $stage}
    }
    $path="$stage/Proof.cs"
    [IO.File]::WriteAllText($path,([IO.File]::ReadAllText($path).Replace('static void Main(string[] args)','internal static void Run(string[] args)')))
    if($Kind -eq 'fault'){$flags+=';FAULT'}
    function Patch([string]$from,[string]$to){
        if(!$script:t.Contains($from) -or $script:t.IndexOf($from) -ne $script:t.LastIndexOf($from)){throw "$id $from"}
        $script:t=$script:t.Replace($from,$to)
    }
    if($id -ne $base){
        $flags+=';ALT'
        if($id -ne 'Count'){$flags+=';PRIVATE'}
        if($id -eq 'Set'){$flags+=';SET'}
        if($id -in 'Mask','Policy'){$flags+=';MASK'}
        if($id -eq 'Policy'){$flags+=';POLICY'}
        $path="$stage/OccupancyWorld.cs"
        $t=[IO.File]::ReadAllText($path)
        $i=$t.IndexOf('            if (next.Mode == Travel.Direct')
        $j=$t.IndexOf('        }',$i)
        if($i -lt 0 -or $j -lt $i){throw 'coarse body'}
        $t=$t.Remove($i,$j-$i)
        Patch 'else Maintain(next,changes.AsSpan(0,pos),out rescans);' @'
else if(next.Mode==Travel.Coarse)PrepareGroups(next,changes.AsSpan(0,pos),out rescans);
        else Maintain(next,changes.AsSpan(0,pos),out rescans);
'@
        [IO.File]::WriteAllText($path,$t)
        $path="$stage/OccupancyView.cs"
        $t=[IO.File]::ReadAllText($path)
        $type=switch($id){'Set'{'HashSet<GridPoint>'}'Key'{'Pages<KeyOnly>'}default{'Pages<Item>'}}
        Patch 'Dictionary<GridPoint, int>? Summary;' "$($type)? Summary;"
        if($id -eq 'Policy'){Patch 'Summary = s.Summary;' 'Summary = s.Summary; GroupShift=s.GroupShift; Hierarchy=s.Hierarchy;'}
        [IO.File]::WriteAllText($path,$t)
        $path="$stage/Traversal.cs"
        $t=[IO.File]::ReadAllText($path)
        Patch 'Summary!.ContainsKey(key)' 'Has(key)'
        if($id -eq 'Policy'){
            Patch '10, span);' '4+GroupShift, span);'
            Patch 'const long max = GridPoint.Limit;' @'
if(Hierarchy!=0)return ParentScan(world,ray,query,span,budget,inspectionDepth);
        const long max = GridPoint.Limit;
'@
        }
        [IO.File]::WriteAllText($path,$t)
    }
    if($Kind -eq 'audit'){
        $flags+=';AUDIT'
        & "$PSScriptRoot/Marks.ps1" $stage $id
    }
    $project=[IO.File]::ReadAllText("$prior/$base.csproj").Replace('</DefineConstants>',"$flags</DefineConstants><StartupObject>Check</StartupObject>")
    [IO.File]::WriteAllText("$stage/$id.csproj",$project)
    dotnet build $stage -c Release -v:q
    if($LASTEXITCODE){throw $id}
}
Get-ChildItem $dir -Directory|ForEach-Object{Get-ChildItem $_.FullName -File}|Sort-Object FullName|ForEach-Object{
    "$($_.Directory.Name)/$($_.Name) $((Get-FileHash $_.FullName).Hash)"
}|Set-Content "$dir/hashes.txt"
