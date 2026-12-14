param([string]$Output="artifacts/sandbox.1b-m")
$ErrorActionPreference='Stop'
if (Get-ChildItem Env: | Where-Object Name -Match '^(DOTNET|COMPlus)_(Tiered|GCHeapHardLimit)') { throw 'Clear runtime overrides' }
$dir=(New-Item -ItemType Directory -Force "$Output/workers").FullName
$hostInfo=Get-CimInstance Win32_OperatingSystem
$free=$hostInfo.FreePhysicalMemory*1024
$cpu=Get-CimInstance Win32_Processor | Select-Object -First 1
$proof=@{}
$envPath="$Output/environment.json"
if(Test-Path $envPath){throw 'Use an empty output location'}
[pscustomobject]@{CPU=$cpu.Name;OS=$hostInfo.Version;Available=$free;Total=$hostInfo.TotalVisibleMemorySize*1024
    SDK=(dotnet --version);Revision=(git rev-parse HEAD);Started=(Get-Date -Format o)}|ConvertTo-Json|Set-Content $envPath -Encoding UTF8

function Invoke-StorageWorker($job,$profile,$fixture,$round){
    $name="$job-$fixture-$profile-$round"
    $path="$dir/$name.json"
    if(Test-Path $path){throw "Existing worker $name"}
    $available=(Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory*1024
    if ($available -lt 8GB){throw 'Below 8 GiB free'}
    $psi=[Diagnostics.ProcessStartInfo]::new()
    $psi.FileName='dotnet'
    $psi.CreateNoWindow=$true
    $psi.UseShellExecute=$false
    $psi.RedirectStandardError=$true
    $psi.Arguments="benchmarks/Spatial.Benchmarks/bin/Release/net11.0/Spatial.Benchmarks.dll sandbox.1b-m $job $profile $fixture $round "+'"'+$path+'"'
    if($job -eq 'memory'){$psi.EnvironmentVariables['DOTNET_GCHeapHardLimit']='0xC0000000'}
    $process=[Diagnostics.Process]::Start($psi)
    $errorText=$process.StandardError.ReadToEndAsync()
    $peak=0
    while(!$process.WaitForExit(500)){
        $process.Refresh()
        $peak=[math]::Max([long]$peak,$process.PrivateMemorySize64)
        if($peak -gt 4GB -or ($job -eq 'memory' -and (Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory -lt 6MB)){
            if(!$process.HasExited){$process.Kill()}
            throw "Capacity guard $name"
        }
    }
    $process.WaitForExit()
    if($process.ExitCode){$errorText.Result|Set-Content "$dir/$name.error.txt";throw "Failed $name"}
    $worker=Get-Content $path -Raw -Encoding UTF8|ConvertFrom-Json
    $s=$worker.Settings
    $r=$worker.Results
    $hash=if($profile -eq 'legacy'){'low-byte'}else{'Hash256'}
    if($s.Job -ne $job -or $s.Input -ne $fixture -or $s.Profile -ne $profile -or $s.Round -ne $round -or
        $s.Seed -ne 71623 -or $s.Hash -ne $hash -or $s.Partitions -ne 256 -or $s.Tiered -ne 'default' -or
        $s.Pgo -ne 'default' -or $s.ProcessId -ne $process.Id){throw "Settings mismatch $name"}
    if($job -eq 'memory'){
        $history=($fixture -in 'r819200','terrain' -and $profile -ne 'adaptive')
        if($s.HeapLimit -ne 3GB -or $r.Shape.Locations -ne $r.Storage.Records -or !$r.Shape.Checksum -or
            ($history -and $r.Retention.Checks -ne 576) -or $r.Frozen.GC.LiveBytes -le $r.Baseline.GC.LiveBytes -or
            ($profile -eq 'adaptive') -ne ($null -eq $r.Current)){throw "Ownership mismatch $name"}
        $key=$r.Shape|ConvertTo-Json -Compress
    }else{
        if($r.Operations -ne 4096 -or $r.Passes.Count -ne 45 -or $r.Before.Entries -ne (100+[int]$fixture) -or
            $r.Revision -ne 184329 -or $r.Work.group.Payloads -ne 1){throw "Edit mismatch $name"}
        $key=$r.Occupied
    }
    if($proof.ContainsKey($fixture) -and $proof[$fixture] -ne $key){throw "Parity mismatch $name"}
    $proof[$fixture]=$key
    $process.Dispose()
    [pscustomobject]@{Name=$name;FreeBefore=$available;SampledPrivatePeak=$peak}|Export-Csv "$Output/resources.csv" -Append -NoTypeInformation
    Write-Output "PASS $name"
}

$profiles='compact','legacy','mixed'
foreach($rep in 1..3){
    foreach($level in 64,1024,8192){
        foreach($i in 0..2){Invoke-StorageWorker edit $profiles[($i+$rep-1)%3] "$level" $rep}
    }
}
$cases='r8192','r81920','r819200','c1','c64','s64','c256','s256','c1024','s1024','c2048','s2048','c4096','terrain'
foreach($rep in 1,2){
    foreach($case in $cases){
        if($rep -eq 2 -and $case -notin 'r8192','r819200','s256','terrain'){continue}
        foreach($p in 'compact','fixed','adaptive'){Invoke-StorageWorker memory $p $case $rep}
    }
}
