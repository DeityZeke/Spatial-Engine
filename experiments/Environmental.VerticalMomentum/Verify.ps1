param([Parameter(Mandatory)][string]$Replay,[int]$Port=9583)
$ErrorActionPreference='Stop'
$file=(Resolve-Path -LiteralPath $Replay).Path
$dir=Split-Path -Parent $file
$edge='C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe'
$prof=Join-Path ([IO.Path]::GetTempPath()) ('ED1B1-'+[guid]::NewGuid())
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
    $null=Invoke-IslandProtocol 'Emulation.setDeviceMetricsOverride' @{width=1440;height=1140;deviceScaleFactor=1;mobile=$false}
    $null=Invoke-IslandProtocol 'Network.enable' @{}
    $null=Invoke-IslandProtocol 'Network.emulateNetworkConditions' @{offline=$true;latency=0;downloadThroughput=0;uploadThroughput=0}
    $null=Invoke-IslandProtocol 'Page.navigate' @{url=[uri]::new($file).AbsoluteUri}
    Start-Sleep -Seconds 3
    Test-IslandPage 'document.getElementById("status").textContent'
    Test-IslandPage 'ready && !navigator.onLine && time()==1800 && data("left").s.Id=="Pulse" && $("probe0").innerText.includes("Probe")'
    Test-IslandPage '(()=>{let n=0,e=0;for(let r of R)for(let f of r.series){let i=r.start+f.Time/r.series[1].Time*r.X*r.Z*4+r.X*r.Z;let w=bytes.subarray(i,i+r.X*r.Z);e=Math.max(e,Math.abs(Math.max(...w)-f.max),Math.abs(Math.min(...w)-f.min));n++}if(e>0.000002)throw Error(e);return n+" frames, max W error "+e})()'
    Save-IslandImage 'pulse'
    Test-IslandPage '($("next").click(),time()==2100&&($("prev").click(),time()==1800))'
    Test-IslandPage '($("rate").value=100,$("play").click(),new Promise(resolve=>setTimeout(()=>{$("play").click();resolve(!timer&&time()>1800)},450)))'
    Test-IslandPage '(()=>{for(let i=0;i<6;i++){$("field").value=i;draw()}$("diff").click();$("stream").click();$("lift").click();$("map1").dispatchEvent(new MouseEvent("click",{clientX:1070,clientY:400}));return $("title1").innerText.includes("Δ")&&probe[1]>0})()'
    Test-IslandPage '($("cross").click(),$("stream").checked=false,$("lift").checked=false,$("right").value=R.findIndex(r=>r.s.Id=="X93"&&r.model=="C"),$("left").value=R.findIndex(r=>r.s.Id=="X93"&&r.model=="B"),$("metric").value=4,sync(2100),time()==2100)'
    Save-IslandImage 'unresolved'
    Test-IslandPage '($("left").value=R.findIndex(r=>r.s.Id=="Ridge"&&r.model=="B"),$("right").value=+$("left").value+1,$("metric").value=0,$("field").value=2,$("zoom").checked=false,$("stream").checked=true,sync(6900),time()==6900)'
    Save-IslandImage 'ridge'
    Test-IslandPage '($("plan").click(),time()==43200&&frame(data("left"),time()).up==67&&frame(data("left"),time()).down==225)'
    Test-IslandPage '(()=>{let n=0;for(let r of Object.values(A))for(let f of r){if(f.map.filter(v=>v>.01).length!=f.up||f.map.filter(v=>v<-.01).length!=f.down)throw Error(f.t);n++}return n+" coast frames"})()'
    Save-IslandImage 'symmetry'
    Test-IslandPage '($("field").value=1,$("metric").value=2,$("right").value="Order",$("diff").click(),$("range").value=.2,draw(),$("title1").innerText.includes("Order"))'
    Save-IslandImage 'order'
    Write-Output 'PASS offline atmosphere'
}finally{
    if($web.State -eq 'Open'){try{$null=Invoke-IslandProtocol 'Browser.close' @{}}catch{}}
    $web.Dispose()
    $timeout.Dispose()
    [void]$process.WaitForExit(3000)
}
