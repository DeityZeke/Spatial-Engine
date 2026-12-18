# Apply to isolated 2F sources only.
param($Path,$Id)
$code=[IO.File]::ReadAllText($Path).Replace("`r","")
$start=$code.IndexOf('            void Transfer(Face f)')
$end=$code.IndexOf('            if(contactMode==Connectivity.Hybrid)')
$call='else foreach(var f in edges)Transfer(f);'
if($start -lt 0 -or $end -le $start -or !$code.Contains($call)){throw 'Review changed loop'}
$helper=$code.Substring($start,$end-$start)
switch($Id){
    R1 {
        $body=$helper.Substring($helper.IndexOf('{')).TrimEnd().Replace('return;','continue;')
        $code=$code.Replace($call,"else foreach(var f in edges)`n            $body")
    }
    R2 {$code=$code.Replace('void Transfer(Face f)','void Transfer(in Face f)').Replace('Transfer(f);','Transfer(in f);')}
    R3 {
        $method=($helper -replace '(?m)^        ','').Replace('Transfer(Face f)','Transfer(Face f,ref long moved)')
        $code=$code.Replace($helper,'').Replace('Transfer(f);','Transfer(f,ref moved);').Replace('    void Prepare()',"$method`n    void Prepare()")
    }
    R4 {
        $code=$code.Replace($helper,"            [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]`n$helper")
    }
    R6 {
        $code=$code.Replace('void Transfer(Face f)','void Transfer(in Face f)').Replace($call,'else foreach(ref readonly var f in System.Runtime.InteropServices.CollectionsMarshal.AsSpan(edges))Transfer(in f);')
    }
    default {throw $Id}
}
[IO.File]::WriteAllText($Path,$code)
