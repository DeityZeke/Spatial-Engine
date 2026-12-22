param([string]$Root='artifacts/b3',[string]$Lane='pre')
$ErrorActionPreference='Stop'
Set-Location "$PSScriptRoot/../.."
$out=(Resolve-Path "$Root/$Lane").Path
$base="$out\tree"
$revision=Get-Content "$out/rev.txt"
$history=(Resolve-Path "$Root/history/baseline/experiments").Path
$dest=(New-Item -ItemType Directory -Force "$out/inventory").FullName
$tool=(New-Item -ItemType Directory -Force "$out/indexer").FullName
# Reuse the 3A counting rules. Evaluate a specific isolated snapshot instead of its historic constant.
$prior='scripts/Architecture1D3A'
Copy-Item "$prior/Index.csproj",global.json,Directory.Build.props $tool
$source=(Get-Content "$prior/Index.cs" -Raw).Replace('ddd5f93',$revision)
$source=$source.Remove($source.IndexOf('var ignored='),$source.IndexOf('using var surface=')-$source.IndexOf('var ignored='))
$source|Set-Content "$tool/Index.cs" -Encoding utf8
$script=Get-Content "$prior/Evaluate.ps1" -Raw
$body=$script.Substring($script.IndexOf('$files=git')).Replace('ddd5f93',$revision)
('param($out,$base,$history); $ErrorActionPreference="Stop"'+[Environment]::NewLine+$body)|Set-Content "$tool/Evaluate.ps1" -Encoding utf8
& "$tool/Evaluate.ps1" $dest $base $history
dotnet run -c Release --project $tool -- $base $dest
if($LASTEXITCODE){throw 'index'}
$files=Import-Csv "$dest/files.tsv" -Delimiter ([char]9)
$projects=Get-Content "$dest/projects.json" -Raw|ConvertFrom-Json
$edges=Get-Content "$dest/edges.json" -Raw|ConvertFrom-Json
$ids=@{}
foreach($project in $projects){$ids[$project.id]=$project}
function Get-Closure($id){
    foreach($child in $ids[$id].refs){
        if(!$ids.ContainsKey($child)){throw $child}
        if($seen.Add($child)){Get-Closure $child}
    }
}
$graph=foreach($p in $projects){
    $seen=[Collections.Generic.HashSet[string]]::new()
    Get-Closure $p.id
    [pscustomobject]@{id=$p.id;assembly=$p.assembly;direct=$p.refs.Count;closure=$seen.Count;targets=($seen -join ';')}
}
$graph|Export-Csv "$dest/closure.csv" -NoTypeInformation
$links=git grep -n -E '\]\([^)]*\)' $revision -- '*.md'
$links|ForEach-Object {$f=($_ -split ':',4);foreach($m in [regex]::Matches($f[3],'\]\(([^)]+)\)')){"$($f[1]) $($f[2]) $($m.Groups[1].Value)"}}|Set-Content "$dest/links.txt" -Encoding utf8
$files|Group-Object {
    switch -Regex ($_.path){
        '^docs/evidence/' {'evidence';break}
        '^archive/' {'recovery';break}
        '^games/' {'application';break}
        '^(src/(Spatial\.(Core\.Next|Objects|Volumes|Observations)|Shared)/|experiments/Environmental\.Dynamics/|examples/(Next\.Sample|Spatial\.(Volumes|Voxel|Panels)\.Sample|Dynamics\.(Public|Observation)\.Sample)/|tests/(Next\.Tests|Dynamics\.Public\.Tests)/|eng/|scripts/Architecture1D3B2/(Inspect/|Public.txt)|Directory.Build.props|global.json)' {'current';break}
        '^experiments/Environmental\.Dynamics\.' {'active research';break}
        '^(src/|tests/|benchmarks/|examples/|tools/|fixtures/|scripts/Consolidation(1B|1G|2[A-E])/|experiments/(Detail.Sample|Spatial.Detail|HeatRoom|Spatial.Activity)/)' {'compatibility and controls';break}
        '^(experiments|scripts|tmp)/' {'reference research';break}
        default {'navigation and docs'}
    }
}|ForEach-Object {
    [pscustomobject]@{category=$_.Name;files=$_.Count;bytes=($_.Group|Measure-Object bytes -Sum).Sum;
    source=@($_.Group|Where-Object codeLines -gt 0).Count;lines=($_.Group|Measure-Object codeLines -Sum).Sum;
    projects=@($_.Group|Where-Object path -like '*.csproj').Count}
}|Export-Csv "$dest/counts.csv" -NoTypeInformation
Get-Content "$dest/counts.csv"
$edges|Group-Object type|Select-Object Name,Count
"Transitive edges $(($graph|Measure-Object closure -Sum).Sum)"
git count-objects -v > "$dest/git.txt"
