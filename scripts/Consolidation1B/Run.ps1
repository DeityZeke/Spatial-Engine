param(
    [ValidateSet('Quick','Standard','Extended','Research','Historical','Visual','Core','All')][string]$Tier='Standard',
    [string]$Family='',[int]$First=1,[int]$Last=0,
    [string]$Output='artifacts/baseline',
    [string]$Godot='D:/Program Files/Godot_v4.7.2-stable_mono_win64/Godot_v4.7.2-stable_mono_win64_console.exe'
)
$ErrorActionPreference='Stop'
$dest=(New-Item -ItemType Directory -Force $Output).FullName
if(Get-ChildItem -LiteralPath $dest){throw "Choose a new output directory"}
$revision=git rev-parse HEAD
$env:DOTNET_TieredCompilation='0'
$env:DOTNET_TieredPGO='0'
$env:DOTNET_gcServer='0'
$env:DOTNET_gcConcurrent='1'
$env:DOTNET_EnableDiagnostics='1'
$groups=[ordered]@{
    Quick=@('verify')
    Standard=@('core','edits','objects','environment','exterior','terrain')
    Extended=@('transfer','fire','memory','retention','accumulation')
    Research=@('diagnostics')
    Historical=@('controls','transferChecks')
    Visual=@('visual')
}
$all=@($groups.Values|ForEach-Object {$_})
$selected=if($Family){if($Family -notin $all){throw $Family};$Family}
    elseif($Tier -eq 'All'){$all}elseif($Tier -eq 'Core'){'core','edits','objects','terrain','memory','retention'}else{$groups[$Tier]}
@{
    source=$revision;files=@(git status --short --untracked-files=no)
    cpu=(Get-CimInstance Win32_Processor|Select-Object Name,NumberOfCores,NumberOfLogicalProcessors)
    os=(Get-CimInstance Win32_OperatingSystem|Select-Object Caption,Version,TotalVisibleMemorySize)
    sdk=(dotnet --version);runtimes=@(dotnet --list-runtimes)
    flags=(Get-ChildItem Env:DOTNET_*|Where-Object Name -match 'Tiered|gcServer|Concurrent|Diagnostics'|Select-Object Name,Value)
    tier=$Tier;selected=$selected;first=$First;last=$Last
}|ConvertTo-Json -Depth 6|Set-Content "$dest/machine.json" -Encoding utf8
function Build-Project([string]$Path,[string]$Config='Release'){
    dotnet build $Path -c $Config --nologo -p:Optimize=true *> "$dest/build-$(Split-Path $Path -Leaf).txt"
    if($LASTEXITCODE){throw "Build $Path"}
}
Build-Project $PSScriptRoot
if(@($selected|Where-Object {$_ -in 'verify','transfer','fire','transferChecks','controls'}).Count){Build-Project 'SpatialLab.slnx'}
if('visual' -in $selected -or 'verify' -in $selected){Build-Project 'tools/Spatial.Viewer' 'Debug'}
$bench="$PSScriptRoot/bin/Release/net11.0/Spatial.Benchmarks.dll"
$scale='examples/Spatial.Scaling.Sample/bin/Release/net11.0/Spatial.Scaling.Sample.dll'
$draft='examples/Spatial.Draft.Sample/bin/Release/net11.0/Spatial.Draft.Sample.dll'
function Invoke-Bounded([string]$Name,[string]$Exe,[string[]]$Arguments,[int]$Seconds=360,[long]$Bytes=4GB){
    $line=($Arguments|ForEach-Object {'"'+$_+'"'}) -join ' '
    $watch=[Diagnostics.Stopwatch]::StartNew()
    $state='launched';$peak=0L
    Write-Output "BEGIN $Name"
    $p=Start-Process -FilePath $Exe -ArgumentList $line -PassThru -WindowStyle Hidden -RedirectStandardOutput "$dest/$Name.log" -RedirectStandardError "$dest/$Name.err"
    # Retain the native handle before the worker exits on Windows PowerShell.
    $null=$p.Handle
    while(!$p.WaitForExit(200)){
        $p.Refresh()
        if(!$p.HasExited){$peak=[Math]::Max([long]$peak,[long]$p.PeakWorkingSet64)}
        if($watch.Elapsed.TotalSeconds -gt $Seconds -or $peak -gt $Bytes){
            $state='exceeded cap';if(!$p.HasExited){$p.Kill()};$p.WaitForExit();break
        }
    }
    $p.WaitForExit()
    if($state -eq 'launched'){$state=if($p.ExitCode -eq 0){'ok'}else{'failed'}}
    if($Name -like 'visual*'){
        $mode=if($Name -eq 'visual1'){'headless'}else{'rendered'}
        $log=Get-Content "$dest/$Name.log","$dest/$Name.err" -Raw
        if(($log -join ' ') -notmatch "FIRE PASS $mode" -or ($log -join ' ') -match 'ERROR|Exception'){$state='failed'}
    }
    [pscustomobject]@{worker=$Name;state=$state;exit=$p.ExitCode;revision=$revision;peak=$peak;seconds=$watch.Elapsed.TotalSeconds;cmd="$Exe $line"}|
        Export-Csv "$dest/launches.csv" -NoTypeInformation -Append -Encoding UTF8
    Write-Output "END $Name $state $($watch.Elapsed.TotalSeconds)"
    if($state -ne 'ok'){Get-Content "$dest/$Name.err" -Tail 8;throw "Stopped $Name, retain this directory"}
}
foreach($id in $selected){
    if($id -eq 'verify'){
        Build-Project 'examples/Spatial.Fire.Sample'
        dotnet tests/Spatial.Tests/bin/Release/net11.0/Spatial.Tests.dll *> "$dest/tests.log"
        if($LASTEXITCODE){throw 'Correctness regression'}
        & "$PSScriptRoot/../Consolidation1A/Clients.ps1" -Output $dest
        continue
    }
    $n=switch($id){'memory'{2} 'retention'{2} 'diagnostics'{1} 'visual'{2} 'controls'{1} 'transferChecks'{1} default{3}}
    if($Last){$n=$Last}
    for($i=$First;$i -le $n;$i++){
        $name="$id$i"
        switch($id){
            'transfer'{Invoke-Bounded $name dotnet @($scale,$dest,"transferTime$i")}
            'fire'{Invoke-Bounded $name dotnet @($draft,$dest,"price$i")}
            'controls'{Invoke-Bounded $name dotnet @($draft,$dest,'controls')}
            'transferChecks'{Invoke-Bounded $name dotnet @($scale,$dest,'transferChecks')}
            'visual'{
                $flags=if($i -eq 1){'--headless'}else{'--resolution','1440x930','--disable-vsync','--max-fps','60'}
                Invoke-Bounded $name $Godot (@('--path','tools/Spatial.Viewer')+@($flags)+@('--quit-after','4000','--','--smoke','--fire',"--fire-check=$dest")) 360 6GB
            }
            default{
                $limit=if($id -eq 'accumulation'){720}else{360}
                Invoke-Bounded $name dotnet @($bench,$id,$i,"$dest/$name.jsonl") $limit
            }
        }
    }
}
