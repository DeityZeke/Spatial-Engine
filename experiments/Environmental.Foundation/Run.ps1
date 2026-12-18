param([string]$Output = 'artifacts/ef0/replay')
$ErrorActionPreference='Stop'
Push-Location "$PSScriptRoot/../.."
$tier=$env:DOTNET_TieredCompilation
$pgo=$env:DOTNET_TieredPGO
try {
    $project='experiments/Environmental.Foundation'
    dotnet build $project -c Release
    if ($LASTEXITCODE) { throw 'Build failed' }
    $exe="$project/bin/Release/net11.0/EF.dll"
    $root=(New-Item -ItemType Directory -Force $Output).FullName
    $raw=(New-Item -ItemType Directory -Force "$root/raw").FullName
    $ref=(New-Item -ItemType Directory -Force "$root/reference").FullName
    git rev-parse HEAD | Set-Content -Encoding ascii "$root/revision.txt"
    foreach ($mode in 'default','pinned') {
        $env:DOTNET_TieredCompilation=$env:DOTNET_TieredPGO=if($mode -eq 'pinned'){'0'}else{$null}
        foreach ($i in 0..2) {
            $tag="$mode$i"
            $work=(New-Item -ItemType Directory -Force "artifacts/ef0/work/$tag").FullName
            dotnet $exe $work $i
            if ($LASTEXITCODE) { throw "Failed worker $tag" }
            foreach ($file in Get-ChildItem -File $work) {
                $name=$file.Name
                if ($name -in 'storage.csv','activity.csv','cost.csv','run.txt','trajectory.csv','complete.csv') {
                    Copy-Item -LiteralPath $file.FullName -Destination "$raw/$tag-$name"
                } elseif ($tag -eq 'default0') {
                    Copy-Item -LiteralPath $file.FullName -Destination "$ref/$name"
                } elseif ((Get-FileHash -LiteralPath $file.FullName).Hash -ne (Get-FileHash -LiteralPath "$ref/$name").Hash) {
                    # F rotates the order of ray and projected records in each scene.
                    if ($name -notin 'wind.csv','windMap.csv' -or
                        (Compare-Object -CaseSensitive (Get-Content "$ref/$name") (Get-Content $file.FullName))) {
                        throw "Numerical mismatch $tag $name"
                    }
                }
            }
        }
    }
} finally {
    $env:DOTNET_TieredCompilation=$tier
    $env:DOTNET_TieredPGO=$pgo
    Pop-Location
}
