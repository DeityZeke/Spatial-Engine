param([Parameter(Mandatory)][string]$Replay,[int]$Port=9627)
$ErrorActionPreference='Stop'
$file=(Resolve-Path -LiteralPath $Replay).Path
$dir=Split-Path -Parent $file
$edge='C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe'
$prof=Join-Path ([IO.Path]::GetTempPath()) ('ED1B2-'+[guid]::NewGuid())
$web=[Net.WebSockets.ClientWebSocket]::new()
$timeout=[Threading.CancellationTokenSource]::new(120000)
$ct=$timeout.Token
$script:serial=0
function Invoke-MixingProtocol($method,$parameters){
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
function Test-MixingPage([string]$expression){
    $answer=Invoke-MixingProtocol 'Runtime.evaluate' @{expression=$expression;returnByValue=$true;awaitPromise=$true}
    if($answer.exceptionDetails){throw $answer.exceptionDetails.exception.description}
    if(!$answer.result.value){throw "Failed $expression"}
    Write-Output $answer.result.value
}
function Save-MixingImage($name){
    $result=Invoke-MixingProtocol 'Page.captureScreenshot' @{format='jpeg';quality=90}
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
    $null=Invoke-MixingProtocol 'Emulation.setDeviceMetricsOverride' @{width=1440;height=1140;deviceScaleFactor=1;mobile=$false}
    $null=Invoke-MixingProtocol 'Network.enable' @{}
    $null=Invoke-MixingProtocol 'Network.emulateNetworkConditions' @{offline=$true;latency=0;downloadThroughput=0;uploadThroughput=0}
    $null=Invoke-MixingProtocol 'Page.navigate' @{url=[uri]::new($file).AbsoluteUri}
    Start-Sleep -Seconds 3
    Test-MixingPage 'document.getElementById("status").textContent'
    Test-MixingPage 'ready && !navigator.onLine && times[$("time").value]==1800 && $("probe0").innerText.includes("Probe") && $("stats1").innerText.includes("RMS")'
    Test-MixingPage '(async()=>{let n=0,e=0;for(let r of R)for(let f of r.frames){let a=await decode(f),size=r.X*r.Z;let m=Math.max(...a.subarray(size,2*size));e=Math.max(e,Math.abs(m-f.MaxW));let p=rows.get([r.key,f.Time,"peak"].join("/"));if(+p[4]!=f.MaxW||+p[2]!=(f.z+1)*r.s.Dz||a.length!==4*size)throw Error(r.key);n++}if(e>1e-6)throw Error(e);return n+" frames, max W error "+e})()'
    Save-MixingImage 'mixing'
    Test-MixingPage '(async()=>{await step(1);if(+$("time").value!=7)return false;await step(-1);return +$("time").value==6})()'
    Test-MixingPage '($("rate").value=200,$("play").click(),new Promise(resolve=>setTimeout(()=>{$("play").click();resolve(!timer&&+$("time").value>6)},550)))'
    Test-MixingPage '(async()=>{$("time").value=6;for(let i=0;i<6;i++){$("field").selectedIndex=i;await draw()}$("field").selectedIndex=0;$("plane").value="600";$("flow").checked=true;await preset("C0-X93","C0-Fine");return $("instant0").textContent.includes("600 m")})()'
    Save-MixingImage 'aspect'
    Test-MixingPage '(async()=>{$("plane").value="peak";$("flow").checked=false;$("gain").value=.08;$("time").value=7;await preset("C3-Neutral","C3-NeutralFine");return $("meta1").textContent.includes("0 K/km")})()'
    Save-MixingImage 'neutral'
    Test-MixingPage '(async()=>{$("model0").value="B";choose(0);$("mode0").value=0;choose(0);$("kind0").value="Ordinary";choose(0);$("dx0").value=187.5;choose(0);$("dz0").value=75;choose(0);$("map1").dispatchEvent(new MouseEvent("click",{clientX:1200,clientY:430}));await draw();return states[0].key=="B0-Both"&&x>0})()'
    Test-MixingPage '(async()=>{$("field").selectedIndex=6;$("gain").value=1;$("time").value=8;await preset("C0-Both","C3-Both");let n=0;for(const [key,fields] of Object.entries(tags)){let r=R.find(a=>a.key==key.split("/")[0]);if(!r)continue;let raw=await decode({fields});if(Math.abs(raw.reduce((a,b)=>a+b)*r.s.Dx*r.s.Dz-450000)>.1)throw Error(key);n++}return n+" matched tracer inventories"})()'
    Save-MixingImage 'marker'
    Write-Output 'PASS offline mixing'
}finally{
    if($web.State -eq 'Open'){try{$null=Invoke-MixingProtocol 'Browser.close' @{}}catch{}}
    $web.Dispose()
    $timeout.Dispose()
    [void]$process.WaitForExit(3000)
}
