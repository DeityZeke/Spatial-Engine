param([string]$Root='artifacts/b4b')
$ErrorActionPreference='Stop'
$env:DOTNET_GCHeapHardLimit='100000000'
$dest=(Resolve-Path $Root).Path
# Keep the signed fixture construction and independent 8-bit collision selector verbatim.
$old=(git show '061d091:scripts/Architecture1D3B1/Structure/Program.cs') -join [Environment]::NewLine
$shapes=$old.Substring($old.IndexOf('foreach(var (x,y,z)'),$old.IndexOf('static GridPoint Cell')-$old.IndexOf('foreach(var (x,y,z)'))
foreach($id in 'Next','Fast','Six','Index','S64','S64Six','S64Index','S256','S256Six'){
    $dir=(New-Item -ItemType Directory -Force "$dest/replay/$id").FullName
    Get-ChildItem "$dest/canonical/$id" -File|Copy-Item -Destination $dir
    $file="$dir/$id.csproj"
    (Get-Content $file -Raw).Replace('</PropertyGroup>','<StartupObject>Replay</StartupObject></PropertyGroup>')|Set-Content $file
    [IO.File]::WriteAllText("$dir/Replay.cs",([IO.File]::ReadAllText("$PSScriptRoot/Replay.cs").Replace('// FIXTURES',$shapes)))
    dotnet run -c Release --project $dir -- "$dest/capture/$id/matched.csv"
    if($LASTEXITCODE){throw $id}
    $control=Import-Csv "$dest/prior/work.csv"|Where-Object {$_.history -eq 'False' -and $_.action -in 'central','return','edge','restore','batch','refill'}
    $actual=Import-Csv "$dest/capture/$id/matched.csv"
    if($actual.Count -ne 180 -or (Compare-Object $control $actual -SyncWindow 0 -Property layout,mode,action,roots,dirty,minY,maxY)){throw $id}
    if($id -in 'Next','Fast','S64','S256' -and (Compare-Object $control $actual -SyncWindow 0 -Property rescanned)){throw $id}
    "PASS $id"
}
