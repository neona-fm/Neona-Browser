param([string]$Exe)
$ErrorActionPreference='Stop'
$dir=Split-Path $Exe
[void][Reflection.Assembly]::LoadFrom((Join-Path $dir 'Microsoft.Web.WebView2.Core.dll'))
[void][Reflection.Assembly]::LoadFrom((Join-Path $dir 'Microsoft.Web.WebView2.Wpf.dll'))
$asm=[Reflection.Assembly]::LoadFrom($Exe)
$type=$asm.GetType('NeonaVault678')
if(!$type){throw ' shared vault absent'}
$flags=[Reflection.BindingFlags]'Static,NonPublic,Public'
$m=$type.GetMethod('SelfTest678',$flags)
if(!$m){throw ' validation helper missing'}
$actual=$m.Invoke($null,@())
if($actual -ne 'PASS'){throw "Vault QA failure: $actual"}
"PASS: synthetic vault encryption, origin, updates, tamper, deletion, independent group lookup"
