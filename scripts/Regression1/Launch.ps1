param($root,$dest,$Jobs)
$ErrorActionPreference='Stop'
foreach($job in $Jobs.Split(',')|Where-Object {$_}){
    $category,$id,$mode,$n=$job.Split('-')
    $dir="$root/$id"
    $rev=Get-Content "$dir/rev"
    $file="$dest/$job"
    if(Test-Path "$file.jsonl"){throw "existing $job"}
    $archived=$category -in 'history','screen','asm','integrated'
    foreach($key in 'TieredCompilation','TieredPGO','gcServer','gcConcurrent','JitDisasm','JitStdOutFile'){
        [Environment]::SetEnvironmentVariable("DOTNET_$key",$null)
    }
    if($archived){
        $env:DOTNET_TieredCompilation='0';$env:DOTNET_TieredPGO='0'
        $env:DOTNET_gcServer='0';$env:DOTNET_gcConcurrent='1'
    }
    if($category -in 'asm','tier'){
        $env:DOTNET_JitDisasm='SpatialLab.Smoke.SmokeField:Prepare *Transfer*'
        $env:DOTNET_JitStdOutFile="$file.asm"
    }
    $watch=[Diagnostics.Stopwatch]::StartNew()
    $line='scripts/Consolidation1B/bin/Release/net11.0/Spatial.Benchmarks.dll '+$mode+' '+$n+' "'+$file+'.jsonl"'
    $proc=Start-Process dotnet -WindowStyle Hidden -WorkingDirectory $dir -ArgumentList $line -PassThru -RedirectStandardOutput "$root/$job.log" -RedirectStandardError "$root/$job.err"
    $null=$proc.Handle
    $peak=0L
    while(!$proc.WaitForExit(100)){
        $proc.Refresh()
        if(!$proc.HasExited){$peak=[Math]::Max($peak,$proc.PeakWorkingSet64)}
        if($watch.Elapsed.TotalSeconds -gt 180 -or $peak -gt 4GB){$proc.Kill();$proc.WaitForExit();break}
    }
    [pscustomobject]@{job=$job;rev=$rev;archived=$archived;exit=$proc.ExitCode;peak=$peak;seconds=$watch.Elapsed.TotalSeconds}|Export-Csv "$dest/launches.csv" -Append -NoTypeInformation
    Write-Output "$job $($proc.ExitCode) $($watch.Elapsed.TotalSeconds)"
    if($proc.ExitCode){Copy-Item "$root/$job.err" $dest;Get-Content "$root/$job.err" -Tail 8;throw $job}
}
