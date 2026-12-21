param([Parameter(Mandatory)][string]$Destination)
$ErrorActionPreference='Stop'
Set-Location "$PSScriptRoot/../.."
$revision='ad49eb113a04323e847caf0ce1427b976e66d77f'
$paths=@('Directory.Build.props','global.json','.gitattributes','eng','src','examples','tests','experiments','benchmarks','scripts','fixtures',
    'tools/Spatial.Viewer/Sandbox*.cs','docs/evidence/ed.0/hourly.csv','docs/evidence/ed.1a/baseline.csv','docs/evidence/ed.1b.1/summary.csv',
    'docs/evidence/ed.1b.2/base/extended.jsonl','docs/evidence/ed.1b.2/base/summary.csv','docs/evidence/ed.1b.2/mixed/ledgers.jsonl',
    'docs/evidence/ed.1b.2/mixed/summary.csv',':!experiments/HeatRoom/Results')
$dest=(New-Item -ItemType Directory $Destination).FullName
git archive --format=zip -9 --output "$dest/sources.zip" $revision -- @paths
if($LASTEXITCODE){throw 'archive'}
git ls-tree -r -l $revision docs experiments/HeatRoom/Results |Where-Object {$_ -match 'docs/evidence/|docs/[^/]+\.md$|experiments/HeatRoom/Results/'} |Set-Content "$dest/index.txt" -Encoding UTF8
if($LASTEXITCODE){throw 'tree'}
# Directives from the actual build files are authoritative for conditional and linked inputs.
Add-Type -AssemblyName System.IO.Compression.FileSystem
$zip=[IO.Compression.ZipFile]::OpenRead("$dest/sources.zip")
try{
    $hash=[Security.Cryptography.SHA256]::Create()
    $files=foreach($item in $zip.Entries){
        if(!$item.Name){continue}
        $stream=$item.Open()
        try{$hex=[BitConverter]::ToString($hash.ComputeHash($stream)).Replace('-','')}finally{$stream.Dispose()}
        [pscustomobject]@{path=$item.FullName;bytes=$item.Length;sha256=$hex}
    }
    $files|Export-Csv "$dest/files.csv" -NoTypeInformation
    $projects=foreach($item in $zip.Entries|Where-Object FullName -like '*.csproj'){
        $rd=[IO.StreamReader]::new($item.Open())
        try{[xml]$xml=$rd.ReadToEnd()}finally{$rd.Dispose()}
        $refs=@($xml.SelectNodes('//ProjectReference|//Reference|//Compile[@Include]|//PackageReference')|ForEach-Object {
            "$($_.LocalName) $($_.Include) $($_.HintPath) $($_.Condition)".TrimEnd()
        })
        [ordered]@{path=$item.FullName;inputs=$refs;build="dotnet build $($item.FullName) -c Release"}
    }
    $ids=foreach($id in 'c5a0135','4c537e6','ab5119e','85f03d4','2d58586','ad49eb1'){git rev-parse $id}
    [ordered]@{revision=$revision;history=$ids;environment='Windows x64, SDK 11.0.101, net11.0 Release';bytes=(Get-Item "$dest/sources.zip").Length
        expanded=($files|Measure-Object bytes -Sum).Sum;files=$files.Count;bundle=(Get-FileHash "$dest/sources.zip").Hash
        generated=(Get-FileHash "$PSScriptRoot/generated/Section.g.cs.txt").Hash;projects=$projects}|ConvertTo-Json -Depth 6|Set-Content "$dest/manifest.json" -Encoding UTF8
}finally{$zip.Dispose()}
# Index is only a locator for retained reports, never needed by the solver.
$inputFile=[IO.File]::OpenRead("$dest/index.txt")
$compressed=[IO.Compression.GZipStream]::new([IO.File]::Create("$dest/evidence.txt.gz"),[IO.Compression.CompressionLevel]::Optimal)
try{$inputFile.CopyTo($compressed)}finally{$compressed.Dispose();$inputFile.Dispose()}
