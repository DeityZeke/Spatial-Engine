param([Parameter(Mandatory)][string]$Destination,[switch]$Verify,[switch]$Resume)
$ErrorActionPreference='Stop'
$meta=Get-Content -Raw "$PSScriptRoot/manifest.json"|ConvertFrom-Json
if((Get-FileHash "$PSScriptRoot/sources.zip").Hash -ne $meta.bundle){throw 'bundle hash'}
if(!$Resume){
    $root=(New-Item -ItemType Directory $Destination).FullName
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    [IO.Compression.ZipFile]::ExtractToDirectory("$PSScriptRoot/sources.zip",$root)
}else{$root=(Resolve-Path $Destination).Path}
Set-Location -LiteralPath $root
foreach($r in Import-Csv "$PSScriptRoot/files.csv"){
    if((Get-FileHash -LiteralPath $r.path).Hash -ne $r.sha256){throw $r.path}
}
"PASS $($meta.files) archived file hashes"
if(!$Verify){return}
$env:DOTNET_GCHeapHardLimit='80000000'
$env:ED1_OUT="$root/output"
$null=New-Item -ItemType Directory -Force output
function Invoke-ArchiveTest($name,[string[]]$arguments){
    $clock=[Diagnostics.Stopwatch]::StartNew()
    dotnet @arguments *> "output/$name.log"
    if($LASTEXITCODE){Get-Content "output/$name.log" -Tail 8;throw $name}
    "PASS $name $($clock.Elapsed.TotalSeconds) s"
}
$projects=$meta.projects|Where-Object {$_.path -match '^(src/|experiments/Environmental\.|experiments/HeatRoom/|tests/Spatial.Tests/|benchmarks/Spatial.Benchmarks/)'}
@('<Solution>';foreach($p in $projects){if($p.path -like '*/Control/Control.csproj'){'<Folder Name="/'+$p.path.Split('/')[1]+'/"><Project Path="'+$p.path+'" /></Folder>'}else{'<Project Path="'+$p.path+'" />'}};'</Solution>')|Set-Content Frozen.slnx -Encoding ASCII
Invoke-ArchiveTest build @('build','Frozen.slnx','-c','Release','-m:4')
"Built $($projects.Count) projects"
$bin='bin/Release/net11.0'
$t='experiments/Environmental.Transport'
if((Get-FileHash "$t/obj/Release/net11.0/Section.g.cs").Hash -ne $meta.generated){throw 'generator'}
"PASS generated $($meta.generated)"
foreach($route in 'Wind','Thermal','Smoke','Flow','Carrier'){
    $libs=if($route -eq 'Carrier'){'Spatial.Carrier'}else{"Spatial.Core,Spatial.$route"}
    Invoke-ArchiveTest "build-$route" @('build','examples/Modules.Sample','-c','Release',"-p:Route=$route",'-o',"output/$route")
    Invoke-ArchiveTest $route @("output/$route/Client.$route.dll",$libs)
    Get-Content "output/$route.log" -First 1
}
foreach($lane in 'dry','water','readers'){Invoke-ArchiveTest $lane @("experiments/Environmental.Island/$bin/Island.dll",$lane)}
Invoke-ArchiveTest vertical @("experiments/Environmental.VerticalMomentum/$bin/Vertical.dll",'test')
Invoke-ArchiveTest mixing @("experiments/Environmental.Mixing/$bin/Mixing.dll",'control')
Invoke-ArchiveTest operators @("experiments/Environmental.Mixing/$bin/Mixing.dll",'test')
Invoke-ArchiveTest manufactured @("$t/$bin/Transport.dll",'test','output')
Invoke-ArchiveTest transport @("$t/$bin/Transport.dll",'control','output')
Invoke-ArchiveTest original @("experiments/Environmental.IslandFidelity/Control/$bin/Control.dll")
$baseline=Import-Csv docs/evidence/ed.1a/baseline.csv
if($baseline.Count -ne 73 -or (Compare-Object $baseline (Import-Csv output/original.log) -Property hour,state)){throw 'fingerprints'}
"PASS 73 frozen island fingerprints"
Invoke-ArchiveTest scalar @("experiments/Environmental.IslandFidelity/$bin/Fidelity.dll",'scalar')
