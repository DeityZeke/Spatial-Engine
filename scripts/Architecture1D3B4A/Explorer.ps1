param([string]$Root='docs/evidence/architecture.1d.3b.4a')
$ErrorActionPreference='Stop'
Set-Location "$PSScriptRoot/../.."
$base=(Resolve-Path $Root).Path
Add-Type -AssemblyName System.IO.Compression.FileSystem
$zip=[IO.Compression.ZipFile]::OpenRead("$base/raw.zip")
function Rows($path){
    $reader=[IO.StreamReader]::new($zip.GetEntry($path).Open())
    try{$reader.ReadToEnd()|ConvertFrom-Csv}finally{$reader.Dispose()}
}
try{
    $summary=Import-Csv "$base/summary.csv"
    $workers=Rows 'workers.csv'
    $data=@{}
    foreach($id in 'Next','S64','S256'){
        $edits=@(Rows "$id/edits.csv")
        $held=@(Rows "$id/held.csv"|Where-Object step -eq 64)
        $shape=@(Rows "$id/shapes.csv"|Where-Object {$_.mode -eq 'Direct' -and $_.action -eq 'change'})
        $times=foreach($line in $summary|Where-Object id -eq $(if($id -eq 'Next'){'S64'}else{$id})){
            $c=$line.case
            $pin=$workers|Where-Object {$_.worker -eq 'pinned' -and $_.case -eq $c -and $_.id -eq $id}
            $main=if($id -eq 'Next'){$line.nextNs}else{$line.ns}
            $bytes=if($id -eq 'Next'){$line.baseBytes}else{$line.bytes}
            $status=if($id -eq 'Next'){'control'}else{$line.class}
            [ordered]@{k=$c;t=[Math]::Round([double]$main,2);p=[Math]::Round([double]$pin.ns,2);b=[Math]::Round([double]$bytes);status=$status}
        }
        if($times.Count -ne 93 -or $held.Count -ne 8 -or $edits.Count -ne 78){throw $id}
        $data[$id]=@{e=$edits;h=$held;s=$shape;t=$times}
    }
    $json=$data|ConvertTo-Json -Depth 6 -Compress
    if($json -match '(?i)</script'){throw 'data'}
    $template=[IO.File]::ReadAllText("$PSScriptRoot/Explorer.html")
    [IO.File]::WriteAllText("$base/index.html",$template.Replace('/*DATA*/',$json))
}finally{$zip.Dispose()}
