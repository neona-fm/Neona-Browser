param([string]$Exe,[string]$Mode='green')
$ErrorActionPreference='Stop'
$dir=Split-Path $Exe
[void][Reflection.Assembly]::LoadFrom((Join-Path $dir 'Microsoft.Web.WebView2.Core.dll'))
[void][Reflection.Assembly]::LoadFrom((Join-Path $dir 'Microsoft.Web.WebView2.Wpf.dll'))
$t=[Reflection.Assembly]::LoadFrom($Exe).GetType('NeonaCommunicationHost')
$f=[Reflection.BindingFlags]'Static,NonPublic,Public'
$m=$t.GetMethod('MaxPdfAllowed689',$f);$b=$t.GetMethod('MaxPdfPayload689',$f)
if(!$m -or !$b){throw 'RED: scoped MAX PDF popup handler is absent'}
$src='https://web.max.ru/123';$dst='https://fd.oneme.ru/file/sample?test=1'
$rows=@(
 @('max:personal',$src,$dst,$true,$true),
 @('max:work',$src,$dst,$true,$true),
 @('max:personal',$src,$dst,$false,$false),
 @('telegram:personal',$src,$dst,$true,$false),
 @('max:personal','https://evil.example/',$dst,$true,$false),
 @('max:personal','http://web.max.ru/',$dst,$true,$false),
 @('max:personal',$src,'https://fd.oneme.ru.evil.example/file',$true,$false),
 @('max:personal',$src,'http://fd.oneme.ru/file',$true,$false),
 @('max:personal',$src,'https://fd.oneme.ru:8443/file',$true,$false),
 @('max:personal',$src,'https://user@fd.oneme.ru/file',$true,$false),
 @('max:personal',$src,'https://fd.oneme.ru/file#x',$true,$false),
 @('max:personal',$src,'https://fd.oneme.ru/',$true,$false))
foreach($r in $rows){if($m.Invoke($null,[object[]]@([string]$r[0],[string]$r[1],[string]$r[2],[bool]$r[3])) -ne $r[4]){throw 'Wrong popup decision'}}
[byte[]]$pdf=[Text.Encoding]::ASCII.GetBytes('%PDF-1.4'+('x'*120))
[byte[]]$html=[Text.Encoding]::ASCII.GetBytes('<html>'+('x'*120))
foreach($r in @(@($pdf,'application/pdf',[long]$pdf.Length,$true),@($pdf,'application/octet-stream',[long]$pdf.Length,$true),@($pdf,'text/html',[long]$pdf.Length,$false),@($html,'application/pdf',[long]$html.Length,$false),@($pdf,'application/pdf',[long]999,$false))){
 if($b.Invoke($null,[object[]]@([byte[]]$r[0],[string]$r[1],[long]$r[2])) -ne $r[3]){throw 'Wrong PDF payload result'}
}
if(!$t.GetMethod('MaxPdfNative690',[Reflection.BindingFlags]'Instance,NonPublic,Public')){throw 'RED: missing native MAX PDF popup handler'}
'PASS 12 scoped URL/gesture checks, 5 payload checks, handler present'