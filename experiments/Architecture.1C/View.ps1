param([string]$Output='artifacts/ar1c/primary')
$ErrorActionPreference='Stop'
$template=Get-Content "$PSScriptRoot/Viewer.html" -Raw -Encoding utf8
$summary=Import-Csv "$Output/summary.csv" | Select-Object scenario,lane,us,bytes,stable | ConvertTo-Json -Compress
$scenes=Get-Content "$Output/scenes.json" -Raw
[IO.File]::WriteAllText([IO.Path]::GetFullPath("$Output/room.html"),$template.Replace('SCENE_DATA',$scenes).Replace('COST_DATA',$summary),[Text.UTF8Encoding]::new($false))
