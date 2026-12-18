param([Parameter(Mandatory=$true)][ValidateSet('audit','controls')][string]$Lane,
    [Parameter(Mandatory=$true)][string]$Output,
    [string]$Packages='D:/Program Files/Godot_v4.7.2-stable_mono_win64/GodotSharp/Tools/nupkgs')
$ErrorActionPreference='Stop'
$dest=(New-Item -ItemType Directory -Force $Output).FullName
$work=Join-Path $env:TEMP "SpatialF-$Lane-$([guid]::NewGuid().ToString('N').Substring(0,8))"
$rev=if($Lane -eq 'audit'){'d9bef1982d525fb892ce803bbe72390293193cfa'}else{'d7bc404f03fe2ab70ea648975b10c2de193648b5'}
git clone -q --local --no-hardlinks --no-checkout . $work
if($LASTEXITCODE){throw 'clone'}
Write-Output $work
Push-Location $work
try{
    git checkout -q --detach $rev
    if($LASTEXITCODE -or (git status --porcelain)){throw 'checkout'}
    $env:NUGET_PACKAGES=Join-Path $work 'artifacts/packages'
    New-Item -ItemType Directory -Force artifacts|Out-Null
    if($Lane -eq 'audit'){
        $escaped=[Security.SecurityElement]::Escape((Resolve-Path $Packages).Path)
        "<configuration><packageSources><clear/><add key='Godot' value='$escaped'/></packageSources></configuration>"|Set-Content NuGet.Config
        & ./scripts/Consolidation1A/Run.ps1 *> "$dest/audit.log"
        Copy-Item artifacts/audit1a/replay/projects.tsv,artifacts/audit1a/replay/clients.txt $dest
    }else{
        foreach($id in '1G','2D','2E/Batch'){
            dotnet build "scripts/Consolidation$id" -c Release --nologo >> "$dest/controls-build.log"
            if($LASTEXITCODE){throw $id}
        }
        dotnet scripts/Consolidation2E/Batch/bin/Release/net11.0/Batch.dll $dest 1 1Gchecks 2Dreview *> "$dest/controls.log"
        if($LASTEXITCODE){throw 'checks'}
    }
    if(git diff --name-only){throw 'Historical tracked input changed'}
}finally{Pop-Location}
