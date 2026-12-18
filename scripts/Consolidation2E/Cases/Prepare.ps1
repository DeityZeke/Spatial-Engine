$ErrorActionPreference='Stop'
$text=Get-Content -Raw -Encoding UTF8 "$PSScriptRoot/../../Consolidation1B/Baseline.cs"
$hostCode=$text.Substring(0,$text.IndexOf('switch(args[0])'))+'Register(args[0]);'+[Environment]::NewLine+$text.Substring($text.IndexOf('        for(int w=-1;'))
$hostCode | Set-Content "$PSScriptRoot/obj/Host.cs" -Encoding utf8
