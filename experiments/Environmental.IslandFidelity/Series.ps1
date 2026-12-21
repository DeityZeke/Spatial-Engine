param([string]$Cases='A720 B72 C168 D72 E72',[string]$Mode='series',[string]$Binary='artifacts/ed1a/solver/Fidelity.dll')
$ErrorActionPreference='Stop'
Set-Location "$PSScriptRoot/../.."
$env:DOTNET_GCHeapHardLimit='80000000'
$dest=if($env:ED1_OUT){$env:ED1_OUT}else{'docs/evidence/ed.1a'}
function Get-LoadSample {
    $map=@{}
    foreach($item in Get-Process -ErrorAction SilentlyContinue){
        if($item.Id -and $null -ne $item.CPU){$map[$item.Id]=@($item.ProcessName,$item.CPU)}
    }
    return $map
}
foreach($case in $Cases.Split(' ')){
    if($case -notmatch '^([A-Za-z]+[0-9]*):(\d+)$' -and $case -notmatch '^([A-Za-z]+)(\d+)$'){throw $case}
    $name=$Matches[1];$length=$Matches[2]
    $file="$dest/$name.csv"
    if(Test-Path $file){throw "Preserve existing $file"}
    $before=Get-LoadSample
    $clock=[Diagnostics.Stopwatch]::StartNew()
    dotnet $Binary $Mode $name $length
    $code=$LASTEXITCODE
    $clock.Stop()
    $after=Get-LoadSample
    $others=foreach($i in $before.Keys){
        if($after.ContainsKey($i) -and $before[$i][0] -eq $after[$i][0]){
            $diff=$after[$i][1]-$before[$i][1]
            if($diff -gt 0){[pscustomobject]@{Name=$before[$i][0];CPU=$diff}}
        }
    }
    $total=($others|Measure-Object CPU -Sum).Sum
    $max=$others|Sort-Object CPU -Descending|Select-Object -First 1
    $sec=$clock.Elapsed.TotalSeconds
    [pscustomobject]@{Name=$name;Hours=$length;Wall=$sec;OtherCores=$total/$sec;Largest=$max.Name;MaxCores=$max.CPU/$sec;Exit=$code}|
        Export-Csv "$dest/activity.csv" -Append -NoTypeInformation
    if($code){throw $case}
}
