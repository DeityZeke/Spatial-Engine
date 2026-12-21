param([Parameter(Mandatory)][string]$Replay,[int]$Port=9657)
$ErrorActionPreference='Stop'
$file=(Resolve-Path -LiteralPath $Replay).Path
$dir=Split-Path -Parent $file
$edge='C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe'
$prof=Join-Path ([IO.Path]::GetTempPath()) ('ED1B3-'+[guid]::NewGuid())
$web=[Net.WebSockets.ClientWebSocket]::new()
$timeout=[Threading.CancellationTokenSource]::new(120000)
$ct=$timeout.Token
$script:serial=0
function Invoke-TransportProtocol($method,$parameters){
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
function Test-TransportPage([string]$expression){
    $answer=Invoke-TransportProtocol 'Runtime.evaluate' @{expression=$expression;returnByValue=$true;awaitPromise=$true}
    if($answer.exceptionDetails){throw $answer.exceptionDetails.exception.description}
    if(!$answer.result.value){throw "Failed $expression"}
    Write-Output $answer.result.value
}
function Save-TransportImage($name){
    $result=Invoke-TransportProtocol 'Page.captureScreenshot' @{format='jpeg';quality=90}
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
    $null=Invoke-TransportProtocol 'Emulation.setDeviceMetricsOverride' @{width=1440;height=1140;deviceScaleFactor=1;mobile=$false}
    $null=Invoke-TransportProtocol 'Network.enable' @{}
    $null=Invoke-TransportProtocol 'Network.emulateNetworkConditions' @{offline=$true;latency=0;downloadThroughput=0;uploadThroughput=0}
    $null=Invoke-TransportProtocol 'Page.navigate' @{url=[uri]::new($file).AbsoluteUri}
    Start-Sleep -Seconds 3
    Test-TransportPage 'document.getElementById("status").textContent'
    Test-TransportPage 'ready && !navigator.onLine && $("time").value==6 && $("probe1").textContent.includes("Probe")'
    Test-TransportPage '(async()=>{let count=0,e=0;for(let r of runs)for(let f of r.frames){let a=await decode(f),n=r.X*r.Z;if(a.length!=5*n)throw Error("size");let p=tracks.get([r.s.Id,f.t].join("/"));let w=Math.max(...a.subarray(2*n,3*n));e=Math.max(e,Math.abs(w-p.maxW));let m=a.subarray(4*n).reduce((x,y)=>x+y,0)*r.s.Dx*r.s.Dz;if(Math.abs(m-p.tagMass)>1)throw Error("marker");count++}if(e>1e-6)throw Error(e);return count+" frames peak error "+e})()'
    Save-TransportImage 'transport'
    Test-TransportPage '(async()=>{for(let i=0;i<presets.length;i++){await preset(i);if(!$("stats1").innerText.includes("Residual"))return false}await preset(2);await step(1);if($("time").value!=9)return false;await step(-1);return $("time").value==8})()'
    Save-TransportImage 'ceiling'
    Test-TransportPage '(async()=>{await preset(3);$("flow").checked=true;await draw();return $("clock").textContent=="8100 s"})()'
    Save-TransportImage 'coast'
    Test-TransportPage '(async()=>{$("map0").dispatchEvent(new MouseEvent("click",{clientX:510,clientY:405}));$("shared").checked=false;$("plane").value=1200;for(let i=0;i<5;i++){$("field").selectedIndex=i;await draw()}$("field").selectedIndex=3;await draw();return $("scale0").innerText.includes("Pa")&&px>0&&$("stats1").innerText.includes("1200 m")})()'
    Test-TransportPage '($("rate").value=180,$("play").click(),new Promise(resolve=>setTimeout(()=>{$("play").click();resolve(!timer&&+$("time").value>27)},750)))'
    Write-Output 'PASS offline transport'
}finally{
    if($web.State -eq 'Open'){try{$null=Invoke-TransportProtocol 'Browser.close' @{}}catch{}}
    $web.Dispose()
    $timeout.Dispose()
    [void]$process.WaitForExit(3000)
}
