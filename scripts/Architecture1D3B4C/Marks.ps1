param([string]$Stage,[string]$Id)
$ErrorActionPreference='Stop'
# Audit builds only. Reuse the verified 4A array ledger unchanged.
$old=[IO.File]::ReadAllText("$Stage/../../post/tree/scripts/Architecture1D3B4A/Audit.cs")
$old=$old.Substring(0,$old.IndexOf('    static void History'))+$old.Substring($old.IndexOf('    static long Align'))
$old=$old.Substring(0,$old.IndexOf('    static void Shape'))+$old.Substring($old.IndexOf('    [UnsafeAccessor'))
$old=$old.Substring(0,$old.IndexOf('    static void Main'))+'}'
[IO.File]::WriteAllText("$Stage/Ledger.cs",$old)
Copy-Item "$PSScriptRoot/Audit.cs","$PSScriptRoot/Rays.cs","$PSScriptRoot/Lifetime.cs" $Stage
function Edit-Source([string]$Name,[scriptblock]$Callback){
    $path="$Stage/$Name.cs"
    $script:source=[IO.File]::ReadAllText($path)
    & $Callback
    [IO.File]::WriteAllText($path,$script:source)
}
function Replace-Marker([string]$From,[string]$To){
    if(!$script:source.Contains($From) -or $script:source.IndexOf($From) -ne $script:source.LastIndexOf($From)){throw "$Id $From"}
    $script:source=$script:source.Replace($From,$To)
}
Edit-Source Traversal {
    $test=if($Id -in 'Next','S64Six'){'Summary!.ContainsKey(key)'}else{'Has(key)'}
    Replace-Marker "if (!$test)" "if (!Audit.Visit(key,segment,$test))"
    Replace-Marker 'var b = Find(key);' 'Audit.Roots++; var b = Find(key);'
    Replace-Marker 'switch (b.Point' 'Audit.Cells++; switch (b.Point'
}
if($Id -eq 'Policy'){
    Edit-Source Lookup {
        Replace-Marker 'if(bits==0&&(!logical||unlimited))continue;' 'if(Audit.Parent(parent,block,bits==0&&(!logical||unlimited)))continue;'
        Replace-Marker 'if((bits&Space.Bit(group))==0)continue;' 'if(!Audit.Visit(group,interval,(bits&Space.Bit(group))!=0))continue;'
    }
}
Edit-Source OccupancyWorld {
    Replace-Marker 'copied = Merge(next.Rows' 'Audit.Mark(1); copied = Merge(next.Rows'
    Replace-Marker 'out int partitions);' 'out int partitions); Audit.Mark(2);'
    if($Id -in 'Next','S64Six'){
        Replace-Marker 'if (ReferenceEquals(next.Summary' 'Audit.Mark(1); if (ReferenceEquals(next.Summary'
        Replace-Marker 'new(current.Summary);' 'new(current.Summary); Audit.Mark(5);'
        Replace-Marker 'next.Summary![group] = count;' 'next.Summary![group] = count; Audit.Mark(4);'
    }
    Replace-Marker 'Last = new(pos,' 'Audit.Mark(6); Last = new(pos,'
}
if($Id -notin 'Next','S64Six'){
    Edit-Source Update {
        Replace-Marker 'if(size==0)' 'Audit.Mark(3); if(size==0)'
        Replace-Marker 'if(count!=0)' 'Audit.Mark(4); if(count!=0)'
        Replace-Marker '// Six prepares' 'Audit.Mark(5); // Six prepares'
    }
}
