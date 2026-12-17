param([string]$Root='docs/evidence/consolidation.1b',[string]$Output='artifacts/verification1b')
$ErrorActionPreference='Stop'
$dest=(New-Item -ItemType Directory -Force -Path $Output).FullName
function Read-Payload([string]$File,[string]$Key){
    $payload=(Get-Content -Raw -Encoding UTF8 $File|ConvertFrom-Json).$Key
    # The two projection reports use Work and work for the same nested object.
    ($payload|ConvertTo-Json -Depth 40 -Compress) -creplace '"Work":','"work":' -creplace '"[A-Za-z]*Ticks":\d+','"clock":0'
}
function Assert-Equal($Actual,$Expected,[string]$Message){
    if($Actual -cne $Expected){throw $Message}
    "PASS $Message"
}
function Find-Run([string]$Name){if(Test-Path -LiteralPath "$Root/$Name"){return "$Root/$Name"};return $Root}
$visual=Find-Run visual
Assert-Equal (Read-Payload "$(Find-Run controls)/controls.json" data) (Read-Payload 'docs/evidence/sandbox.6c/controls.json' data) '6C payload'
Assert-Equal (Read-Payload "$(Find-Run transferChecks)/transferChecks.json" rows) (Read-Payload 'docs/evidence/sandbox.5d/transferChecks.json' rows) '5D normalized rows'
$expected=(Get-FileHash 'docs/evidence/sandbox.6d/rendered.json').Hash
foreach($mode in 'headless','rendered'){Assert-Equal (Get-FileHash "$visual/$mode.json").Hash $expected "6D $mode replay"}
Add-Type -AssemblyName System.Drawing
Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition @'
using System;
using System.Runtime.InteropServices;
using System.Drawing;
using System.Drawing.Imaging;
public static class FireCapture {
    static byte[] Panel(string path){
        using(var image=new Bitmap(path)){
            var area=new Rectangle(324,124,736,736);
            var view=image.LockBits(area,ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);
            int width=area.Width*4;
            byte[] bytes=new byte[width*area.Height];
            for(int i=0;i<area.Height;i++)Marshal.Copy(IntPtr.Add(view.Scan0,view.Stride*i),bytes,width*i,width);
            image.UnlockBits(view);
            return bytes;
        }
    }
    public static int Changed(string a,string b){
        byte[] first=Panel(a),second=Panel(b);
        int n=0;
        for(int i=0;i<first.Length;i+=4)
            if(first[i]!=second[i]||first[i+1]!=second[i+1]||first[i+2]!=second[i+2])n++;
        return n;
    }
}
'@
$rows=foreach($image in Get-ChildItem $visual -Filter *.png){
    $old=Resolve-Path -LiteralPath ("docs/evidence/sandbox.6d/"+$image.Name)
    [pscustomobject]@{file=$image.Name;identicalFile=((Get-FileHash $old).Hash -eq (Get-FileHash $image.FullName).Hash)
        changedPanelPixels=[FireCapture]::Changed($image.FullName,$old.Path)}
}
$rows|Export-Csv "$dest/panels.csv" -Encoding UTF8 -NoTypeInformation
$rows|Measure-Object -Property changedPanelPixels -Sum -Maximum
