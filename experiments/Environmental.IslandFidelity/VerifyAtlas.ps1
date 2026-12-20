param([Parameter(Mandatory)][string]$Replay,[int]$Port=9491)
$ErrorActionPreference='Stop'
$file=(Resolve-Path -LiteralPath $Replay).Path
$dir=Split-Path -Parent $file
$edge='C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe'
$prof=Join-Path ([IO.Path]::GetTempPath()) ('ED1A-'+[guid]::NewGuid())
$web=[Net.WebSockets.ClientWebSocket]::new()
$timeout=[Threading.CancellationTokenSource]::new(120000)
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
    $null=Invoke-IslandProtocol 'Emulation.setDeviceMetricsOverride' @{width=1440;height=1510;deviceScaleFactor=1;mobile=$false}
    $null=Invoke-IslandProtocol 'Page.navigate' @{url=[uri]::new($file).AbsoluteUri}
    Start-Sleep -Seconds 2
    Test-IslandPage 'ready && hours.join()==="60,60" && runs[1].id==="C" && $("metrics1").textContent.includes("3374")'
    Save-IslandImage 'ceiling'
    Test-IslandPage '($("preset").value="6", $("field").value=0,$("mapField").value=13,preset().then(()=>hours.join()==="12,708" && $("day1").value==="30"))'
    Test-IslandPage '($("period").selectedIndex=1,$("period").onchange(),chart(22),$("trend").textContent.includes("Day 30") && $("trend").textContent.includes("04:00"))'
    Save-IslandImage 'warming'
    Test-IslandPage '($("period").selectedIndex=0,$("period").onchange(),!byHour())'
    Test-IslandPage '($("preset").value="2",$("field").value=3,$("mapField").value=5,$("metric").value="formed",preset().then(()=>runs[1].s.Layers===24 && ready))'
    Save-IslandImage 'motion'
    Test-IslandPage '($("preset").value="4",$("field").value=6,$("mapField").value=15,preset().then(()=>read(runs[1],60)).then(d=>val(runs[1],d,512,2,15)===null))'
    Test-IslandPage '($("metric").value="rain",chart(),$("trend").textContent.includes("Disabled"))'
    Test-IslandPage '($("height").value=2,$("datum").value="AGL",$("site").value=7,$("site").onchange(),render().then(()=>$("probe0").textContent.includes("150 AGL")))'
    Test-IslandPage '($("map0").dispatchEvent(new MouseEvent("click",{clientX:230,clientY:960})),render().then(()=>$("site").value==="-1"))'
    Test-IslandPage '($("scale").selectedIndex=1,$("preset").value="0",preset().then(()=>levels.join()==="1800,3600"))'
    Test-IslandPage '($("reset").click(),$("step").click(),render().then(()=>hours.join()==="3,3"))'
    Test-IslandPage '$("play").click();new Promise(resolve=>setTimeout(()=>{$("play").click();resolve(!timer && hours[0]>3)},1100))'
    Test-IslandPage '(async()=>{let n=0;for(const r of C)for(let h of r.times){let data=await read(r,h);let mass=0,rain=0;for(let j=0;j<r.s.Area;j++){rain+=val(r,data,j,0,15)||0;for(let k=r.Bottom[j];k<r.s.Layers;k++)mass+=val(r,data,j,k,6)||0}if(Math.abs(rain/r.s.Area-r.hoursData[h].rain)>.000051 || Math.abs(mass*r.pitch*1.15/1000/r.s.Area-r.hoursData[h].cloud)>.000000051*1.15*r.s.Ceiling)throw Error(r.id+" "+h);n++}return "Validated "+n+" frames including column deposition and liquid inventory"})()'
    Write-Output 'PASS offline replay'
}finally{
    if($web.State -eq 'Open'){try{$null=Invoke-IslandProtocol 'Browser.close' @{}}catch{}}
    $web.Dispose()
    $timeout.Dispose()
    [void]$process.WaitForExit(3000)
}
