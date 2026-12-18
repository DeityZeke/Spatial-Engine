param([string]$File='SpatialLab-Design-Principles.pdf',[string]$Out='artifacts/design-pages')
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Runtime.WindowsRuntime
Add-Type -AssemblyName System.Drawing
$null=[Windows.Storage.StorageFile,Windows.Storage,ContentType=WindowsRuntime]
$null=[Windows.Data.Pdf.PdfDocument,Windows.Data.Pdf,ContentType=WindowsRuntime]
$null=[Windows.Storage.Streams.InMemoryRandomAccessStream,Windows.Storage.Streams,ContentType=WindowsRuntime]
function Read-AsyncResult($op,$type){
    $method=[System.WindowsRuntimeSystemExtensions].GetMethods()|Where-Object {$_.Name -eq 'AsTask' -and $_.GetParameters().Count -eq 1 -and $_.GetParameters()[0].ParameterType.Name -eq 'IAsyncOperation`1'}|Select-Object -First 1
    $method.MakeGenericMethod($type).Invoke($null,@($op)).GetAwaiter().GetResult()
}
$source=Read-AsyncResult ([Windows.Storage.StorageFile]::GetFileFromPathAsync((Resolve-Path $File).Path)) ([Windows.Storage.StorageFile])
$pdf=Read-AsyncResult ([Windows.Data.Pdf.PdfDocument]::LoadFromFileAsync($source)) ([Windows.Data.Pdf.PdfDocument])
$dir=New-Item -ItemType Directory -Force $Out
$sheet=[Drawing.Bitmap]::new(960,310*[int][Math]::Ceiling($pdf.PageCount/4.0))
$g=[Drawing.Graphics]::FromImage($sheet)
for($i=0;$i -lt $pdf.PageCount;$i++){
    $page=$pdf.GetPage($i)
    $buffer=[Windows.Storage.Streams.InMemoryRandomAccessStream]::new()
    $action=[System.WindowsRuntimeSystemExtensions].GetMethods()|Where-Object {$_.Name -eq 'AsTask' -and $_.GetParameters().Count -eq 1 -and $_.GetParameters()[0].ParameterType.Name -eq 'IAsyncAction'}|Select-Object -First 1
    $null=$action.Invoke($null,@($page.RenderToStreamAsync($buffer))).GetAwaiter().GetResult()
    $buffer.Seek(0)
    $stream=[System.IO.WindowsRuntimeStreamExtensions]::AsStreamForRead($buffer)
    $image=[Drawing.Image]::FromStream($stream)
    $image.Save((Join-Path $dir.FullName "page-$($i+1).png"),[Drawing.Imaging.ImageFormat]::Png)
    $g.DrawImage($image,[int](($i%4)*240),[int]([Math]::Floor($i/4)*310),240,310)
    $image.Dispose();$stream.Dispose();$buffer.Dispose();$page.Dispose()
}
$g.Dispose()
$sheet.Save((Join-Path $dir.FullName 'overview.png'))
$sheet.Dispose()
Write-Output "Rendered $($pdf.PageCount) pages"
