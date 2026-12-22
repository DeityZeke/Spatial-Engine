param([string]$Output='archive/Foundation')
Set-Location "$PSScriptRoot/../.."
$ErrorActionPreference='Stop'
$rev='af6ce696b8f9512165c5a58599c152ea21932bfc'
$hosts=@('Foundation','Rooms','Coupling','Convergence','Pressure','Hierarchy','Features','Observations','Transit','Condensation','Grouping','ThroughFlow','MovementReuse')
$paths=@('global.json','Directory.Build.props','fixtures/Downstream/WindScene.cs','experiments/HeatRoom/Simulation/Room.cs','experiments/HeatRoom/Simulation/Flow.cs','src/Shared/CellRayStepper.cs','src/Spatial.Wind/HorizontalShelter.cs')
foreach($name in 'Core.Next','Core','Flow','Carrier'){
    $paths+="src/Spatial.$name/Spatial.$name.csproj","src/Spatial.$name/*.cs"
}
$paths+=@($hosts|ForEach-Object {"experiments/Environmental.$_"})
$dest=(New-Item -ItemType Directory $Output).FullName
git archive --format=zip -9 -o "$dest/sources.zip" $rev -- $paths
if($LASTEXITCODE){throw 'capture'}
Add-Type -AssemblyName System.IO.Compression.FileSystem
$zip=[IO.Compression.ZipFile]::OpenRead("$dest/sources.zip")
try{
    $sha=[Security.Cryptography.SHA256]::Create()
    $files=foreach($entry in $zip.Entries){
        if(!$entry.Name){continue}
        $stream=$entry.Open()
        try{$digest=[BitConverter]::ToString($sha.ComputeHash($stream)).Replace('-','')}finally{$stream.Dispose()}
        [pscustomobject]@{path=$entry.FullName;bytes=$entry.Length;sha256=$digest;restore=$entry.FullName.StartsWith('experiments/Environmental.')}
    }
    $files|Export-Csv "$dest/files.csv" -NoTypeInformation -Encoding ascii
    "Files $($files.Count), retired $(($files|Where-Object restore).Count), bytes $(($files|Measure-Object bytes -Sum).Sum), ZIP $((Get-Item "$dest/sources.zip").Length)"
}finally{$zip.Dispose()}

$ids='0','1','2a','2b','2c','2d','2e','2f','2g','2h','3a','3b','3c'
$stages='check','check','check','check','check','probe','diagnostics','audit 0','persistence','pipe','graph','',''
$witness='bridge','checks','outcomes','exchange','trace','geometry','knots','accuracy','bridge','pipe','topology','arrival','feedback'
$units=for($i=0;$i -lt $hosts.Count;$i++){
    $relative=if($i -eq 0){'reference/'}else{''}
    [ordered]@{id="ef.$($ids[$i])";host=$hosts[$i];options=@($stages[$i].Split(' ')|Where-Object {$_})
        witness="$($witness[$i]).csv";reference="$relative$($witness[$i]).csv";report="docs/EF.$($ids[$i].ToUpperInvariant()).md"}
}
$paths=$units|ForEach-Object {"docs/evidence/$($_.id)"}
$temp=Join-Path ([IO.Path]::GetTempPath()) ("EF-data-"+[guid]::NewGuid()+".zip")
git archive -o $temp $rev -- $paths
if($LASTEXITCODE){throw 'evidence'}
$zip=[IO.Compression.ZipFile]::OpenRead($temp)
try{
    $evidence=foreach($entry in $zip.Entries){
        if($entry.Name -notmatch '\.(csv|txt|html)$'){continue}
        $stream=$entry.Open()
        try{$digest=[BitConverter]::ToString($sha.ComputeHash($stream)).Replace('-','')}finally{$stream.Dispose()}
        [pscustomobject]@{path=$entry.FullName.Substring(14);bytes=$entry.Length;sha256=$digest}
    }
    $evidence|Export-Csv "$dest/evidence.csv" -NoTypeInformation -Encoding ascii
}finally{$zip.Dispose();Remove-Item -LiteralPath $temp}
foreach($file in 'files.csv','evidence.csv'){
    $path="$dest/$file"
    [IO.File]::WriteAllText($path,[IO.File]::ReadAllText($path).Replace([string][char]13,''),[Text.Encoding]::ASCII)
}
$integrity=[ordered]@{}
foreach($name in 'sources.zip','files.csv','evidence.csv'){$integrity[$name]=(Get-FileHash "$dest/$name").Hash}
[ordered]@{id='SpatialLab.EF.0-3C';revision=$rev;integrity=$integrity;hosts=$units
    prerequisites='Windows PowerShell 5.1, .NET SDK 11.0.101, net11.0 Release, repository EF CSV, HTML and TXT evidence. No third-party packages.'
    build='dotnet build experiments/Environmental.<host> -c Release. SDK generates standard assembly metadata and global usings.'
    verification='Recover.ps1 -Destination <fresh path>. See README.md for controls, caveats, provenance, dependencies and rollback.'
    expected='All witness CSV contents match retained reference after normalizing line endings. EF.3C thermal stale error exceeds 10 K.'
    ownership='Original SpatialLab lab sources. No independent license grant. Restore only files.csv rows marked True.'
}|ConvertTo-Json -Depth 6|Set-Content "$dest/manifest.json" -Encoding ascii
