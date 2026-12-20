param(
    [string]$Godot='D:\Program Files\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe',
    [string]$Output='artifacts/pwc/replay',
    [switch]$Film,
    [switch]$Timing,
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
        $env:PW_CLIP=if($Film -and $test -eq 'buildSurveyUX' -and $folder -eq 'walkthrough'){'1'}else{'0'}
        $file="$env:PW_DIR/$test"
        $proc=Start-Process -FilePath $Godot -ArgumentList "--path `"$PSScriptRoot`" --resolution $size --disable-vsync --quit-after 120000 $options" -WindowStyle Hidden -PassThru -Wait -RedirectStandardOutput "$file.log" -RedirectStandardError "$file.err"
        $log=Get-Content "$file.log" -Raw
        Write-Host $log
        if($proc.ExitCode -or $log -notmatch "$test PASS|BUILD CHECKS PASS" -or (Select-String -Path "$file.err" -Pattern 'ERROR:|Exception')){
            Get-Content "$file.err" -First 14
            throw "$test failed in $dest"
        }
    }
    if(!$MeasureOnly){
        Invoke-SurveyCheck buildSurveyChecks checks '--headless --fixed-fps 60'
        Invoke-SurveyCheck buildSurvey demo '--fixed-fps 60'
        Invoke-SurveyCheck buildSurveyRestore demo '--fixed-fps 60'
        Invoke-SurveyCheck buildSurveyUX small '--fixed-fps 60' '1280x720'
        Invoke-SurveyCheck buildSurveyUX walkthrough '--fixed-fps 60'
        Invoke-SurveyCheck buildSurveyRestore walkthrough '--fixed-fps 60'
    }
    if($Timing -or $MeasureOnly){
        Invoke-SurveyCheck buildSurveyScale scale '--headless --fixed-fps 60'
        Invoke-SurveyCheck buildSurveyPaced paced '--max-fps 60'
        Invoke-SurveyCheck buildSurveyUnlimited unlimited '--max-fps 0'
        Invoke-SurveyCheck buildSurveyLong sustained '--max-fps 60'
    }
    Write-Host "Verified $dest"
}finally{
    $env:PW_TEST=$mode
    $env:PW_DIR=$dir
    $env:PW_CLIP=$clip
}
