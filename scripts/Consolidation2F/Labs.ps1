param([string]$Output='artifacts/2F-labs',[string]$Historical,
    [string]$Godot='D:/Program Files/Godot_v4.7.2-stable_mono_win64/Godot_v4.7.2-stable_mono_win64_console.exe',
    [string[]]$Lanes=@('player','home','capture','ordinary'))
$ErrorActionPreference='Stop'
$dest=(New-Item -ItemType Directory -Force $Output).FullName
foreach($lane in $Lanes){
    foreach($mode in 'headless','rendered'){
        if($lane -eq 'capture' -and $mode -eq 'headless'){continue}
        $dir=(New-Item -ItemType Directory -Force "$dest/$lane/$mode").FullName
        $project=if($lane -eq 'player'){
            if(!$Historical -or (git -C $Historical rev-parse HEAD) -ne 'd7bc404f03fe2ab70ea648975b10c2de193648b5'){throw 'Pass the base checkout'}
            "$Historical/experiments/HeatRoom/Player"
        }else{(Resolve-Path tools/Spatial.Viewer).Path}
        $arguments=@('--path',$project)
        if($mode -eq 'headless'){$arguments+='--headless'}else{$arguments+=@('--max-fps','60','--disable-vsync')}
        $arguments+=switch($lane){
            'player'{'--';"--verify=$dir"}
            'home'{'--';'--verify'}
            'capture'{'--';"--capture=$dir/home.png"}
            'ordinary'{'res://ConsolidationLab.tscn';'--';"--next-check=$dir"}
            default{throw $lane}
        }
        $line=($arguments|ForEach-Object {'"'+$_+'"'}) -join ' '
        $timer=[Diagnostics.Stopwatch]::StartNew()
        $p=Start-Process -FilePath $Godot -ArgumentList $line -WindowStyle Hidden -RedirectStandardOutput "$dir/stdout.log" -RedirectStandardError "$dir/stderr.log" -PassThru
        $null=$p.Handle
        if(!$p.WaitForExit(90000)){$p.Kill();throw $dir}
        "$lane $mode $($p.ExitCode) $($timer.Elapsed.TotalSeconds)"|Tee-Object -FilePath "$dest/labs.log" -Append
        $marker=switch($lane){'player'{'261 frames'} 'home'{'VIEWER PASS'} 'capture'{'Captured viewer'} 'ordinary'{'NEXT PASS'}}
        if(!(Select-String -SimpleMatch $marker "$dir/stdout.log")){throw "Missing $marker"}
        if($p.ExitCode -or (Select-String 'ERROR:' "$dir/stderr.log")){throw $dir}
    }
    if($lane -eq 'ordinary'){
        foreach($mode in 'headless','rendered'){
            if((Get-FileHash "$dest/$lane/$mode/$mode.json").Hash -ne (Get-FileHash "docs/evidence/consolidation.2e/ordinary/$mode.json").Hash){throw "Changed $mode state"}
        }
    }
}
