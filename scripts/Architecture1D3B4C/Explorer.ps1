param([string]$Root='docs/evidence/architecture.1d.3b.4c')
$ErrorActionPreference='Stop'
$dir=(Resolve-Path $Root).Path
Add-Type -AssemblyName System.IO.Compression.FileSystem
$zip=[IO.Compression.ZipFile]::OpenRead("$dir/raw.zip")
$trace=[ordered]@{}
try{
    foreach($id in 'Next','S64Six','Set','Count','Key','Mask','Policy'){
        $r=[IO.StreamReader]::new($zip.GetEntry("capture/$id/frames.jsonl").Open())
        try{$trace[$id]=@($r.ReadToEnd().Trim().Split([char]10)|ForEach-Object{$_|ConvertFrom-Json})}finally{$r.Dispose()}
        if($trace[$id].Count -ne $trace.Next.Count){throw 'length'}
        for($i=0;$i -lt $trace.Next.Count;$i++){
            $row=$trace[$id][$i]
            $orig=$trace.Next[$i]
            $fields='name','step','cells','counts','history','revision'
            if($id -ne 'Policy'){$fields+='runs'}
            foreach($key in $fields){
                if(($row.$key|ConvertTo-Json -Compress -Depth 6) -ne ($orig.$key|ConvertTo-Json -Compress -Depth 6)){throw "$key mismatch $id"}
            }
            if($row.runs[-1].proof -ne $orig.runs[-1].proof -or $row.runs[-1].x -ne $orig.runs[-1].x){throw 'geometric'}
        }
    }
}finally{$zip.Dispose()}
$cases=@(Import-Csv "$dir/summary.csv"|Where-Object {$_.control -eq 'S64Six' -and $_.case -in 'publish/shared/4096/0','publish/isolated/4096/0','publish/packed/4096/0','rays/late/32/0','rays/near/32/0','demand/mixed/4096/10'}|Select-Object case,id,baseNs,ns,baseB,bytes,strict)
$source=Get-Content "$PSScriptRoot/Explorer.html" -Encoding UTF8 -Raw
$source=$source.Replace('/*CASES*/',($cases|ConvertTo-Json -Depth 5 -Compress)).Replace('/*DATA*/',($trace|ConvertTo-Json -Depth 12 -Compress))
[IO.File]::WriteAllText("$dir/index.html",$source)
"PASS $($trace.Next.Count) frames, $($cases.Count) measurements"
