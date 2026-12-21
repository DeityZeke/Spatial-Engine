param([Parameter(Mandatory)][string]$States,[Parameter(Mandatory)][string]$Output,[switch]$SelfTest)
$ErrorActionPreference='Stop'
$data=[IO.File]::ReadAllText((Resolve-Path $States))
if($data -match '[<>]'){throw 'unexpected capture'}
$page=[IO.File]::ReadAllText("$PSScriptRoot/Replay.html").Replace('__STATES__',$data)
if($SelfTest){
    $test=@'
let count=0;
for(const k of ['smoke','dust'])for(let t=0;t<=88;t++){
    key=k;seek(t);
    const q=frames[t][k],b=q.Budget;
    const mass=q.Cells.reduce((a,p)=>a+p[1],0);
    const system=mass+q.Stores.reduce((a,v)=>a+v,0);
    const dd=[...document.querySelectorAll('dd')].map(d=>d.textContent);
    if(Math.abs(mass-q.AirMass)>1e-9||Math.abs(system-b.InitialSystem-b.Added+b.Lost)>1e-9||
       Math.abs(mass-b.InitialAir-b.Released+b.Removed)>1e-9||
       el('mass').value!==fmt(mass)||dd[2]!==fmt(q.Stores[1])||dd[4]!==err(b.AirError)||dd[5]!==err(b.SystemError))
        throw Error(k+t);
    el('mode').selectedIndex=1;draw();
    if(el('mass').value!==fmt(mass))throw Error('alone');
    el('mode').selectedIndex=0;count++;
}
el('pulse').click();if(time!==1||el('status').textContent!=='Off')throw Error('pulse');
el('full').click();if(frames[time].smoke.Stores[1]!==.4)throw Error('capacity');
el('turn').click();el('prev').click();el('next').click();
el('play').click();el('play').click();if(time!==54||timer)throw Error('controls');
document.title='PASS '+count+' records';
'@
    $page=$page.Replace('</script>',$test+'</script>')
}
[IO.File]::WriteAllText($Output,$page)
