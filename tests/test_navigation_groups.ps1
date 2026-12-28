param([string]$Exe)
$ErrorActionPreference='Stop'
$dir=Split-Path $Exe
[void][Reflection.Assembly]::LoadFrom((Join-Path $dir 'Microsoft.Web.WebView2.Core.dll'))
[void][Reflection.Assembly]::LoadFrom((Join-Path $dir 'Microsoft.Web.WebView2.Wpf.dll'))
$asm=[Reflection.Assembly]::LoadFrom($Exe)
$type=$asm.GetType('NeonaCommunicationHost')
$flags=[Reflection.BindingFlags]'Instance,NonPublic,Public'
$obj=[Runtime.Serialization.FormatterServices]::GetUninitializedObject($type)
$method=$type.GetMethod('OwnerUrl',$flags)
$rows=@(
 @(('https://auth.example.test/return?state='+('x'*4000)),$true),
 @(('https://auth.example.test/return?state='+('x'*16000)),$true),
 @(('https://auth.example.test/return?state='+('x'*17000)),$false),
 @(('http://auth.example.test/return?state='+('x'*4000)),$false),
 @('https://x:y@auth.example.test/callback',$false),
 @('file:///C:/sensitive.txt',$false),
 @('https://chatgpt.com/',$true),
 @('chatgpt.com',$true)
)
$i=0
foreach($row in $rows){$a=[object[]]@([string]$row[0],$null);$got=$method.Invoke($obj,$a);if($got -ne $row[1]){throw "URL case $i expected $($row[1]), actual $got"};$i++}
$group=$type.GetMethod('AddressGroup681',[Reflection.BindingFlags]'Static,NonPublic,Public')
if(!$group){throw ' current group new-tab routing absent'}
foreach($c in @(@('group-a',$true,'group-a'),@('owner',$true,'owner'),@('',$false,'owner'),@('missing',$false,'owner'))){
 $got=$group.Invoke($null,[object[]]@([string]$c[0],[bool]$c[1]))
 if($got -cne $c[2]){throw 'group case failed'}
}
"PASS 8 navigation policy cases and 4 group routing cases"
