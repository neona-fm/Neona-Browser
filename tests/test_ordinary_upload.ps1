param([string]$Exe)
$ErrorActionPreference='Stop'
$dir=Split-Path $Exe
[void][Reflection.Assembly]::LoadFrom((Join-Path $dir 'Microsoft.Web.WebView2.Core.dll'))
[void][Reflection.Assembly]::LoadFrom((Join-Path $dir 'Microsoft.Web.WebView2.Wpf.dll'))
$asm=[Reflection.Assembly]::LoadFrom($Exe)
$type=$asm.GetType('NeonaCommunicationHost')
$m=$type.GetMethod('OrdinaryUploadSizeError683',[Reflection.BindingFlags]'Static,NonPublic,Public')
if(!$m){throw 'RED: ordinary upload boundary helper absent'}
foreach($row in @(@(0L,0L,'invalid_file_size'),@(204876524L,0L,''),@(536870912L,0L,''),@(536870913L,0L,'invalid_file_size'),@(314572800L,314572800L,'files_too_large'),@(1L,536870911L,''))){
 $actual=$m.Invoke($null,[object[]]@([long]$row[0],[long]$row[1]))
 if($actual -cne $row[2]){throw "wrong result: $($row[0]) $($row[1]) $actual"}
}
"PASS 6 ordinary upload boundaries"
