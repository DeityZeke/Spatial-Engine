param([string]$Root='artifacts/ef3b/replay')
$ErrorActionPreference='Stop'
$rows=[IO.File]::ReadAllLines((Resolve-Path "$Root/profile.csv"))
$profile=foreach($line in $rows[1..($rows.Length-1)]){
    $r=$line.Split(',')
    $r[0],$r[1],$r[2],([double]$r[3]).ToString('G5',[cultureinfo]::InvariantCulture),([double]$r[5]).ToString('G5',[cultureinfo]::InvariantCulture) -join ','
}
$page=Get-Content "$PSScriptRoot/view.html" -Raw -Encoding UTF8
$page=$page.Replace('PROFILE_DATA',($profile -join "`n"))
foreach($name in 'results','summary','ports','local'){
    $page=$page.Replace($name.ToUpperInvariant()+'_DATA',(Get-Content "$Root/$name.csv" -Raw).Replace('"','').Trim())
}
[IO.File]::WriteAllText([IO.Path]::GetFullPath("$Root/visual.html"),$page)
