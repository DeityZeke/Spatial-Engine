param([string]$Evidence='artifacts/ef2f/replay')
$ErrorActionPreference='Stop'
& "$PSScriptRoot/Verify.ps1" -Evidence $Evidence -Summarize
$root=(Resolve-Path $Evidence).Path
$html=Get-Content "$PSScriptRoot/View.html" -Encoding UTF8 -Raw
foreach($name in 'static','life','dynamic','frames','palette','accuracy','complete','support'){
    $html=$html.Replace("__${name}__",([IO.File]::ReadAllText("$root/$name.csv").Trim().Replace("`r",'')))
}
[IO.File]::WriteAllText("$root/visual.html",$html,[Text.UTF8Encoding]::new($false))
