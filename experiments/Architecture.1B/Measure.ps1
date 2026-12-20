param([string]$Build='artifacts/ar1b/build',[string]$Output='artifacts/ar1b/timing')
# Run as a new powershell.exe process. Diagnostic switches apply only to its children.
$ErrorActionPreference='Stop'
$dir=(New-Item -ItemType Directory $Output).FullName
$base=(Resolve-Path $Build).Path
function Get-ProbeDll([string]$Variant){return "$base/$Variant/Probe/bin/Release/net11.0/publish/Probe.dll"}
function Get-OtherWork {
    $times=@{}
    foreach($item in Get-Process -ErrorAction SilentlyContinue){
        if($item.Id -and $null -ne $item.CPU){$times[$item.Id]=@($item.ProcessName,$item.CPU)}
    }
    return $times
}
$orders='ABCDE','EDCBA','CDEAB','BACDE'
$gate=@{}
git rev-parse HEAD | Set-Content "$dir/revision.txt" -Encoding ascii
dotnet --info | Set-Content "$dir/runtime.txt" -Encoding utf8
Get-CimInstance Win32_Processor|Select-Object Name,LoadPercentage,NumberOfLogicalProcessors|Out-File "$dir/cpu.txt" -Encoding utf8
Copy-Item "$base/deploy.csv" $dir
foreach($v in 'A','B','C','D','E'){
    dotnet (Get-ProbeDll $v) $v *> "$dir/check$v.log"
    if($LASTEXITCODE){throw "Verification $v"}
    $checks=Get-Content "$dir/check$v.log"|Where-Object {$_ -like 'verified *'}
    foreach($line in $checks){
        $name=$line.Split(' ')[1]
        if($v -eq 'A'){$gate[$name]=$line}
        elseif($gate[$name] -ne $line){throw "Different output $line"}
    }
    if($checks.Count -lt 13){throw 'Missing checks'}
}
$spans=foreach($run in 1..4){
    if($run -eq 4){
        $env:DOTNET_TieredCompilation='0'
        $env:DOTNET_TieredPGO='0'
        $env:DOTNET_ReadyToRun='0'
    }
    foreach($v in $orders[$run-1].ToCharArray()){
        $id="$v$run"
        $before=Get-OtherWork
        $time=[Diagnostics.Stopwatch]::StartNew()
        dotnet (Get-ProbeDll $v) $v "$dir/$id.csv" $run *> "$dir/$id.log"
        $time.Stop()
        if($LASTEXITCODE){Get-Content "$dir/$id.log" -Tail 8|Out-Host;throw $id}
        $after=Get-OtherWork
        $others=foreach($key in $before.Keys){
            if($after.ContainsKey($key) -and $before[$key][0] -eq $after[$key][0]){
                $diff=$after[$key][1]-$before[$key][1]
                if($diff -gt 0){[pscustomobject]@{Name=$before[$key][0];CPU=$diff}}
            }
        }
        $total=($others|Measure-Object CPU -Sum).Sum
        $max=$others|Sort-Object CPU -Descending|Select-Object -First 1
        $duration=$time.Elapsed.TotalSeconds
        Write-Host "$id finished in $duration s"
        [pscustomobject]@{Worker=$id;Seconds=$duration;OtherCoreEq=$total/$duration;Largest=$max.Name;LargestCoreEq=$max.CPU/$duration}
    }
}
$spans|Export-Csv "$dir/activity.csv" -NoTypeInformation
foreach($kind in 'fixed','tiered'){
    if($kind -eq 'tiered'){
        foreach($key in 'DOTNET_TieredCompilation','DOTNET_TieredPGO','DOTNET_ReadyToRun'){Remove-Item "Env:$key"}
    }
    foreach($v in 'A','C'){
        $env:DOTNET_JitDisasm='Hot:StaticCalls Hot:Identity Hot:Copy Hot:Shared Hot:Native Hot:Rebuild Hot:Checked Driver:Scan'
        $env:DOTNET_JitStdOutFile="$dir/$v-$kind.asm"
        dotnet (Get-ProbeDll $v) $v jit *> "$dir/$v-$kind.log"
        if($LASTEXITCODE -or !(Test-Path "$dir/$v-$kind.asm")){throw "Disassembly $v"}
    }
}
