param([string]$Output='artifacts/clients2b',[switch]$BuildOnly)
$ErrorActionPreference='Stop'
$dest=(New-Item -ItemType Directory -Force $Output).FullName
if(Get-ChildItem -LiteralPath $dest){throw "Choose a new output directory"}
$revision=git rev-parse HEAD
$env:DOTNET_TieredCompilation='0'
$env:DOTNET_TieredPGO='0'
$env:DOTNET_gcServer='0'
$env:DOTNET_gcConcurrent='1'
$env:DOTNET_EnableDiagnostics='1'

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
    [pscustomobject]@{worker=$Name;state=$state;exit=$p.ExitCode;revision=$revision;peak=$peak;seconds=$watch.Elapsed.TotalSeconds;cmd="$Exe $line"}|
        Export-Csv "$dest/launches.csv" -NoTypeInformation -Append -Encoding UTF8
    Write-Output "END $Name $state $($watch.Elapsed.TotalSeconds)"
    if($state -ne 'ok'){Get-Content "$dest/$Name.err" -Tail 8;throw "Stopped $Name, retain this directory"}
}

$routes='Next','Objects','Carrier','Wind','Flow','Thermal','Smoke'
$clients=@{}
foreach($route in $routes){
    $dir=Join-Path $dest "bins/$route"
    dotnet build examples/Modules.Sample -c Release -p:Route=$route -o $dir --nologo *> "$dest/$route.txt"
    if($LASTEXITCODE){throw "Build failed $route"}
    $clients[$route]=Join-Path $dir "Client.$route.dll"
}
if($BuildOnly){return}
foreach($route in $routes){
    $expected=switch($route){
        'Next' {'Spatial.Core.Next'}
        {$_ -in 'Objects','Carrier'} {"Spatial.$route"}
        default {"Spatial.Core,Spatial.$route"}
    }
    Invoke-Bounded "$($route)1" dotnet @($clients[$route],$expected)
}
