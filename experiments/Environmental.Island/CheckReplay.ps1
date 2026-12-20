param([Parameter(Mandatory)][string]$Replay,[int]$Port=9479)
$ErrorActionPreference='Stop'
$file=(Resolve-Path -LiteralPath $Replay).Path
$dir=Split-Path -Parent $file
$edge='C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe'
$prof=Join-Path ([IO.Path]::GetTempPath()) ('ED0-'+[guid]::NewGuid())
$web=[Net.WebSockets.ClientWebSocket]::new()
$timeout=[Threading.CancellationTokenSource]::new(60000)
$ct=$timeout.Token
$script:serial=0
function Invoke-IslandProtocol($method,$parameters){
    $script:serial++
    $req=@{id=$script:serial;method=$method;params=$parameters} | ConvertTo-Json -Depth 8 -Compress
    $data=[ArraySegment[byte]]::new([Text.Encoding]::UTF8.GetBytes($req))
    [void]$web.SendAsync($data,[Net.WebSockets.WebSocketMessageType]::Text,$true,$ct).GetAwaiter().GetResult()
    $buf=[ArraySegment[byte]]::new([byte[]]::new(65536))
    do{
        $stream=[IO.MemoryStream]::new()
        do{
            $msg=$web.ReceiveAsync($buf,$ct).GetAwaiter().GetResult()
            if($msg.MessageType -eq 'Close'){throw 'Session ended'}
            $stream.Write($buf.Array,0,$msg.Count)
        }until($msg.EndOfMessage)
        $reply=[Text.Encoding]::UTF8.GetString($stream.ToArray()) | ConvertFrom-Json
        $stream.Dispose()
    }until($reply.id -eq $script:serial)
    if($reply.error){throw $reply.error.message}
    return $reply.result
}
function Test-IslandPage([string]$expression){
    $answer=Invoke-IslandProtocol 'Runtime.evaluate' @{expression=$expression;returnByValue=$true;awaitPromise=$true}
    if($answer.exceptionDetails){throw $answer.exceptionDetails.exception.description}
    if(!$answer.result.value){throw "Failed $expression"}
    Write-Output $answer.result.value
}
function Save-IslandImage($name){
    $result=Invoke-IslandProtocol 'Page.captureScreenshot' @{format='jpeg';quality=90}
    [IO.File]::WriteAllBytes((Join-Path $dir "$name.jpg"),[Convert]::FromBase64String($result.data))
}
if([Net.NetworkInformation.IPGlobalProperties]::GetIPGlobalProperties().GetActiveTcpListeners().Port -contains $Port){throw 'Choose a free port'}
$process=Start-Process -FilePath $edge -WindowStyle Hidden -PassThru -ArgumentList ('--headless=new --disable-gpu --no-first-run --no-default-browser-check --remote-debugging-port='+$Port+' --user-data-dir="'+$prof+'" about:blank')
try{
    for($i=0;$i -lt 40;$i++){
        Start-Sleep -Milliseconds 200
        try{$tab=Invoke-RestMethod "http://127.0.0.1:$Port/json/list" | ForEach-Object {$_} | Where-Object type -eq page | Select-Object -First 1;if($tab){break}}catch{}
    }
    [void]$web.ConnectAsync([uri]$tab.webSocketDebuggerUrl,$ct).GetAwaiter().GetResult()
    $null=Invoke-IslandProtocol 'Emulation.setDeviceMetricsOverride' @{width=1440;height=1400;deviceScaleFactor=1;mobile=$false}
    $null=Invoke-IslandProtocol 'Page.navigate' @{url=[uri]::new($file).AbsoluteUri}
    Start-Sleep -Seconds 2
    Test-IslandPage 'run.Name==="Island" && H===8 && $("clock").textContent'
    Test-IslandPage 'value(run,H,at(run,sites[0]),-1,2)===20.94 && value(run,H,at(run,sites[1]),-1,11)===-.0017 && value(run,H,at(run,stations[5]),0,8)===null'
    Save-IslandImage 'island'
    # Post-run observations from quantized frames. No solver input or calibration.
    Test-IslandPage @'
    (()=>{
        let low=0,minHeight=Infinity,lake=0,rain=0,peak=0,lakeCells=0,top=0,cloud=0;
        for(let j=0;j<run.N**2;j++){
            for(let h=0;h<=run.hours;h++)for(let k=run.Bottom[j];k<run.Layers;k++){
                let v=value(run,h,j,k,15);
                if(k===run.Bottom[j])low=Math.max(low,v);
                if(v>0)minHeight=Math.min(minHeight,(k-run.Bottom[j]+.5)*300);
                if(k===run.Layers-1)top+=v;
                cloud+=v;
            }
            let deposit=value(run,72,j,-1,6);
            peak=Math.max(peak,deposit);
            rain+=deposit;
            if(run.Type[j]===5){
                lakeCells++;
                lake+=value(run,0,j,-1,7)+deposit-value(run,72,j,-1,7);
            }
        }
        let area=run.N**2;
        if(Math.abs(rain/area-run.points[72].rain)>0.000006)throw Error('Deposition mismatch');
        return JSON.stringify({lowestLayerMaxGkg:low,minCloudCentreAboveGroundM:minHeight,
            topLayerShareOfHourlyCloud:top/cloud,lakeCells,lakeEvapMm:lake/area,
            meanRainMm:rain/area,peakColumnRainMm:peak});
    })()
'@
    Test-IslandPage '$("reset").click(); $("step").click(); H===1 && value(run,0,at(run,sites[0]),-1,9)===0'
    Test-IslandPage '$("play").click();new Promise(resolve=>setTimeout(()=>{$("play").click();resolve(!timer && H>1)},1000))'
    Test-IslandPage '$("time").value=35;$("time").dispatchEvent(new Event("input"));$("lines").click();$("field").value=14;$("slice").value=15;$("plot").value=9;$("compare").value="No lift";$("compare").onchange({target:$("compare")}).then(()=>ref.Name==="No lift" && H===35)'
    Save-IslandImage 'moisture'
    Test-IslandPage '$("map").dispatchEvent(new MouseEvent("click",{clientX:370,clientY:460}));$("tilt").click();$("diagnostics").open=true;diagnostics();tilt && $("site0").value==="-1" && $("metrics").children.length===13'
    Test-IslandPage '(async()=>{for(let s of db.runs){let r=await read(s); if(r.values.length<1)throw Error(s.Name)} return db.runs.length})()'
    Test-IslandPage '$("scenario").value="Coast";grids();$("resolution").value="Fine coast";load().then(()=>run.N===48 && H===24 && !valid(run,14) && $("legend").textContent)'
    Test-IslandPage '$("level").value=2;$("field").value=9;$("slice").value=11;$("section").value="A";seek(10); level()===2 && H===10'
    Write-Output 'PASS offline replay'
}finally{
    if($web.State -eq 'Open'){try{$null=Invoke-IslandProtocol 'Browser.close' @{}}catch{}}
    $web.Dispose()
    $timeout.Dispose()
    if(!$process.WaitForExit(3000)){Stop-Process -Id $process.Id}
}
