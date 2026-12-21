param(
    [string]$Godot='D:\Program Files\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe',
    [string]$Output='artifacts/pwed0a/replay',
    [switch]$Film,
    [switch]$Timing,
    [switch]$EditOnly,
    [switch]$MeasureOnly
)
$ErrorActionPreference='Stop'
$mode=$env:PW_TEST
$dir=$env:PW_DIR
$clip=$env:PW_CLIP
try{
    dotnet build "$PSScriptRoot/Spatial.PlayableWorld.csproj"
    if($LASTEXITCODE){throw 'Build failed'}
    & $Godot --headless --path $PSScriptRoot --import
    if($LASTEXITCODE){throw 'Import failed'}
    $dest=Join-Path $Output (Get-Date -Format 'yyyyMMdd-HHmmss-fff')
    function Invoke-SurveyCheck([string]$test,[string]$folder,[string]$options,[string]$size="1920x1080"){
        $env:PW_DIR=(New-Item -ItemType Directory -Force (Join-Path $dest $folder)).FullName
        $env:PW_TEST=$test
        $env:PW_CLIP=if($Film -and $test -eq 'buildSurveyHeat' -and $folder -eq 'walkthrough'){'1'}else{'0'}
        $file="$env:PW_DIR/$test"
        $proc=Start-Process -FilePath $Godot -ArgumentList "--path `"$PSScriptRoot`" --resolution $size --disable-vsync --quit-after 90000 $options" -WindowStyle Hidden -PassThru -Wait -RedirectStandardOutput "$file.log" -RedirectStandardError "$file.err"
        $log=Get-Content "$file.log" -Raw
        Write-Host "$test $folder"
        if($proc.ExitCode -or $log -notmatch "$test PASS|BUILD CHECKS PASS" -or (Select-String -Path "$file.err" -Pattern 'ERROR:|Exception')){
            Get-Content "$file.err" -First 14
            throw "$test failed in $dest"
        }
    }
    if($EditOnly){
        Invoke-SurveyCheck buildSurveyHeatEdit edit60 '--max-fps 60'
        Invoke-SurveyCheck buildSurveyHeatEdit edit0 '--max-fps 0'
        Invoke-SurveyCheck buildSurveyHeatShort short '--max-fps 60'
    }elseif(!$MeasureOnly){
        $replay=dotnet run -c Release --project "$PSScriptRoot/../../tests/Windward.Replay" -- "$PSScriptRoot/.godot/mono/temp/bin/Debug"
        if($LASTEXITCODE){throw 'Standalone replay failed'}
        $digest=($replay | Select-String '^PHYSICAL ').Line.Split(' ')[1]
        Invoke-SurveyCheck buildSurveyHeatChecks checks '--headless --fixed-fps 60'
        $replay | Set-Content "$dest/console.log"
        if(!$digest -or (Select-String "$dest/checks/buildSurveyHeatChecks.log" -Pattern "^PHYSICAL $digest ").Count -ne 3){throw 'Replay mismatch'}
        Invoke-SurveyCheck buildSurveyHeat small '--fixed-fps 60' '1280x720'
        Invoke-SurveyCheck buildSurveyHeat walkthrough '--fixed-fps 60'
        Invoke-SurveyCheck buildSurveyHeatRestore walkthrough '--fixed-fps 60'
        $broken=(New-Item -ItemType Directory (Join-Path $dest 'broken')).FullName
        Get-ChildItem "$dest/walkthrough/exercise.bin*" | Where-Object Name -NotMatch 'inspection' | Copy-Item -Destination $broken
        $newest=Get-ChildItem "$broken/exercise.bin.run?" | Sort-Object LastWriteTimeUtc -Descending | Select-Object -First 1
        Set-Content -LiteralPath $newest.FullName -Value '{'
        Invoke-SurveyCheck buildSurveyHeatDamaged broken '--headless --fixed-fps 60'
    }
    if($Timing -or $MeasureOnly){
        foreach($cap in 60,0){
            Invoke-SurveyCheck buildSurveyBaseline "base$cap" "--max-fps $cap"
            Invoke-SurveyCheck buildSurveyHeatTime "metrics$cap" "--max-fps $cap"
        }
        Invoke-SurveyCheck buildSurveyHeatLong sustained '--max-fps 60'
    }
    Write-Host "Verified $dest"
}finally{
    $env:PW_TEST=$mode
    $env:PW_DIR=$dir
    $env:PW_CLIP=$clip
}
