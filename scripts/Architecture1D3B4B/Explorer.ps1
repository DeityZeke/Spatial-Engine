param([string]$Root='docs/evidence/architecture.1d.3b.4b')
$ErrorActionPreference='Stop'
$dir=(Resolve-Path $Root).Path
Add-Type -AssemblyName System.IO.Compression.FileSystem
$zip=[IO.Compression.ZipFile]::OpenRead("$dir/raw.zip")
$trace=@{}
try{
    foreach($id in 'Next','Fast','Six','Index'){
        $r=[IO.StreamReader]::new($zip.GetEntry("$id/frames.jsonl").Open())
        try{$trace[$id]=@($r.ReadToEnd().Trim().Split([char]10)|ForEach-Object{$_|ConvertFrom-Json})}finally{$r.Dispose()}
        if($trace[$id].Count -ne $trace.Next.Count){throw 'length'}
        for($i=0;$i -lt $trace.Next.Count;$i++){
            $row=$trace[$id][$i]
            $orig=$trace.Next[$i]
            foreach($key in 'name','step','add','drop','counts','risk','box'){
                if(($row.$key|ConvertTo-Json -Compress -Depth 6) -ne ($orig.$key|ConvertTo-Json -Compress -Depth 6)){throw "$key mismatch"}
            }
        }
    }
}finally{$zip.Dispose()}
$cases=@(Import-Csv "$dir/summary.csv"|Where-Object {$_.control -eq 'Next' -and $_.id -in 'Six','Index','Fast'}|Select-Object case,id,baseNs,ns,baseB,bytes,strict)
$source=Get-Content "$PSScriptRoot/Explorer.html" -Encoding UTF8 -Raw
$source=$source.Replace('/*CASES*/',($cases|ConvertTo-Json -Depth 5 -Compress)).Replace('/*DATA*/',($trace|ConvertTo-Json -Depth 12 -Compress))
[IO.File]::WriteAllText("$dir/index.html",$source)
"PASS $($trace.Next.Count) matched steps, $($cases.Count) measurements"
