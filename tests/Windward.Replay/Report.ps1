param([string]$Root='artifacts/pwed0a',[string]$Dest='docs/evidence/pwed.0a')
$ErrorActionPreference='Stop'
$null=New-Item -ItemType Directory -Force $Dest
$records=foreach($build in 'before','after'){
    $dir=Join-Path $Root $build
    $raw=foreach($name in 'minute1','minute2','minute3','base60','base0','metrics60','metrics0','wind60','wind0','heat60','heat0'){
        if($build -eq 'before' -and $name -match '^wind|^heat'){continue}
        $log=Get-Content "$dir/$name.log"
        if($log[-1] -notmatch 'PASS'){throw "$build $name"}
        "----- $name -----"
        $log
    }
    $raw | Set-Content "$Dest/$build.txt" -Encoding UTF8
    foreach($line in $raw){
        if($line -match '^----- (\w+) -----'){
            $mode=$Matches[1]
            $over=0
        }
        if($line -match '^EVENT .*frameMs=([\d.]+)' -and [double]$Matches[1] -gt 50){$over++}
        if($line -notmatch '^FRAME (\w+) '){continue}
        $fields=[ordered]@{build=$build;mode=$mode;case=$Matches[1]}
        foreach($token in $line.Split(' ')){
            if($token -match '^(\w+)=(.*)$'){$fields[$Matches[1]]=$Matches[2]}
        }
        if($build -eq 'before'){
            if($mode.StartsWith('minute')){$fields.slow50=$over}
            elseif([double]$fields.max -lt 50){$fields.slow50=0}
            elseif([int]$fields.slow25 -eq 1){$fields.slow50=1}
            else{$fields.slow50='unknown'}
        }
        [pscustomobject]$fields
    }
}
# Use the candidate header, which includes new counters. Blank denotes unavailable.
$columns=($records|Where-Object build -eq after|Select-Object -First 1).PSObject.Properties.Name
$records|Select-Object -Property $columns|Export-Csv "$Dest/frames.csv" -Encoding UTF8 -NoTypeInformation
