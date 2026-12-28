param([string]$Exe)
$ErrorActionPreference='Stop'
$dir=Split-Path $Exe
[void][Reflection.Assembly]::LoadFrom((Join-Path $dir 'Microsoft.Web.WebView2.Core.dll'))
[void][Reflection.Assembly]::LoadFrom((Join-Path $dir 'Microsoft.Web.WebView2.Wpf.dll'))
$asm=[Reflection.Assembly]::LoadFrom($Exe)
$flags=[Reflection.BindingFlags]'Static,NonPublic,Public'
$type=$asm.GetTypes()|Where-Object {$_.GetMethod('PasswordSaveAllowed677',$flags)}|Select-Object -First 1
if(!$type){throw 'RED: native password policy helper missing'}
$m=$type.GetMethod('PasswordSaveAllowed677',$flags)
$i=0
foreach($requested in @($true,$false)){foreach($persistent in @($true,$false)){foreach($production in @($true,$false)){foreach($private in @($true,$false)){
 $expected=$requested -and $persistent -and $production -and !$private
 $actual=$m.Invoke($null,[object[]]@($requested,$persistent,$production,$private))
 if($actual -ne $expected){throw "case ${i}: incorrect password policy"}
 $i++
}}}}
"PASS $i native password policy combinations"
