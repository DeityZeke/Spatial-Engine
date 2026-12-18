# Run from the repository root. The ten-page source remains byte-identical.
$ErrorActionPreference='Stop'
$source='docs/sources/Design-Principles-original.pdf'
if((Get-FileHash $source).Hash -ne 'E57CE4C538344C2999D9AF3EA894788A9073C4BBAB1FB26B4998DED799CB6075'){throw 'Review changed source document'}
$enc=[Text.Encoding]::ASCII
$bytes=[IO.File]::ReadAllBytes((Resolve-Path $source))
# Extend the original ReportLab revision. Content credentials belong to the archived original only.
$base=$enc.GetString($bytes).IndexOf('49 1 obj')
if($base -ne 70076){throw 'Source layout changed'}
$md=Get-Content SPATIALLAB_DESIGN_REFERENCE.md -Encoding UTF8 -Raw
$pages=@()
foreach($number in 1,2){
$heading=if($number -eq 1){'Spatial identity and field ownership'}else{'Reactive worlds and moving domains'}
$section=($md -split "### 6\.2\.$number $heading")[1] -split '(?m)^(?:The section above|These principles supply)'
$parts=[regex]::Matches($section[0],'(?m)^\*\*(.+?)\.\*\* (.+?)\r?$')
if($parts.Count -ne 8){throw 'Review design reference'}
$content=[Text.StringBuilder]::new()
function Add-PageText([int]$Y,[int]$Size,[string]$Font,[string]$Color,[string]$Value) {
    if($Value -match '[^\x20-\x7e]'){throw 'ASCII required'}
    $value=$Value.Replace('\','\\').Replace('(','\(').Replace(')','\)')
    [void]$content.AppendLine("BT /$Font $Size Tf $Color rg 52 $Y Td ($value) Tj ET")
}
$navy='0.08 0.17 0.25'
$teal='0.03 0.39 0.42'
Add-PageText 739 10 B $teal 'SPATIALLAB     /     DESIGN PRINCIPLES                                     17 DEC 2026'
Add-PageText 704 24 B $navy $heading
$y=667
foreach($part in $parts){
    Add-PageText $y 12 B $teal $part.Groups[1].Value
    $y-=16
    $line=''
    foreach($word in $part.Groups[2].Value.Split(' ')){
        if($line.Length+$word.Length -gt 94){
            Add-PageText $y 10 R $navy $line
            $y-=13
            $line=''
        }
        $line=("$line $word").Trim()
    }
    Add-PageText $y 10 R $navy $line
    $y-=23
}
if($y -lt 33){throw 'Page overflow'}
Add-PageText 32 9 R $teal "SpatialLab    /    Design reference 1.14    /    Extended edition                                                    1$number"
$pages+=$content.ToString().Replace([string][char]13,'')
}
$stream=$pages[0]
$append=[Text.StringBuilder]::new()
$offset=@{}
function Add-PdfRecord([int]$Id,[string]$Data) {
    $offset[$Id]=$base+$append.Length
    [void]$append.Append("$Id 0 obj`n$Data`nendobj`n")
}
Add-PdfRecord 62 '<< /Type /Pages /Count 12 /Kids [7 0 R 16 0 R 18 0 R 20 0 R 24 0 R 27 0 R 31 0 R 34 0 R 37 0 R 40 0 R 73 0 R 77 0 R] >>'
Add-PdfRecord 73 '<< /Type /Page /Parent 62 0 R /MediaBox [0 0 612 792] /Contents 74 0 R /Resources << /Font << /R 75 0 R /B 76 0 R >> >> >>'
Add-PdfRecord 74 "<< /Length $($stream.Length) >>`nstream`n$($stream)endstream"
Add-PdfRecord 75 '<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>'
Add-PdfRecord 76 '<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica-Bold >>'
Add-PdfRecord 77 '<< /Type /Page /Parent 62 0 R /MediaBox [0 0 612 792] /Contents 78 0 R /Resources << /Font << /R 75 0 R /B 76 0 R >> >> >>'
$stream=$pages[1]
Add-PdfRecord 78 "<< /Length $($stream.Length) >>`nstream`n$($stream)endstream"
$xref=$base+$append.Length
[void]$append.Append("xref`n62 1`n")
foreach($i in 62,73,74,75,76,77,78){
    if($i -eq 73){[void]$append.Append("73 6`n")}
    [void]$append.Append($offset[$i].ToString('D10')+" 00000 n `n")
}
[void]$append.Append("trailer`n<< /Size 79 /Root 49 0 R /Prev 68400 >>`nstartxref`n$xref`n%%EOF`n")
[IO.File]::WriteAllBytes((Join-Path $PWD 'SpatialLab-Design-Principles.pdf'),[byte[]]($bytes[0..($base-1)]+$enc.GetBytes($append.ToString())))
