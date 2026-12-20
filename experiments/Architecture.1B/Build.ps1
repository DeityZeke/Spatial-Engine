param([string]$Output='artifacts/ar1b/build')
$ErrorActionPreference='Stop'
$base=(New-Item -ItemType Directory -Force $Output).FullName
$src=(Resolve-Path "$PSScriptRoot/../../src").Path
$lab=$PSScriptRoot
$utf8=[Text.UTF8Encoding]::new($false)
function New-VariantProject([string]$Name,[string[]]$Files,[string[]]$References,[string]$Define,[bool]$Exe=$false){
    $dir=(New-Item -ItemType Directory -Force "$root/$Name").FullName
    $csproj="$dir/$Name.csproj"
    $items=foreach($f in $Files){'<Compile Include="'+[Security.SecurityElement]::Escape($f)+'"/>'}
    $deps=foreach($ref in ($References|Select-Object -Unique)){'<ProjectReference Include="'+[Security.SecurityElement]::Escape($ref)+'"/>'}
    $kind=if($Exe){'Exe'}else{'Library'}
    $xml=@"
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <EnableDefaultCompileItems>false</EnableDefaultCompileItems>
    <DefineConstants>TRACE;$Define</DefineConstants>
    <OutputType>$kind</OutputType>
    <UseAppHost>false</UseAppHost>
  </PropertyGroup>
  <ItemGroup>$items $deps</ItemGroup>
</Project>
"@
    [IO.File]::WriteAllText($csproj,$xml,$utf8)
    $projects.Add('<Project Path="'+$Name+'/'+$Name+'.csproj" />')
    return $csproj
}

$rows=foreach($v in 'A','B','C','D','E'){
    $root="$base/$v"
    $projects=[Collections.Generic.List[string]]::new()
    $core="$src/Spatial.Core/Spatial.Core.csproj"
    $next="$src/Spatial.Core.Next/Spatial.Core.Next.csproj"
    $c="$src/Spatial.Core/*.cs"
    $n="$src/Spatial.Core.Next/*.cs"
    $math="$lab/Math.cs"
    $a="$lab/Original.cs"
    $b="$lab/Candidate.cs"
    $sources=@("$lab/Driver.cs","$lab/Hot.cs")
    $mathFiles=@($math)
    $mathRefs=@()
    switch($v){
        A {
            $projects.Add('<Project Path="'+[Security.SecurityElement]::Escape($core)+'" />')
            $projects.Add('<Project Path="'+[Security.SecurityElement]::Escape($next)+'" />')
            $sources+=$math,$a,$b
        }
        B {
            $core=New-VariantProject Unified @($c,$n) @() ''
            $next=$core
            $sources+=$math,$a,$b
        }
        C {
            $common=New-VariantProject Arithmetic @($math) @() ''
            $core=New-VariantProject Original @($c,$a) @($common) ''
            $next=New-VariantProject Candidate @($n,$b) @($common) ''
            $mathFiles=@()
            $mathRefs=@($common)
        }
        D {
            $core=New-VariantProject Unified @($c,$n,$math,$a,$b) @() ''
            $next=$core
            $mathFiles=@()
            $mathRefs=@($core)
        }
        E {
            $core=New-VariantProject Original @($c,$a,$math) @() 'OWN_CORE'
            $next=New-VariantProject Candidate @($n,$b,$math) @() 'OWN_NEXT'
            $sources+=$math
        }
    }
    $null=New-VariantProject CoreClient @("$lab/Deploy.cs") @($core) 'ONLY_CORE' $true
    $null=New-VariantProject NextClient @("$lab/Deploy.cs") @($next) 'ONLY_NEXT' $true
    $null=New-VariantProject BothClient @("$lab/Deploy.cs") @($core,$next) 'BOTH' $true
    $null=New-VariantProject MathClient (@("$lab/Deploy.cs")+$mathFiles) $mathRefs 'ONLY_MATH' $true
    $null=New-VariantProject Probe $sources @($core,$next) "VAR_$v" $true
    [IO.File]::WriteAllText("$root/Variants.slnx","<Solution>$projects</Solution>",$utf8)
    dotnet publish "$root/Variants.slnx" -c Release --nologo *> "$root/build.log"
    if($LASTEXITCODE){Get-Content "$root/build.log" -Tail 20|Out-Host;throw "build $v"}
    if(Select-String -Path "$root/build.log" -SimpleMatch '\bin\Debug\'){throw "Debug reference in $v"}
    foreach($client in 'CoreClient','NextClient','BothClient','MathClient','Probe'){
        $dir="$root/$client/bin/Release/net11.0/publish"
        $files=Get-ChildItem -File $dir|Where-Object Extension -ne '.pdb'
        $dlls=$files|Where-Object Extension -eq '.dll'
        if($v -eq 'A'){
            foreach($dll in $dlls|Where-Object Name -like 'Spatial.Core*.dll'){
                $stock=Get-FileHash "$src/$($dll.BaseName)/bin/Release/net11.0/$($dll.Name)"
                if($stock.Hash -ne (Get-FileHash $dll.FullName).Hash){throw 'Release binary mismatch'}
            }
        }
        if($client -ne 'Probe'){
            dotnet "$dir/$client.dll" *> "$root/$client.log"
            if($LASTEXITCODE){throw "$client failed"}
        }
        [pscustomobject]@{Variant=$v;Client=$client;ClosureB=($files|Measure-Object Length -Sum).Sum
            DllB=($dlls|Measure-Object Length -Sum).Sum;Modules=(($dlls|ForEach-Object {"$($_.Name)=$($_.Length)"}) -join ' ')}
    }
    Write-Host "Published $v"
}
$rows|Export-Csv "$base/deploy.csv" -NoTypeInformation
