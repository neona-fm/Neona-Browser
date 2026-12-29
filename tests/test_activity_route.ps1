param([string]$Exe)
$ErrorActionPreference='Stop'
$dir=Split-Path $Exe
[void][Reflection.Assembly]::LoadFrom((Join-Path $dir 'Microsoft.Web.WebView2.Core.dll'))
[void][Reflection.Assembly]::LoadFrom((Join-Path $dir 'Microsoft.Web.WebView2.Wpf.dll'))
$asm=[Reflection.Assembly]::LoadFrom($Exe)
$type=$asm.GetType('NeonaCommunicationHost')
$flags=[Reflection.BindingFlags]'Static,NonPublic,Public'
$m=$type.GetMethod('MonitorUrl685Allowed',$flags)
if(!$m){throw 'RED: monitor button route missing'}
foreach($row in @(
 @('http://127.0.0.1:18788/activity',$true),
 @('http://127.0.0.1:18788/activity/events',$false),
 @('http://127.0.0.1:18788/mcp',$false),
 @('https://127.0.0.1:18788/activity',$false),
 @('http://127.0.0.1:18788/activity?extra=1',$false),
 @('http://localhost:18788/activity',$false),
 @('http://127.0.0.1:18788/activity#x',$false),
 @('http://127.0.0.1:18789/activity',$false),
 @('http://example.test/activity',$false)
)){if($m.Invoke($null,[object[]]@([string]$row[0])) -ne $row[1]){throw 'Wrong monitor route decision'}}
if(!$type.GetMethod('ShowMonitor685',[Reflection.BindingFlags]'Instance,NonPublic,Public')){throw 'No open handler'}
'PASS 9 exact-route guards and monitor open handler'
