param([string]$Out='artifacts/reg1',[string]$Evidence='artifacts/reg1-results',
    [string]$Build='', [string]$Jobs='', [string]$Candidate='HEAD',[switch]$PrimaryOnly,
    [ValidateSet('R1','R4')][string]$Proposal)
$ErrorActionPreference='Stop'
# The historical runner reads only the six original runtime projects and the fixed
# workshop dependency. Review this explicit set if the consumer contract changes.
$refs=@{H0='2f6fc2d';H1='16f7191';T='c09383c';H2='2d2f7b1';P=$Candidate}
foreach($id in 'R1','R2','R3','R4','R6'){$refs[$id]='2d2f7b1'}
$root=(New-Item -ItemType Directory -Force $Out).FullName
$dest=(New-Item -ItemType Directory -Force $Evidence).FullName
function Write-Source($path,$source){[IO.File]::WriteAllText($path,$source)}
function Restore-Tree($dir,$rev,$paths){
    git archive --format=tar -o "$dir/tree.tar" $rev -- $paths
    if($LASTEXITCODE){throw 'archive'}
    tar -xf "$dir/tree.tar" -C $dir
    if($LASTEXITCODE){throw 'restore'}
}
if(!(Test-Path "$dest/machine.json")){
    $os=Get-CimInstance Win32_OperatingSystem
    @{cpu=(Get-CimInstance Win32_Processor).Name;os=$os.Caption;build=$os.BuildNumber;arch=$env:PROCESSOR_ARCHITECTURE
      sdk=(dotnet --version);runtime=(dotnet --list-runtimes);plan='3a9a1e8';runner='2d2f7b1';configuration='Release'
      hashes=Get-FileHash docs/evidence/sandbox.6b/C?-1024.br,scripts/Consolidation1B/Consumers.cs,examples/Spatial.Draft.Sample/FireCost.cs,examples/Modules.Sample/Room.cs | ForEach-Object {"$(Split-Path $_.Path -Leaf) $($_.Hash)"}
    }|ConvertTo-Json|Set-Content "$dest/machine.json" -Encoding UTF8
}
foreach($id in $Build.Split(',')|Where-Object {$_}){
    $dir=(New-Item -ItemType Directory "$root/$id").FullName
    $rev=git rev-parse --verify "$($refs[$id])^{commit}"
    if($LASTEXITCODE){throw 'revision'}
    $rev|Set-Content "$dir/rev"
    Restore-Tree $dir $rev @('src/Spatial.Smoke','src/Spatial.Core','src/Spatial.Wind','src/Spatial.Flow','src/Spatial.Thermal','src/Spatial.Reference','Directory.Build.props','global.json')
    Restore-Tree $dir 2d2f7b1 @('src/Spatial.Carrier','fixtures','tools/Spatial.Viewer','scripts/Consolidation1B','examples/Modules.Sample/Room.cs','examples/Spatial.Draft.Sample/FireCost.cs','docs/evidence/sandbox.6b')
    $base="$dir/scripts/Consolidation1B"
    if($id.StartsWith('R')){& "$PSScriptRoot/Variant.ps1" "$dir/src/Spatial.Smoke/Adaptive.cs" $id}
    if($id -eq 'P' -and $Proposal){
        if(!$rev.StartsWith('2d2f7b1')){throw 'Apply proposal to H2 only'}
        & "$PSScriptRoot/Variant.ps1" "$dir/src/Spatial.Smoke/Adaptive.cs" $Proposal
    }
    # Add assertions and checkpoint digests outside the original timing windows.
    $source=[IO.File]::ReadAllText("$base/Consumers.cs").Replace('var f=Fresh();Emit(f);','long setup=Now();var f=Fresh();Emit(f);Log(new{kind="init",ticks=Now()-setup});').Replace('v.Ledger,ticks,bytes,cpuMs=cost','f.Transfers,state=Digest(v),v.Ledger,ticks,bytes,cpuMs=cost').Replace('f.Links==21636','f.Links==21636 && f.Splits==272 && f.Merges==168 && f.Evaluations==990328296 && f.Steps==40960 && f.Publish().Ledger.Current==2047.9999999986835')
    if(!$source.Contains('state=Digest(v)') -or !$source.Contains('990328296')){throw 'Review 1B instrumentation'}
    Write-Source "$base/Consumers.cs" $source
    $source=[IO.File]::ReadAllText("$base/Baseline.cs").Replace('case "core":','case "full":Accumulation();Secondary();break;case "short":Secondary();break;case "contacts":Contacts();break;case "jit":for(int n=0;n<500;n++)Jit();break;case "core":')
    Write-Source "$base/Baseline.cs" $source
    Copy-Item "$PSScriptRoot/Probe.cs" $base
    if($id -in 'H0','H2','P' -and !$PrimaryOnly){
        Write-Source "$base/Baseline.cs" ($source.Replace('Log(new{kind="end"', 'if(args[0]=="full" && worker==1) Instrument(); Log(new{kind="end"'))
        Copy-Item "$PSScriptRoot/Cases.cs","$dir/examples/Modules.Sample/Room.cs" $base
        Write-Source "$base/Room.cs" ([IO.File]::ReadAllText("$base/Room.cs").Replace('Room(bool skip = false)','Room(bool skip = false,bool trace=false)').Replace('occupancy:geometry,policy:', 'occupancy:geometry,diagnostics:trace,policy:'))
        if($id -eq 'H0'){
            Write-Source "$base/Room.cs" ([IO.File]::ReadAllText("$base/Room.cs").Replace('{ SkipEmptyExterior = skip }',''))
        }else{
            Write-Source "$base/Cases.cs" ("#define OPTIONS`n"+[IO.File]::ReadAllText("$base/Cases.cs"))
        }
        # Link only the existing Chamber class. Exclude the sample's executable
        # entry point, as well as its independent historical pricing driver.
        $fire=[IO.File]::ReadAllText("$dir/examples/Spatial.Draft.Sample/FireCost.cs")
        Write-Source "$base/Chamber.cs" ("using SpatialLab.Draft;using SpatialLab.Smoke;using static SpatialLab.Draft.Atmosphere;namespace Baseline;static partial class Program {static long Stamp()=>Now();static readonly DomainPoint flame=new(.125,.375,.125);"+$fire.Substring($fire.IndexOf('sealed class Chamber'),$fire.IndexOf('static object FireCosts')-$fire.IndexOf('sealed class Chamber')).Replace('new Grid(','new Atmosphere.Grid(')+"}")
    }
    Push-Location $dir
    try{
        dotnet build scripts/Consolidation1B -c Release --nologo --disable-build-servers -m:1 "-p:PathMap=$dir=/_/compare" -p:EnableSourceControlManagerQueries=false *> build.log
        if($LASTEXITCODE){Get-Content build.log -Tail 14;throw $id}
        $bin="$base/bin/Release/net11.0"
        Get-FileHash "$bin/Spatial*.dll","$dir/src/Spatial.Smoke/Adaptive.cs"|ForEach-Object {"$(Split-Path $_.Path -Leaf) $($_.Hash)"}|Set-Content "$dest/$id.sha256"
    }finally{Pop-Location}
}
if($Jobs){& "$PSScriptRoot/Launch.ps1" $root $dest $Jobs}
