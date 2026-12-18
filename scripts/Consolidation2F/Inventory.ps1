param([string]$Output='docs/evidence/consolidation.2f')
$ErrorActionPreference='Stop'
$dest=(New-Item -ItemType Directory -Force $Output).FullName
$files=git ls-files
if($LASTEXITCODE){throw 'Run at repository root'}
$source=@{}
foreach($file in $files -match '\.(cs|gd|ps1)$'){
    $source[$file]=[pscustomobject]@{file=$file;lines=[IO.File]::ReadAllLines((Resolve-Path $file).Path).Length;projects=''}
}


$full=([xml](Get-Content SpatialLab.slnx -Raw)).Solution.Project.Path
$runtime=([xml](Get-Content eng/SpatialLab.Runtime.slnx -Raw)).Solution.Project.Path -replace '^\.\./',''
function Find-Tracked([string]$dir,[string]$pattern){
    foreach($spec in $pattern.Split(';')){
        if(!$spec -or $spec.Contains('$(')){continue}
        $safe=$spec.Replace('*','__wild__')
        $absolute=[IO.Path]::GetFullPath("$pwd/$dir/$safe").Replace('__wild__','*')
        $key=$absolute.Substring($pwd.Path.Length+1).Replace('\','/')
        $regex='^'+[regex]::Escape($key).Replace('\*\*/','(.*/)?').Replace('\*','[^/]*')+'$'
        $files -match $regex
    }
}
$graph=@{}
foreach($path in $files -match '\.csproj$'){
    $dir=$path.Substring(0,$path.LastIndexOf('/'))
    $doc=[xml](Get-Content $path -Raw)
    $refs=@(foreach($ref in $doc.SelectNodes('//ProjectReference')){Find-Tracked $dir $ref.Include})
    $local=@($source.Keys|Where-Object {$_ -like "$dir/*.cs"})
    $extra=@(foreach($ref in $doc.SelectNodes('//Compile[@Include]')){Find-Tracked $dir $ref.Include})
    $all=@(($local+$extra)|Sort-Object -Unique)
    $total=0
    foreach($file in $all){
        if(!$source.ContainsKey($file)){throw $file}
        $source[$file].projects=($source[$file].projects+' '+$path).Trim()
        $total+=$source[$file].lines
    }
    $assembly=$doc.SelectSingleNode('//AssemblyName')
    $graph[$path]=[pscustomobject]@{
        project=$path
        assembly=if($assembly){$assembly.InnerText}else{[io.path]::GetFileNameWithoutExtension($path)}
        runtime=($path -in $runtime);full=($path -in $full)
        files=$all.Count;lines=$total;links=$extra.Count;direct=($refs -join ' ');closure='';consumers=''
        dllInputs=(($doc.SelectNodes('//Reference')|ForEach-Object {$_.Include}) -join ' ')
        generatedBy=(($doc.SelectNodes('//Exec')|ForEach-Object {$_.Command}) -join ' ')
    }
}
foreach($item in $graph.Values){
    $seen=@()
    $todo=@($item.direct.Split(' ')|Where-Object {$_})
    for($i=0;$i -lt $todo.Count;$i++){
        $p=$todo[$i]
        if($p -eq $item.project -or !$graph.ContainsKey($p)){throw $p}
        if($p -in $seen){continue}
        $seen+=$p
        $todo+=@($graph[$p].direct.Split(' ')|Where-Object {$_})
    }
    $item.closure=($seen|Sort-Object) -join ' '
    $item.consumers=($graph.Keys|Where-Object {$item.project -in $graph[$_].direct.Split(' ')}|Sort-Object) -join ' '
}
$graph.Values|Sort-Object project|Export-Csv "$dest/projects.csv" -Encoding UTF8 -NoTypeInformation
$source.Values|Sort-Object file|Export-Csv "$dest/files.csv" -Encoding UTF8 -NoTypeInformation
foreach($group in 'full','runtime'){
    $items=@($graph.Values|Where-Object {$_.$group})
    $set=@($source.Values|Where-Object {$_.projects.Split(' ')|Where-Object {$_ -in $items.project}})
    "$group $($items.Count) projects $($set.Count) files $(($set|Measure-Object -Property lines -Sum).Sum) lines"
}
$services=foreach($line in Get-Content docs/Consolidation.2F-Inventory.md -Encoding UTF8){
    if(!$line.StartsWith('| [')){continue}
    $cells=$line.Trim('|').Split('|').Trim()
    if($cells.Count -ne 7){throw $line}
    $path=$cells[0].Split('(')[1].TrimEnd(')').Substring(3)
    $owners=@($source.Values|Where-Object {$_.file -eq $path -or $_.file.StartsWith("$path/")}|ForEach-Object {$_.projects.Split(' ')}|Where-Object {$_}|Sort-Object -Unique)
    if(!(Test-Path -LiteralPath $path)){throw $path}
    [pscustomobject]@{
        name=$cells[0].Split(']')[0].TrimStart('[');location=$path;status=$cells[1];access=$cells[2]
        service=$cells[3];consumer=$cells[4];evidence='docs/'+$cells[5].Split('(')[1].TrimEnd(')')
        limit=$cells[6];owners=($owners -join ' ')
        restoration=if($cells[1] -eq 'Archived'){'d9bef19 audit'}elseif($path -like '*2D/Prepare*'){'d7bc404 controls with 0d52f51'}elseif($path -like 'scripts/Consolidation2F*'){'2F verification'}else{'d7bc404 plus linked report'}
    }
}
if(!$services -or ($services|Group-Object name|Where-Object Count -ne 1)){throw 'Missing or duplicate services'}
$services|Export-Csv "$dest/services.csv" -NoTypeInformation -Encoding UTF8
$services|Group-Object status|Format-Table Name,Count
