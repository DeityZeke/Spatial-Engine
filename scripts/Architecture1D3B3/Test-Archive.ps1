param([string]$Output='artifacts/b3/faults')
$ErrorActionPreference='Stop'
Set-Location "$PSScriptRoot/../.."
$out=(New-Item -ItemType Directory $Output).FullName
$package="$out/Foundation"
Copy-Item archive/Foundation $package -Recurse
& "$package/Recover.ps1" -Destination "$out/clean" -SourceOnly
# Compare a restore-only tree to the immutable original without touching the checkout.
$files=Import-Csv "$package/files.csv"|Where-Object restore -eq True
$paths=$files.path|ForEach-Object {($_ -split '/')[1]}|Sort-Object -Unique|ForEach-Object {"experiments/$_"}
git archive -o "$out/old.zip" af6ce69 -- $paths
if($LASTEXITCODE){throw 'reference export'}
[IO.Compression.ZipFile]::ExtractToDirectory("$out/old.zip","$out/old")
if((Get-ChildItem "$out/old" -File -Recurse).Count -ne $files.Count){throw 'missing file'}
foreach($file in $files){
    $target="$out/restored/$($file.path)"
    [void][IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($target))
    Copy-Item -LiteralPath "$out/clean/$($file.path)" -Destination $target
    if((Get-FileHash "$out/old/$($file.path)").Hash -ne (Get-FileHash $target).Hash){throw $target}
}
"PASS rollback of $($files.Count) original paths, byte exact"
foreach($problem in 'missing','corrupt'){
    if($problem -eq 'missing'){Rename-Item -LiteralPath "$package/sources.zip" -NewName 'held.zip'}
    else{
        Rename-Item -LiteralPath "$package/held.zip" -NewName 'sources.zip'
        [IO.File]::AppendAllText("$package/sources.zip",'fault')
    }
    $rejected=$false
    try{& "$package/Recover.ps1" -Destination "$out/$problem" -SourceOnly}
    catch{if($_.Exception.Message -notmatch 'sources.zip'){throw};$rejected=$true}
    if(!$rejected -or (Test-Path "$out/$problem")){throw 'fault accepted'}
    "PASS $problem input rejected before extraction"
}
