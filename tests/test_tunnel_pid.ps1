param([string]$Exe)
$ErrorActionPreference='Stop'
$d=Split-Path $Exe
[void][Reflection.Assembly]::LoadFrom((Join-Path $d 'Microsoft.Web.WebView2.Core.dll'))
[void][Reflection.Assembly]::LoadFrom((Join-Path $d 'Microsoft.Web.WebView2.Wpf.dll'))
$t=[Reflection.Assembly]::LoadFrom($Exe).GetType('NeonaCommunicationHost+TunnelPanel')
$m=$t.GetMethod('OwnsListener',[Reflection.BindingFlags]'Static,NonPublic')
$l=[Net.Sockets.TcpListener]::new([Net.IPAddress]::Loopback,0)
try{
 $l.Start()
 $p=$l.LocalEndpoint.Port
 if(!$m.Invoke($null,@([int]$PID,[int]$p))){throw 'own listener not found'}
 if($m.Invoke($null,@([int]($PID+1),[int]$p))){throw 'foreign listener accepted'}
}finally{$l.Stop()}
if($m.Invoke($null,@([int]$PID,[int]$p))){throw 'stale listener accepted'}
'PASS listener ownership, foreign PID, closed socket'
