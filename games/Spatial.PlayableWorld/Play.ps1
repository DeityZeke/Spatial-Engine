param([string]$Godot = 'D:\Program Files\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe')
$ErrorActionPreference='Stop'
if (!(Test-Path -LiteralPath $Godot)) {throw 'Specify the path to the Godot 4.7.2 .NET executable using -Godot'}
dotnet build "$PSScriptRoot/Spatial.PlayableWorld.csproj"
if($LASTEXITCODE){throw 'Build failed'}
if(!(Test-Path -LiteralPath "$PSScriptRoot/.godot/imported")){
    & $Godot --headless --path $PSScriptRoot --import
    if($LASTEXITCODE){throw 'Import failed'}
}
& $Godot --path $PSScriptRoot
