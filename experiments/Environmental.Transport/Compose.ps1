# The historical types are internal and non-virtual. Keep original code in one
# place and expose only these experiment-local hooks in the intermediate build.
param([string]$Destination)
$ErrorActionPreference='Stop'
function Read-FrozenSource($Name,$Hash){
    $file="$PSScriptRoot/../Environmental.Mixing/$Name.cs"
    if((Get-FileHash $file).Hash -ne $Hash){throw "Review $Name source drift"}
    [IO.File]::ReadAllText($file)
}
$s=Read-FrozenSource Slice 891F4C3CCA1F60851580F7C2679B25F136407A2B8EE295ADA3EBD944F8E57601
$m=Read-FrozenSource Mixing 2B013138CE9D525345F04B7F87DFACCE2DADB4903BD40DDEE47E315D5BC67281
$s=$s.Replace('double Seed=0)','double Seed=0,int Method=0,double Coefficient=25,bool FixedLand=false)')
$s=$s.Replace('long t=GetTimestamp();','InitializeTransfer(); long t=GetTimestamp();')
$s=$s.Replace('public long Logical=>','public long Logical=>ExtraBytes+')
$s=$s.Replace('ObserveFlux(i,dt);','ObserveFlux(i,dt); ObserveLower(i,dt);')
$s=$s.Replace('for(int i=0;i<N;i++)T[i]+=delta[i];','if(S.Method!=0)Reconstruct(dt); for(int i=0;i<N;i++)T[i]+=delta[i];')
$m=$m.Replace('public const double K=25;', 'public double K=>S.Coefficient;')
$m=$m.Replace('if(z==600)', 'if(z==300)Diff300+=joules; if(z==600)')
[IO.File]::WriteAllText([IO.Path]::GetFullPath($Destination),("#nullable enable"+[Environment]::NewLine+$s+[Environment]::NewLine+$m))
