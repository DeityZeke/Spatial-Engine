param([string]$Output='artifacts/twoE',[string]$Groups='core,travel,detail,terrain,air,smoke,transfer,mix,memory,check,reference',[int]$First=1,[int]$Last=0,
[string]$Godot='D:/Program Files/Godot_v4.7.2-stable_mono_win64/Godot_v4.7.2-stable_mono_win64_console.exe')
$ErrorActionPreference='Stop'
$dest=(New-Item -ItemType Directory -Force $Output).FullName
$env:DOTNET_TieredCompilation='0'
$env:DOTNET_TieredPGO='0'
$env:DOTNET_gcServer='0'
$env:DOTNET_gcConcurrent='1'
$env:DOTNET_EnableDiagnostics='1'
$revision=git rev-parse HEAD
if(!(Test-Path "$dest/machine.json")){
    @{source=$revision;cpu=(Get-CimInstance Win32_Processor|Select-Object Name,NumberOfLogicalProcessors)
    os=(Get-CimInstance Win32_OperatingSystem|Select-Object Caption,Version,TotalVisibleMemorySize)
    sdk=(dotnet --version);runtimes=@(dotnet --list-runtimes)
    flags=(Get-ChildItem Env:DOTNET_*|Where-Object Name -match 'Tiered|gcServer|Concurrent|Diagnostics'|Select-Object Name,Value)
    }|ConvertTo-Json -Depth 6|Set-Content "$dest/machine.json" -Encoding utf8
}
$matrix=@{
    core='2Abulk 2Aqueries 2Aedits 2Aconstruct'
    travel='2Arays 2Aindex'
    detail='1Gdistance 1Grays'
    terrain='1Bobjects 2Aterrain 2Aplay'
    air='1Benvironment 2Bboundary 2Bconsumers 2Bshelter 2Cwind'
    smoke='2Cexterior 2Dreview 2Dpublish'
    mix='2Dworkshop 2Dpaced 2Cjoint 2Csteady 2Asustained'
    memory='2Amemory 2Alifetime 2Aextent 1Gownership 2Cmemory 2Dmemory'
    check='1Gchecks 2Bproof 2Cproof 2Dproof 2Dsecondary 2Dprofile 2Dtail'
    extra='2Alocal'
    legacy='1Baccumulation 2Cextent'
    thermal='2Aenvironment'
    dense='2Edense 2Cpublication'
    ownership='2Eownership'
    objects='2Eobjects'
    options='2Eoptions'
}
foreach($group in $Groups.Split(',')){
    $count=switch($group){'memory'{2} 'ownership'{2} 'check'{1} 'reference'{1} 'visual'{2} 'player'{2} 'ordinary'{2} default{3}}
    if($Last){$count=$Last}
    $dir=(New-Item -ItemType Directory -Force "$dest/$group").FullName
    for($i=$First;$i -le $count;$i++){
        $name="$group$i"
        if(Test-Path "$dir/$name.log"){throw "Existing $name"}
        $exe='dotnet'
        $limit=4GB
        $arguments=switch($group){
            'transfer'{'examples/Spatial.Scaling.Sample/bin/Release/net11.0/Spatial.Scaling.Sample.dll';$dir;"transferTime$i"}
            'fire'{'examples/Spatial.Draft.Sample/bin/Release/net11.0/Spatial.Draft.Sample.dll';$dir;"price$i"}
            'reference'{'experiments/HeatRoom/Simulation/bin/Release/net11.0/HeatRoom.dll';$dir}
            'room'{"$PSScriptRoot/Room/bin/Release/net11.0/Probe.dll";$dir;$i}
            {$_ -in 'visual','ordinary','player'}{
                $exe=$Godot
                $limit=6GB
                '--path'
                if($group -eq 'player'){'experiments/HeatRoom/Player'}else{'tools/Spatial.Viewer'}
                if($i -eq 1){'--headless'}else{if($group -ne 'player'){'--resolution';'1440x930'};'--max-fps';'60';'--disable-vsync'}
                '--quit-after';'4000'
                switch($group){
                    'visual'{'res://ActivityLab.tscn';'--';"--consolidation-check=$dir"}
                    'ordinary'{'res://ConsolidationLab.tscn';'--';"--next-check=$dir"}
                    'player'{'--';"--replay=$dest/reference/replay.json.gz";"--verify=$dir"}
                }
            }
            default{
                if(!$matrix[$group]){throw "Unknown $group"}
                "$PSScriptRoot/Batch/bin/Release/net11.0/Batch.dll";$dir;$i;$matrix[$group].Split(' ')
            }
        }
        $line=($arguments|ForEach-Object {'"'+$_+'"'}) -join ' '
        $timer=[Diagnostics.Stopwatch]::StartNew()
        $proc=Start-Process -FilePath $exe -ArgumentList $line -WindowStyle Hidden -RedirectStandardOutput "$dir/$name.log" -RedirectStandardError "$dir/$name.err" -PassThru
        $null=$proc.Handle
        $peak=0L;$private=0L;$cpu=0.0;$state='ok'
        while(!$proc.WaitForExit(100)){
            $proc.Refresh()
            if(!$proc.HasExited){
                $peak=[Math]::Max($peak,$proc.PeakWorkingSet64)
                $private=[Math]::Max($private,$proc.PrivateMemorySize64)
                $cpu=$proc.TotalProcessorTime.TotalMilliseconds
                if($peak -gt $limit -or $private -gt $limit -or $timer.Elapsed.TotalSeconds -gt 360){
                    $state='limit';$proc.Kill();$proc.WaitForExit();break
                }
            }
        }
        if($state -eq 'ok' -and $proc.ExitCode -ne 0){$state='failed'}
        [pscustomobject]@{worker=$name;state=$state;exit=$proc.ExitCode;revision=$revision;peak=$peak;private=$private;cpuMs=$cpu;seconds=$timer.Elapsed.TotalSeconds;cmd="$exe $line"}|
            Export-Csv "$dest/launches.csv" -NoTypeInformation -Append -Encoding UTF8
        Write-Output "$name $state $($timer.Elapsed.TotalSeconds)"
        if($state -ne 'ok'){Get-Content "$dir/$name.err" -Tail 10;break}
    }
}
