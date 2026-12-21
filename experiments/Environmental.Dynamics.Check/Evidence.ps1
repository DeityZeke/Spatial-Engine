param([string]$Run='artifacts/ed13b/current',[string]$Base='artifacts/ed13b/baseline')
$ErrorActionPreference='Stop'
Set-Location "$PSScriptRoot/../.."
$manifest=Import-Csv archive/Environmental/files.csv
$normalized=0
foreach($f in $manifest) {
    if ((Get-FileHash -LiteralPath "$Base/$($f.path)").Hash -ne $f.sha256) {
        # Git archives store LF while some original working files have CRLF.
        $bytes=[IO.File]::ReadAllBytes((Resolve-Path "$Base/$($f.path)"))
        $encoding=[Text.Encoding]::GetEncoding(28591)
        $lf=$encoding.GetBytes($encoding.GetString($bytes).Replace("`r`n","`n"))
        $hash=[Security.Cryptography.SHA256]::Create()
        try {if([BitConverter]::ToString($hash.ComputeHash($lf)).Replace('-','') -ne $f.sha256){throw $f.path}}
        finally {$hash.Dispose()}
        $normalized++
    }
}
"archive/recovered equal files $($manifest.Count) including $normalized after EOL normalization"
foreach ($file in 'manufactured.csv','results.csv','planes.csv','tracks.csv','regions.csv','restricted.csv','ledgers.jsonl') {
    $before=[IO.File]::ReadAllLines((Resolve-Path "docs/evidence/ed.1b.3/$file"))
    $after=[IO.File]::ReadAllLines((Resolve-Path "$Run/$file"))
    if($before.Length -ne $after.Length){throw "$file length"}
    $ignore=switch($file){'manufactured.csv'{25;26} 'results.csv'{32}}
    for($j=0;$j -lt $after.Length;$j++){
        $x=$before[$j]
        $y=$after[$j]
        if([string]::Equals($x,$y,[StringComparison]::Ordinal)){continue}
        if($ignore){
            $u=$x.Split(','); $v=$y.Split(',')
            foreach($k in $ignore){$u[$k]=$v[$k]=''}
            $x=$u -join ','; $y=$v -join ','
        }
        if($file -eq 'ledgers.jsonl'){
            $pattern=',"(?:Frequency|[A-Za-z]+Ticks)":\d+'
            $x=$x -creplace $pattern,''; $y=$y -creplace $pattern,''
        }
        if(![string]::Equals($x,$y,[StringComparison]::Ordinal)){throw "$file row $j differs"}
    }
    "$file identical $($after.Length) lines including headers if present. Exclusions (zero based) $ignore $(if($file -eq 'ledgers.jsonl'){'ticks and frequency'})"
}
