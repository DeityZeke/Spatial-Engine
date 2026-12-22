param([Parameter(Mandatory)][string]$After,[string]$Output='artifacts/b3/builds')
$ErrorActionPreference='Stop'
Set-Location "$PSScriptRoot/../.."
$dest=(New-Item -ItemType Directory $Output).FullName
$temp=Join-Path ([IO.Path]::GetTempPath()) ('Matched-'+[guid]::NewGuid())
$root=(New-Item -ItemType Directory $temp).FullName
$env:DOTNET_CLI_USE_MSBUILD_SERVER='0'
$env:MSBUILDDISABLENODEREUSE='1'
$export=(Resolve-Path eng/Export-Spatial.ps1).Path
$rev=@{A='af6ce69';B=$After}
@("SDK $(dotnet --version)";"OS $([Environment]::OSVersion)";"CPU $((Get-CimInstance Win32_Processor).Name)";"A af6ce69 B $After";"normal runtime, node reuse and compiler server off")|Set-Content "$dest/host.txt"
$plan=@('AB','BA','BA','AB','AB','BA')
$plan|Set-Content "$dest/plan.txt"
$bin='bin/Release/net11.0'
function Invoke-BuildPair($pair,$lane){
    $work="$root\stage"
    & $export -Selection Supported -Revision $rev[$lane] -Output $work|Out-Null
    $tree=(Resolve-Path "$work/tree").Path
    if($tree -ne "$root\stage\tree"){throw 'unexpected stage'}
    Push-Location $tree
    try{
        $path='eng/SpatialLab.Supported.slnx'
        $times=foreach($state in 'clean','incremental'){
            $clock=[Diagnostics.Stopwatch]::StartNew()
            dotnet build $path -c Release -p:UseSharedCompilation=false -nr:false > "$dest/$pair-$lane-$state.log"
            if($LASTEXITCODE){throw $state}
            $clock.Elapsed.TotalMilliseconds
        }
        $hashes=foreach($id in ([xml](Get-Content $path -Raw)).Solution.Project.Path){
            $project=Get-Item "eng/$id"
            $dll=Get-Item "$($project.DirectoryName)/$bin/$($project.BaseName).dll"
            "$($dll.Name) $($dll.Length) $((Get-FileHash $dll.FullName).Hash)"
        }
        if($pair -eq 0 -and $lane -eq 'A'){$hashes|Set-Content "$dest/identity.txt"}
        if(Compare-Object $hashes (Get-Content "$dest/identity.txt") -SyncWindow 0){throw 'binary difference'}
        [pscustomobject]@{pair=$pair;lane=$lane;clean=$times[0];incremental=$times[1]}
    }finally{Pop-Location}
    if((Resolve-Path -LiteralPath $work).Path -ne "$root\stage"){throw 'outside work area'}
    Rename-Item -LiteralPath $work -NewName "$pair-$lane"
}
foreach($lane in 'A','B'){Invoke-BuildPair 0 $lane|Export-Csv "$dest/warm.csv" -Append -NoTypeInformation}
$i=0
foreach($pair in $plan){
    $i++
    foreach($lane in $pair.ToCharArray()){
        Invoke-BuildPair $i ([string]$lane)|Export-Csv "$dest/builds.csv" -Append -NoTypeInformation
    }
}
$rows=Import-Csv "$dest/builds.csv"
if(($rows.lane -join '') -ne ($plan -join '') -or ($plan -eq 'BA').Count -ne 3){throw 'order'}
Get-Content "$dest/builds.csv"
