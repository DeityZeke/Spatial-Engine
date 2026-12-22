param(
    [Parameter(Mandatory)][string]$Destination,
    [string]$Evidence,
    [switch]$SourceOnly
)
$ErrorActionPreference='Stop'
$clock=[Diagnostics.Stopwatch]::StartNew()
$contract=Get-Content "$PSScriptRoot/manifest.json" -Raw|ConvertFrom-Json
foreach($inputFile in $contract.integrity.psobject.Properties){
    if((Get-FileHash -LiteralPath "$PSScriptRoot/$($inputFile.Name)" -Algorithm SHA256).Hash -ne $inputFile.Value){throw "Integrity $($inputFile.Name)"}
}
if(Test-Path -LiteralPath $Destination){throw 'Choose a fresh directory'}
$root=(New-Item -ItemType Directory -Path $Destination).FullName
Add-Type -AssemblyName System.IO.Compression.FileSystem
[IO.Compression.ZipFile]::ExtractToDirectory("$PSScriptRoot/sources.zip",$root)
$files=Import-Csv "$PSScriptRoot/files.csv"
if((Get-ChildItem -LiteralPath $root -File -Recurse).Count -ne $files.Count){throw 'Archive member count'}
foreach($file in $files){
    $path=Join-Path $root $file.path
    if((Get-Item -LiteralPath $path).Length -ne $file.bytes -or (Get-FileHash -LiteralPath $path).Hash -ne $file.sha256){throw $file.path}
}
"PASS $($files.Count) files from $($contract.revision) in $($clock.Elapsed.TotalSeconds) s"
if($SourceOnly){return}
if(!$Evidence){$Evidence="$PSScriptRoot/../../docs/evidence"}
$Evidence=(Resolve-Path -LiteralPath $Evidence).Path

# Evidence stays openly readable at the original paths. Accept checkout CRLF or the LF Git blob.
$sha=[Security.Cryptography.SHA256]::Create()
foreach($f in Import-Csv "$PSScriptRoot/evidence.csv"){
    $source=Join-Path $Evidence $f.path
    $bytes=[IO.File]::ReadAllBytes($source)
    if([BitConverter]::ToString($sha.ComputeHash($bytes)).Replace('-','') -ne $f.sha256){
        $bytes=[Text.Encoding]::UTF8.GetBytes([Text.Encoding]::UTF8.GetString($bytes).Replace("`r`n","`n"))
        if([BitConverter]::ToString($sha.ComputeHash($bytes)).Replace('-','') -ne $f.sha256){throw "Evidence $($f.path)"}
    }
    $target=Join-Path "$root/docs/evidence" $f.path
    [void][IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($target))
    [IO.File]::WriteAllBytes($target,$bytes)
}
function Get-Footprint { (Get-ChildItem $root -File -Recurse|Measure-Object Length -Sum).Sum }
$peak=Get-Footprint
"Verified evidence in $($clock.Elapsed.TotalSeconds) s"
Push-Location $root
try{
    if((dotnet --version) -ne '11.0.101'){throw 'SDK mismatch'}
    foreach($item in $contract.hosts){
        $lab="experiments/Environmental.$($item.host)"
        $project=Get-Item "$lab/*.csproj"
        $params=@('-p:Configuration=Release','-p:ImportDirectoryBuildTargets=false','-p:ImportDirectoryPackagesProps=false')
        dotnet build $project.FullName @params > "$root/$($item.host).log"
        if($LASTEXITCODE){throw "Build $lab"}
        $csv="docs/evidence/$($item.id)"
        if(Test-Path "$lab/Verify.ps1"){
            powershell -ExecutionPolicy Bypass -NoProfile -File "$lab/Verify.ps1" $csv
            if($LASTEXITCODE){throw "Historical control $lab"}
        }
        if($item.witness){
            $run=(New-Item -ItemType Directory "results/$($item.id)").FullName
            $options=@($item.options)
            dotnet "$lab/bin/Release/net11.0/$($project.BaseName).dll" $run @options >> "$root/$($item.host).log"
            if($LASTEXITCODE){throw "Replay $lab"}
            $actual=[IO.File]::ReadAllText("$run/$($item.witness)").Replace("`r`n","`n")
            $expected=[IO.File]::ReadAllText("$root/$csv/$($item.reference)").Replace("`r`n","`n")
            if($actual -cne $expected){throw "Mismatch $($item.witness)"}
        }
        $peak=[Math]::Max([long]$peak,[long](Get-Footprint))
        "PASS $($item.id) $($item.host) $($item.witness)"
    }
    foreach($p in Get-ChildItem . -Filter *.csproj -Recurse){
        $json=dotnet msbuild $p.FullName @params -getItem:Compile,ProjectReference,Reference,PackageReference -getProperty:DirectoryBuildPropsPath
        if($LASTEXITCODE){throw $p.FullName}
        $meta=($json -join [Environment]::NewLine)|ConvertFrom-Json
        if($meta.Items.PackageReference.Count -or $meta.Items.Reference.Count -or $meta.Properties.DirectoryBuildPropsPath -ne "$root\Directory.Build.props"){throw 'undeclared dependency'}
        foreach($inputFile in @($meta.Items.Compile)+@($meta.Items.ProjectReference)){
            if(!$inputFile.FullPath.StartsWith("$root\") -or !(Test-Path -LiteralPath $inputFile.FullPath)){throw $inputFile.FullPath}
        }
    }
    $bad=Import-Csv docs/evidence/ef.3c/feedback.csv|Where-Object {$_.scene -eq 'thermal' -and $_.policy -eq 'Stale'}
    if([double]$bad.temperatureError -lt 10 -or $bad.exact -ne 'False'){throw 'missing stale feedback failure'}
    "PASS stale thermal feedback $($bad.temperatureError) K, sampled peak $peak B, total $($clock.Elapsed.TotalSeconds) s"
}finally{Pop-Location}
