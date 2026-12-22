param()
$ErrorActionPreference='Stop'
Push-Location "$PSScriptRoot/.."
try{
    $tools='eng/Dynamics'
    dotnet run --project tests/Dynamics.Public.Tests -c Release
    if($LASTEXITCODE){throw 'numerical controls'}
    dotnet run --project "$tools/Inspect" -c Release -- experiments/Environmental.Dynamics/bin/Release/net11.0/Dynamics.dll "$tools/Public.txt"
    if($LASTEXITCODE){throw 'public surface'}
    foreach($app in 'Dynamics.Public.Sample','Dynamics.Observation.Sample'){
        dotnet run --project "examples/$app" -c Release
        if($LASTEXITCODE){throw $app}
    }
}finally{Pop-Location}
