param([string]$Root='artifacts/b4b')
$ErrorActionPreference='Stop'
$dest=(Resolve-Path $Root).Path
$env:DOTNET_GCHeapHardLimit='100000000'
foreach($id in 'Next','Six','Index','S64Six','S64Index'){
    if((Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory -lt 7340032){throw 'resource stop'}
    $dir=(New-Item -ItemType Directory -Force "$dest/pressure/$id").FullName
    Get-ChildItem "$dest/canonical/$id" -File|Copy-Item -Destination $dir
    Copy-Item "$PSScriptRoot/Pressure.cs" $dir
    $file="$dir/$id.csproj"
    (Get-Content $file -Raw).Replace('</PropertyGroup>','<StartupObject>Pressure</StartupObject></PropertyGroup>')|Set-Content $file
    dotnet run -c Release --project $dir -- "$dest/capture/$id"
    if($LASTEXITCODE){throw $id}
}
