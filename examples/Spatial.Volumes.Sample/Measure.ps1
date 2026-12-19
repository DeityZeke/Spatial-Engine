param([string]$Output='artifacts/ef4b')
$ErrorActionPreference='Stop'
Push-Location "$PSScriptRoot/../.."
try {
    $root=(New-Item -ItemType Directory -Force (Join-Path $Output (Get-Date -Format 'yyyyMMdd-HHmmss-fff'))).FullName
    $old=Join-Path $root 'EF4A'
    git archive -o "$root/original.zip" d0130fc src/Spatial.Volumes src/Spatial.Objects Directory.Build.props
    if($LASTEXITCODE){throw 'Could not obtain EF.4A'}
    Expand-Archive -LiteralPath "$root/original.zip" -DestinationPath $old
    $control=New-Item -ItemType Directory -Path "$old/Control"
    Copy-Item -LiteralPath "$PSScriptRoot/Discovery.cs" -Destination $control.FullName
    @'
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup><OutputType>Exe</OutputType></PropertyGroup>
  <ItemGroup><ProjectReference Include="../src/Spatial.Volumes/Spatial.Volumes.csproj" /></ItemGroup>
</Project>
'@ | Set-Content "$control/Control.csproj"
    @'
using var writer = new StreamWriter(args[0]);
new Discovery(writer).Run(true);
'@ | Set-Content "$control/Program.cs"
    foreach($project in @($control.FullName,$PSScriptRoot)){
        dotnet build $project -c Release
        if($LASTEXITCODE){throw "Cannot build $project"}
    }
    $info="$root/settings.txt"
    git rev-parse HEAD | Set-Content $info
    dotnet --info | Add-Content $info
    Get-CimInstance Win32_Processor | Select-Object Name | Out-String | Add-Content $info
    Get-ChildItem Env: | Where-Object {$_.Name -match '^(COMPlus_|DOTNET_)(Tiered|GC|ReadyToRun|Jit)'} |
        Select-Object Name,Value | Out-String | Add-Content $info
    foreach($run in 1..3){
        $order=if($run -eq 2){'current','original'}else{'original','current'}
        foreach($mode in $order){
            $file="$root/$mode-$run.csv"
            if($mode -eq 'original'){
                dotnet "$control/bin/Release/net11.0/Control.dll" $file
            }else{
                dotnet "$PSScriptRoot/bin/Release/net11.0/Spatial.Volumes.Sample.dll" measure $file
            }
            if($LASTEXITCODE){throw "Worker failed $mode $run"}
            Write-Host "Completed $file"
        }
    }
}finally{Pop-Location}
