param([string]$Exe)
$ErrorActionPreference='Stop'
$dir=Split-Path $Exe
[void][Reflection.Assembly]::LoadFrom((Join-Path $dir 'Microsoft.Web.WebView2.Core.dll'))
[void][Reflection.Assembly]::LoadFrom((Join-Path $dir 'Microsoft.Web.WebView2.Wpf.dll'))
$t=[Reflection.Assembly]::LoadFrom($Exe).GetType('NeonaCommunicationHost')
$m=$t.GetMethod('SlotUploadSizeError691',[Reflection.BindingFlags]'Static,NonPublic,Public')
if(!$m){throw 'Slot upload boundary absent'}
foreach($row in @(@(0L,0L,'invalid_file_size'),@(81436299L,0L,''),@(536870912L,0L,''),@(536870913L,0L,'invalid_file_size'),@(314572800L,314572800L,'files_too_large'),@(1L,536870911L,''),@(1L,-1L,'files_too_large'),@(1L,536870912L,'files_too_large'))){
 $actual=$m.Invoke($null,[object[]]@([long]$row[0],[long]$row[1]))
 if($actual -cne $row[2]){throw "wrong result: $($row[0]) $($row[1]) $actual"}
}
"PASS 8 messenger upload boundaries"
