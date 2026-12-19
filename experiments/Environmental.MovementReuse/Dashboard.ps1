param([string]$Root='artifacts/ef3c/replay')
$ErrorActionPreference='Stop'
$page=Get-Content "$PSScriptRoot/view.html" -Raw -Encoding UTF8
foreach($name in 'quality','feedback','summary','comparisons'){
    $csv=Get-Content "$Root/$name.csv" -Raw
    $page=$page.Replace($name.ToUpperInvariant()+'_DATA',$csv.Replace('"','').Trim())
}
[IO.File]::WriteAllText([IO.Path]::GetFullPath("$Root/visual.html"),$page)
